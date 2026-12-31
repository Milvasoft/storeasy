using Microsoft.AspNetCore.HttpOverrides;
using Milvasoft.Components.Rest;
using Milvasoft.Core.Utils.Converters;
using Milvasoft.Middlewares;
using Storeasy.Api;
using Storeasy.Api.AppStartup;
using Storeasy.Api.Hubs;
using Storeasy.Api.Middlewares;
using Storeasy.Api.Migrations;
using Storeasy.Api.Utils;
using Storeasy.Application;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.LinkedWithFormatters;
using Storeasy.Domain;
using Storeasy.Infrastructure;
using Serilog;
using System.Reflection;
using System.Text.Json.Serialization;

try
{
    var builder = WebApplication.CreateBuilder(new WebApplicationOptions
    {
        WebRootPath = GlobalConstant.WWWRoot
    });

    var assemblies = new Assembly[] { ApplicationAssembly.Assembly, InfrastructureAssembly.Assembly, DomainAssembly.Assembly, PresentationAssembly.Assembly };

    builder.AddObservabilityAndLogging();

    #region ConfigureServices

    // Add services to the container.
    var services = builder.Services;

    // Failed envelopes leave with a real HTTP status (see ResponseStatusCodeFilter) instead of 200.
    services.AddControllers(options => options.Filters.Add<ResponseStatusCodeFilter>())
            .AddJsonOptions(options =>
            {
                // A null property carries no information, only bytes. Clients read a missing property and an explicit
                // null the same way, and requests are unaffected: this is a write-side setting only.
                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;

                // Dates (e.g. a date of birth) are read by the date they were written with, never through a time zone.
                options.JsonSerializerOptions.Converters.Add(new LenientDateOnlyJsonConverter());
            });

    services.AddExceptionHandling();

    services.AddEndpointsApiExplorer();

    services.AddVersioning();

    services.AddOpenApi(assemblies);

    // The signing key is a secret and not in the appsettings files: fail fast outside Development, generate one in Development.
    builder.EnsureTokenSigningKey();

    // The log e-mail provider is Development only; a deployment needs a working SMTP or Notifike configuration.
    builder.EnsureEmailProvider();

    services.AddAuthorization(builder.Configuration);

    // Personal access, CI and upload tokens next to the JWT of the web sessions.
    services.AddStoreasyTokenAuthentication();

    // Remote MCP at /mcp (personal access tokens, tools call the same MediatR requests as the controllers).
    services.AddStoreasyMcp();

    services.AddHttpContextAccessor();

    services.AddMultiLanguageSupport(builder.Configuration);

    services.ConfigureCurrentMilvaJsonSerializerOptions().AddResponseConverters();

    services.AddAndConfigureResponseCompression();

    services.AddApplicationServices(assemblies);

    // SignalR (activity hub) and its event publisher, before the infrastructure that uses the publisher.
    services.AddRealtime(builder.Configuration);

    // Hosted services start in registration order: migrations must complete before the
    // infrastructure background services (scheduled cleanup jobs) touch the database.
    builder.Services.AddHostedService<MigrationHostedService>();

    services.AddInfrastructureServices(builder.Configuration);

    // Liveness (GET healthcheck) touches nothing; readiness (GET healthcheck/ready) checks the database and Redis.
    services.AddReadinessChecks();

    services.AddLinkedWithFormatters(assemblies);

    services.AddFetchers();

    services.Configure<RouteOptions>(options =>
    {
        options.LowercaseUrls = true;
        options.LowercaseQueryStrings = true;
    });

    #endregion

    services.AddCors(o => o.AddPolicy("AllowAll", builder =>
    {
        // Content-Disposition is exposed so a client can save a downloaded file (e.g. an export) under its real name.
        builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader().WithExposedHeaders(GlobalConstant.ContentDispositionHeaderKey);
    }));

    // Configure the HTTP request pipeline.
    var app = builder.Build();

    // Development only: reports localization keys missing from the resx files. Skipped with a warning when the source tree is not available (e.g. inside a container).
    if (app.Environment.IsDevelopment())
    {
        await ResxKeyCheck.PrintMissingKeysAsync();
    }

    app.UseStaticFiles();

    app.UseCors("AllowAll");

    #region Configure

    // This must be first.
    app.UseResponseCompression();

    app.UseRequestLocalization();

    // Behind the reverse proxy: rewrite RemoteIpAddress/Scheme from X-Forwarded-For / X-Forwarded-Proto so
    // logs and IP based checks see the client, not the proxy. Runs before authentication.
    // The proxy is not on loopback (container/ingress), so the default KnownProxies/KnownIPNetworks would ignore
    // the header entirely. Requests pass two proxies: Cloudflare (proxied DNS) and Traefik, which trusts only the
    // Cloudflare ranges and appends Cloudflare's address. ForwardLimit = 2 keeps the two RIGHTMOST
    // X-Forwarded-For entries, so the client address is the one Cloudflare wrote; values a client prepends are
    // ignored. The number of trusted hops comes from Storeasy:Network:ForwardedHops: 2 for the documented self-host
    // (one TLS proxy, then the web container nginx), 1 with nothing in front of nginx. A value larger than
    // the real chain lets a client spoof its address and escape IP rate limits. Deploy behind a proxy only.
    var forwardedHops = app.Configuration.GetValue("Storeasy:Network:ForwardedHops", 2);

    var forwardedHeadersOptions = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
        ForwardLimit = Math.Clamp(forwardedHops, 1, 5)
    };

    forwardedHeadersOptions.KnownIPNetworks.Clear();
    forwardedHeadersOptions.KnownProxies.Clear();

    app.UseForwardedHeaders(forwardedHeadersOptions);

    app.UseMilvaExceptionHandling();

    // Endpoint routing must run before authentication/authorization so the matched endpoint's metadata
    // ([AllowAnonymous], [Auth]) is visible to them; with the deny-by-default fallback policy an unresolved
    // endpoint would otherwise be treated as "requires authentication".
    app.UseRouting();

    // A request that matched no endpoint is a 404, not a 401: without this the deny-by-default fallback policy
    // below would challenge every unknown URL (the authorization middleware applies it when there is no endpoint).
    app.Use((context, next) => context.GetEndpoint() is null ? ErrorResponseWriter.WriteAsync(context, MessageKey.PageNotFound, StatusCodes.Status404NotFound) : next(context));

    app.UseAuthentication();

    // Storeasy tokens: endpoint restrictions (machine tokens, web session only) and the audit channel (API, CI, MCP).
    app.UseMiddleware<StoreasyTokenMiddleware>();

    // Token revocation: an authenticated request whose session stamp no longer matches the user's current one is a 401.
    app.UseMilvaSecurityStampValidation();

    // A single signed out session (account/session) revokes its own access token.
    app.UseMiddleware<TokenRevocationMiddleware>();

    app.UseAuthorization();

    app.MapControllers();

    // Authenticated like the controllers (deny-by-default fallback policy plus [Authorize] on the hub).
    app.MapHub<ActivityHub>(ActivityHub.Path);

    app.MapStoreasyMcp();

    app.UseScalarWithOpenApi();

    #endregion

    await app.RunAsync();

}
catch (Exception ex)
{
    Log.Logger.Error(ex, "Error ");
    Console.WriteLine(ex.Message);
}