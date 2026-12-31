using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Milvasoft.Components.Rest.Enums;
using Milvasoft.Core.Exceptions;
using Milvasoft.Middlewares.ExceptionHandling;
using Milvasoft.Middlewares.Http;
using Npgsql;
using Storeasy.Api.Utils;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain.JsonModels;
using Storeasy.UnitTests.TestSupport;
using System.Text;
using System.Text.Json;

namespace Storeasy.UnitTests.ApiTests;

/// <summary>
/// The exception handling with the registrations of the application (<see cref="ExceptionHandlingRules"/>): every exception escaping
/// the pipeline becomes a JSON envelope with the right status code, and nothing sensitive reaches the log.
/// </summary>
[Trait("Api Unit Tests", "Exception middleware.")]
public class ExceptionMiddlewareTests
{
    /// <summary>Captures every log entry written through the factory handed to the middleware.</summary>
    private sealed class CapturingLoggerProvider : ILoggerProvider, ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public List<Dictionary<string, object>> Fields { get; } = [];

        public RequestInfo LoggedRequest => (RequestInfo)Fields.Single()["@RequestInfoJson"];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
            Fields.Add(new Dictionary<string, object>((IEnumerable<KeyValuePair<string, object>>)state));
        }

        public void Dispose()
        {
        }
    }

    private static DefaultHttpContext CreateContext(int? presetStatus = null)
    {
        var services = new ServiceCollection();

        services.AddSingleton(FakeLocalizer.Create().Object);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor());

        var context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };

        context.Request.Method = "POST";
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("api.test");
        context.Request.Path = "/api/v1.0/Users";
        context.Response.Body = new MemoryStream();

        if (presetStatus.HasValue)
            context.Response.StatusCode = presetStatus.Value;

        return context;
    }

    private static async Task<JsonElement> ReadEnvelopeAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(context.Response.Body);

        return document.RootElement.Clone();
    }

    private static string FirstMessage(JsonElement envelope) => envelope.GetProperty("messages")[0].GetProperty("message").GetString();

    private static string FirstKey(JsonElement envelope) => envelope.GetProperty("messages")[0].GetProperty("key").GetString();

    private static MilvaExceptionHandlingMiddleware Middleware(Exception toThrow, ILoggerFactory loggerFactory = null)
        => ExceptionHandling.Create(_ => throw toThrow, loggerFactory);

    private static PostgresException Postgres(string sqlState, string message = "db error") => new(message, "ERROR", "ERROR", sqlState);

    [Fact]
    public async Task Invoke_ShouldPassThrough_WhenNextDoesNotThrow()
    {
        // Arrange
        var context = CreateContext();
        var nextCalled = false;
        var middleware = ExceptionHandling.Create(_ => { nextCalled = true; return Task.CompletedTask; });

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        nextCalled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(200);
        context.Response.Body.Length.Should().Be(0);
    }

    [Fact]
    public async Task Invoke_ShouldWrite403Envelope_ForForbiddenUserFriendlyException()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(new MilvaUserFriendlyException(MessageKey.Forbidden)).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(403);
        var envelope = await ReadEnvelopeAsync(context);
        envelope.GetProperty("isSuccess").GetBoolean().Should().BeFalse();
        envelope.GetProperty("statusCode").GetInt32().Should().Be(403);
        FirstMessage(envelope).Should().Be(MessageKey.Forbidden);
        context.Items.Should().ContainKey(nameof(Exception));
    }

    [Fact]
    public async Task Invoke_ShouldWrite404Envelope_ForNotFoundUserFriendlyException()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(new MilvaUserFriendlyException(MessageKey.UserNotFound)).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(404);
        var envelope = await ReadEnvelopeAsync(context);
        envelope.GetProperty("statusCode").GetInt32().Should().Be(404);
        FirstMessage(envelope).Should().Be(MessageKey.UserNotFound);
    }

    [Fact]
    public async Task Invoke_ShouldWrite400Envelope_ForUserFriendlyExceptionWithUnknownKey()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(new MilvaUserFriendlyException("SomeBusinessRule")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(400);
        var envelope = await ReadEnvelopeAsync(context);
        FirstMessage(envelope).Should().Be("SomeBusinessRule");
        FirstKey(envelope).Should().Be("SomeBusinessRule");
    }

    [Fact]
    public async Task Invoke_ShouldFormatExceptionObjects_IntoTheLocalizedMessage()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(new MilvaUserFriendlyException(MessageKey.MaxLengthReached, new object[] { "Title", 200 })).InvokeAsync(context);

        // Assert
        var envelope = await ReadEnvelopeAsync(context);
        FirstMessage(envelope).Should().Be(MessageKey.MaxLengthReached + "|Title,200");
        FirstKey(envelope).Should().Be(MessageKey.MaxLengthReached);
    }

    [Fact]
    public async Task Invoke_ShouldKeepPreset401_AndUseUnauthorizedKey()
    {
        // Arrange: the auth layer already set 401 before a user-friendly exception surfaced.
        var context = CreateContext(presetStatus: 401);

        // Act
        await Middleware(new MilvaUserFriendlyException()).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(401);
        var envelope = await ReadEnvelopeAsync(context);
        envelope.GetProperty("statusCode").GetInt32().Should().Be(401);
        FirstMessage(envelope).Should().Be(MessageKey.Unauthorized);
    }

    [Theory]
    [InlineData(401, null, MessageKey.Unauthorized)]
    [InlineData(401, MessageKey.SessionTimeout, MessageKey.SessionTimeout)]
    [InlineData(403, null, MessageKey.Forbidden)]
    [InlineData(403, MessageKey.Locked, MessageKey.Locked)]
    [InlineData(403, MessageKey.OrganizationForbidden, MessageKey.OrganizationForbidden)]
    [InlineData(419, null, MessageKey.SessionTimeout)]
    public async Task Invoke_ShouldWriteTheStatusAndTheKeyOfTheThrowHelpers(int statusCode, string messageKey, string expectedKey)
    {
        // Arrange: a key passed to the helper overrides the default key of the status code.
        var context = CreateContext();

        var middleware = ExceptionHandling.Create(c =>
        {
            switch (statusCode)
            {
                case 401:
                    c.Response.ThrowWithUnauthorized(messageKey);
                    break;
                case 403:
                    c.Response.ThrowWithForbidden(messageKey);
                    break;
                default:
                    c.Response.ThrowWithSessionTimeout(messageKey);
                    break;
            }

            return Task.CompletedTask;
        });

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        await AssertBodyAsync(context, statusCode, expectedKey, MessageType.Warning);
    }

    [Fact]
    public async Task Invoke_ShouldKeep419_AndUseSessionTimeoutKey()
    {
        // Arrange
        var context = CreateContext(presetStatus: StatusCodes.Status419AuthenticationTimeout);

        // Act
        await Middleware(new MilvaUserFriendlyException("ignored")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(419);
        FirstMessage(await ReadEnvelopeAsync(context)).Should().Be(MessageKey.SessionTimeout);
    }

    [Fact]
    public async Task Invoke_ShouldWrite409_ForPostgresUniqueViolation()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(Postgres("23505")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(409);
        var envelope = await ReadEnvelopeAsync(context);
        envelope.GetProperty("statusCode").GetInt32().Should().Be(409);
        FirstMessage(envelope).Should().Be(MessageKey.PostgreDuplicateDataException);
    }

    [Fact]
    public async Task Invoke_ShouldWrite409_ForConfiguredForeignKeyViolationCode()
    {
        // Arrange: whatever code MessageConstant declares as the FK violation is answered with 409.
        var context = CreateContext();

        // Act
        await Middleware(Postgres(MessageConstant.ForeignKeyViolationPgCode)).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(409);
        FirstMessage(await ReadEnvelopeAsync(context)).Should().Be(MessageKey.PostgreBasedException);
    }

    [Fact]
    public async Task Invoke_ShouldWrite409_ForRealPostgresForeignKeyViolation()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(Postgres("23503")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task Invoke_ShouldWrite409_ForSeedProtectionTrigger()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(Postgres(MessageConstant.DefaultDataCannotModifyPgCode, MessageConstant.DefaultDataCannotModifyPgMessage + " modified")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(409);
        FirstMessage(await ReadEnvelopeAsync(context)).Should().Be(MessageKey.DefaultValueCannotModify);
    }

    [Fact]
    public async Task Invoke_ShouldWrite500_ForOtherPostgresErrors()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(Postgres("42P01")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(500);
        var envelope = await ReadEnvelopeAsync(context);
        envelope.GetProperty("statusCode").GetInt32().Should().Be(500);
        FirstMessage(envelope).Should().Be(MessageKey.PostgreBasedException);
    }

    [Fact]
    public async Task Invoke_ShouldUnwrapPostgresInnerException_FromGenericException()
    {
        // Arrange: EF wraps provider errors in DbUpdateException-like exceptions with the PostgresException inside.
        var context = CreateContext();

        // Act
        await Middleware(new InvalidOperationException("outer", Postgres("23505"))).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(409);
        FirstMessage(await ReadEnvelopeAsync(context)).Should().Be(MessageKey.PostgreDuplicateDataException);
    }

    [Fact]
    public async Task Invoke_ShouldWrite500_ForGenericException()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(new InvalidOperationException("boom")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(500);
        var envelope = await ReadEnvelopeAsync(context);
        envelope.GetProperty("isSuccess").GetBoolean().Should().BeFalse();
        envelope.GetProperty("statusCode").GetInt32().Should().Be(500);
        FirstMessage(envelope).Should().Be(MessageKey.UnhandledException);
    }

    [Fact]
    public async Task Invoke_ShouldLogRequestWithRedactedSensitiveHeaders_WhenLoggerEnabled()
    {
        // Arrange
        var provider = new CapturingLoggerProvider();
        using var loggerFactory = new LoggerFactory([provider]);
        var context = CreateContext();

        context.Request.Headers.Authorization = "Bearer super-secret-token";
        context.Request.Headers.Cookie = "session=abc123";
        context.Request.Headers["X-Client"] = "unit-test";

        // Act
        await Middleware(new InvalidOperationException("boom"), loggerFactory).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(500);
        provider.Entries.Should().ContainSingle(e => e.Level == LogLevel.Error);

        var logged = provider.Entries.Single(e => e.Level == LogLevel.Error).Message;

        // The request info is a structured property, so only its absence of secrets is observable on the message.
        logged.Should().NotContain("super-secret-token");
        logged.Should().NotContain("abc123");
        logged.Should().Contain("boom");
    }

    [Theory]
    [InlineData("Authorization")]
    [InlineData("authorization")]
    [InlineData("Proxy-Authorization")]
    [InlineData("Cookie")]
    [InlineData("Set-Cookie")]
    [InlineData(BootstrapOptions.InitKeyHeaderName)]
    public async Task RedactHeaders_ShouldMaskSensitiveHeaders_CaseInsensitively(string headerName)
    {
        // Arrange
        var headers = new HeaderDictionary
        {
            [headerName] = "secret-value",
            ["X-Client"] = "unit-test"
        };

        // Act
        var redacted = await RedactHeadersAsync(headers);

        // Assert
        redacted[headerName].Should().Be("***");
        redacted["X-Client"].Should().Be("unit-test");
        redacted.Values.Should().NotContain("secret-value");
    }

    [Fact]
    public async Task RedactHeaders_ShouldJoinMultiValueHeaders()
    {
        // Arrange
        var headers = new HeaderDictionary { ["Accept"] = new Microsoft.Extensions.Primitives.StringValues(["a", "b"]) };

        // Act
        var redacted = await RedactHeadersAsync(headers);

        // Assert
        redacted["Accept"].Should().Be("a,b");
    }

    [Theory]
    [InlineData("X-Api-Key")]
    [InlineData("X-Session-Id")]
    [InlineData("Idempotency-Key")]
    public async Task RedactHeaders_ShouldKeepTheValuesOfTheOtherHeaders(string headerName)
    {
        // Act
        var redacted = await RedactHeadersAsync(new HeaderDictionary { [headerName] = "value" });

        // Assert
        redacted[headerName].Should().Be("value");
    }

    /// <summary>The headers as they are written to the log entry of a failed request.</summary>
    private static async Task<Dictionary<string, string>> RedactHeadersAsync(IHeaderDictionary headers)
    {
        var provider = new CapturingLoggerProvider();
        using var loggerFactory = new LoggerFactory([provider]);
        var context = CreateContext();

        foreach (var header in headers)
            context.Request.Headers[header.Key] = header.Value;

        await Middleware(new InvalidOperationException("boom"), loggerFactory).InvokeAsync(context);

        return provider.LoggedRequest.Headers.Should().BeOfType<Dictionary<string, string>>().Subject;
    }

    [Fact]
    public async Task Invoke_ShouldLogTheRequestAndTheException()
    {
        // Arrange
        var provider = new CapturingLoggerProvider();
        using var loggerFactory = new LoggerFactory([provider]);
        var context = CreateContext();
        var exception = Postgres("42P01", "relation does not exist");

        context.Request.PathBase = "/base";
        context.Request.QueryString = new QueryString("?token=abc&page=1");
        context.Request.ContentLength = 12;

        // Act: the provider's exception is logged, not the one that wraps it.
        await Middleware(new InvalidOperationException("outer", exception), loggerFactory).InvokeAsync(context);

        // Assert
        var fields = provider.Fields.Should().ContainSingle().Subject;

        fields["{OriginalFormat}"].Should().Be(LogTemplate.ExceptionWithRequest);
        fields["message"].Should().Be(exception.Message);
        fields["Severity"].Should().Be("Information");
        fields["Timestamp"].Should().BeOfType<DateTimeOffset>();
        fields["Method"].Should().Be("POST");
        fields["Path"].Should().Be(context.Request.Path);
        fields["@Exception"].Should().Be(exception.ToString());

        provider.LoggedRequest.Method.Should().Be("POST");
        provider.LoggedRequest.AbsoluteUri.Should().Be("https://api.test/base/api/v1.0/Users?token=abc&page=1");
        provider.LoggedRequest.QueryString.Should().Be("?token=abc&page=1");
        provider.LoggedRequest.ContentLength.Should().Be(12);
        provider.LoggedRequest.Body.Should().BeNull();
    }

    [Theory]
    [InlineData(MessageKey.Forbidden)]
    [InlineData(MessageKey.PostgreBasedException)]
    public async Task Invoke_ShouldNotLog_ForUserFriendlyExceptions(string messageKey)
    {
        // Arrange: also when the key is answered with 500.
        var provider = new CapturingLoggerProvider();
        using var loggerFactory = new LoggerFactory([provider]);

        // Act
        await Middleware(new MilvaUserFriendlyException(messageKey), loggerFactory).InvokeAsync(CreateContext());

        // Assert
        provider.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Invoke_ShouldWrite500_ForAnUnreachableDatabase()
    {
        // Arrange: a connection failure is an NpgsqlException without a SQL state, not an answer of PostgreSQL.
        var context = CreateContext();

        // Act
        await Middleware(new NpgsqlException("connection refused")).InvokeAsync(context);

        // Assert
        await AssertBodyAsync(context, 500, MessageKey.UnhandledException, MessageType.Error);
    }

    [Fact]
    public async Task Invoke_ShouldWrite500_ForBadHttpRequestException()
    {
        // Arrange
        var context = CreateContext();

        // Act
        await Middleware(new BadHttpRequestException("Request body too large.", StatusCodes.Status413PayloadTooLarge)).InvokeAsync(context);

        // Assert
        await AssertBodyAsync(context, 500, MessageKey.UnhandledException, MessageType.Error);
    }

    [Fact]
    public async Task Invoke_ShouldWrite500_WhenTheClientAbortedTheRequest()
    {
        // Arrange: nobody reads the body, but the status code reaches the access logs and the metrics.
        var provider = new CapturingLoggerProvider();
        using var loggerFactory = new LoggerFactory([provider]);
        var context = CreateContext();

        context.RequestAborted = new CancellationToken(canceled: true);

        // Act
        await Middleware(new OperationCanceledException(), loggerFactory).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(500);
        provider.Entries.Should().ContainSingle(e => e.Level == LogLevel.Error);
    }

    [Theory]
    [InlineData(null, null, 404, MessageKey.UserNotFound, MessageType.Warning)]
    [InlineData("23505", null, 409, MessageKey.PostgreDuplicateDataException, MessageType.Warning)]
    [InlineData("42P01", null, 500, MessageKey.PostgreBasedException, MessageType.Warning)]
    [InlineData(null, "boom", 500, MessageKey.UnhandledException, MessageType.Error)]
    public async Task Invoke_ShouldWriteTheSameBodyAsTheOtherFailures(string sqlState, string message, int statusCode, string messageKey, MessageType messageType)
    {
        // Arrange
        var context = CreateContext();

        Exception exception = sqlState != null ? Postgres(sqlState) : message != null ? new InvalidOperationException(message) : new MilvaUserFriendlyException(messageKey);

        // Act
        await Middleware(exception).InvokeAsync(context);

        // Assert
        await AssertBodyAsync(context, statusCode, messageKey, messageType);
        context.Response.Headers.CacheControl.Should().BeEmpty();
    }

    /// <summary>Compares the whole body and its content type with the envelope <see cref="ErrorResponseWriter"/> writes. The key travels with the message.</summary>
    private static async Task AssertBodyAsync(HttpContext context, int statusCode, string messageKey, MessageType messageType)
    {
        var expected = CreateContext();

        await ErrorResponseWriter.WriteAsync(expected, messageKey, statusCode, messageType);

        context.Response.StatusCode.Should().Be(statusCode);
        context.Response.ContentType.Should().Be(expected.Response.ContentType);
        ReadBody(context).Should().Be(ReadBody(expected)).And.Contain($"\"key\":\"{messageKey}\"");
    }

    private static string ReadBody(HttpContext context) => Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());

    [Fact]
    public async Task Invoke_ShouldNotLog_ForConstraintViolations()
    {
        // Arrange: duplicate data is the caller's problem, not an incident worth an error log line.
        var provider = new CapturingLoggerProvider();
        using var loggerFactory = new LoggerFactory([provider]);
        var context = CreateContext();

        // Act
        await Middleware(Postgres("23505"), loggerFactory).InvokeAsync(context);

        // Assert
        provider.Entries.Should().NotContain(e => e.Level == LogLevel.Error);
    }

    [Fact]
    public async Task Invoke_ShouldNotRewriteTheResponse_WhenResponseAlreadyStarted()
    {
        // Arrange: when a response already started nothing is rewritten (would throw mid-stream) and the request ends without an exception.
        var context = CreateContext();
        var body = context.Response.Body;
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature(body));

        // Act
        await Middleware(new InvalidOperationException("boom")).InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(200);
        body.Length.Should().Be(0);
    }

    [Fact]
    public async Task ErrorResponseWriter_ShouldDoNothing_WhenResponseHasStarted()
    {
        // Arrange
        var context = CreateContext();
        var body = context.Response.Body;
        context.Features.Set<IHttpResponseFeature>(new StartedResponseFeature(body));

        // Act
        await ErrorResponseWriter.WriteAsync(context, MessageKey.Forbidden, 403);

        // Assert
        body.Length.Should().Be(0);
    }

    /// <summary>Response feature reporting <c>HasStarted = true</c>.</summary>
    private sealed class StartedResponseFeature(Stream body) : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = 200;

        public string ReasonPhrase { get; set; }

        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        public Stream Body { get; set; } = body;

        public bool HasStarted => true;

        public void OnStarting(Func<object, Task> callback, object state)
        {
        }

        public void OnCompleted(Func<object, Task> callback, object state)
        {
        }
    }
}
