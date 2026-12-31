using Milvasoft.Middlewares.Http;
using Storeasy.Api.Utils;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;

namespace Storeasy.Api.Middlewares;

/// <summary>
/// Rejects the access token of a session signed out on its own (<see cref="ITokenRevocationList"/>) with 401. Runs right after the stamp
/// validation of Milvasoft.Middlewares, which covers what revokes all tokens of a user (password change, role change, lock, deletion).
/// No endpoint is exempt.
/// </summary>
/// <param name="next"></param>
public class TokenRevocationMiddleware(RequestDelegate next)
{
    private readonly RequestDelegate _next = next;

    /// <summary>
    /// Checks the access token of the authenticated caller, then invokes the next middleware.
    /// </summary>
    /// <param name="context"></param>
    /// <returns></returns>
    public async Task InvokeAsync(HttpContext context)
    {
        var user = context.User;

        // A storeasy token (personal access, CI, upload) is not a session: its own revocation is checked when it is authenticated.
        if (user?.Identity?.IsAuthenticated == true
            && !user.HasClaim(c => c.Type == TokenClaimNames.Kind)
            && await context.RequestServices.GetRequiredService<ITokenRevocationList>().IsRevokedAsync(BearerTokens.Read(context.Request)))
            context.Response.ThrowWithUnauthorized(MessageKey.Unauthorized);

        await _next(context);
    }
}
