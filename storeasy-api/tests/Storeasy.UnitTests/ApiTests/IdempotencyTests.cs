using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Identity.Builder;
using Milvasoft.Middlewares.Idempotency;
using Moq;
using Storeasy.Application.Utils.Constants;
using Storeasy.Infrastructure;
using Storeasy.Infrastructure.Utils;
using Storeasy.UnitTests.TestSupport;
using System.Security.Claims;
using System.Text;

namespace Storeasy.UnitTests.ApiTests;

/// <summary>
/// <see cref="MilvaIdempotentAttribute"/> with the registrations of the application (<see cref="IdempotentRequest"/>). The expected keys and
/// fingerprints are the ones of the attribute this application had before, so the rows written back then are still recognized.
/// </summary>
[Trait("Api Unit Tests", "Idempotency keys.")]
public class IdempotencyTests
{
    private const string _template = "api/v1/things";
    private const string _clientKey = "abc-1";
    private const string _storeKey = "42:abc-1";

    private sealed class Harness
    {
        public Mock<IIdempotencyStore> Store { get; } = new();

        public DefaultHttpContext Http { get; }

        public int NextCalls { get; private set; }

        private readonly ActionDescriptor _descriptor;

        public Harness(string body = "", string template = _template, string userId = "42", string clientKey = _clientKey)
        {
            var services = new ServiceCollection();

            services.AddLogging();
            services.AddSingleton(FakeLocalizer.Create().Object);
            services.AddMilvaCurrentUser(options => options.UserIdClaimType = GlobalConstant.UserIdClaimName);
            services.AddIdempotency();
            services.RemoveAll<IIdempotencyStore>();
            services.AddSingleton(Store.Object);

            Http = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            Http.RequestServices.GetRequiredService<IHttpContextAccessor>().HttpContext = Http;

            var bytes = Encoding.UTF8.GetBytes(body);

            Http.Request.Method = "POST";
            Http.Request.Body = new MemoryStream(bytes);
            Http.Request.ContentLength = bytes.Length;
            Http.Response.Body = new MemoryStream();

            if (clientKey != null)
                Http.Request.Headers["Idempotency-Key"] = clientKey;

            if (userId != null)
                Http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(GlobalConstant.UserIdClaimName, userId)], "test"));

            _descriptor = new ActionDescriptor { AttributeRouteInfo = new AttributeRouteInfo { Template = template } };

            Returns(IdempotencyReservation.Acquired);
        }

        public void Returns(Func<string, string, IdempotencyReservation> reservation)
            => Store.Setup(s => s.ReserveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((string key, string fingerprint, TimeSpan _, CancellationToken _) => reservation(key, fingerprint));

        /// <summary>Runs the filter behind the exception handling of the application, as a request does.</summary>
        public Task SendAsync(Func<HttpContext, Task<IActionResult>> action = null) => ExceptionHandling.Create(async http =>
        {
            var actionContext = new ActionContext(http, new RouteData(), _descriptor);
            var executing = new ResourceExecutingContext(actionContext, [], []);
            var filter = (IAsyncResourceFilter)new MilvaIdempotentAttribute().CreateInstance(http.RequestServices);

            await filter.OnResourceExecutionAsync(executing, async () =>
            {
                NextCalls++;

                var result = action == null ? new EmptyResult() : await action(http);

                return new ResourceExecutedContext(actionContext, []) { Result = result };
            });

            if (executing.Result != null)
                await executing.Result.ExecuteResultAsync(actionContext);
        }).InvokeAsync(Http);

        public string ReadResponse() => Encoding.UTF8.GetString(((MemoryStream)Http.Response.Body).ToArray());

        public void VerifyReserved(string key, string fingerprint)
            => Store.Verify(s => s.ReserveAsync(key, It.Is<string>(f => string.Equals(f, fingerprint, StringComparison.OrdinalIgnoreCase)), TimeSpan.FromSeconds(60), It.IsAny<CancellationToken>()), Times.Once);

        public void VerifyNotReserved()
            => Store.Verify(s => s.ReserveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static async Task<IActionResult> WriteJsonAsync(HttpContext http, Response response, string body)
    {
        http.Response.ContentType = "application/json; charset=utf-8";

        await http.Response.WriteAsync(body);

        return new ObjectResult(response);
    }

    private static string Body(int length) => string.Concat(Enumerable.Repeat("0123456789abcdef", (length / 16) + 1))[..length];

    [Theory]
    [InlineData(0, "e86003257fe64e9d25905882499f7ff631e0e69db191abd6829e2c6ffdc8c67b")]
    [InlineData(16, "109f49b688dd7db11e798bee545eb91e59d5de85cfc8311c47fec09d89958ea3")]
    [InlineData(262144, "74f7cd47444049a63fa6b91536017fc0879aa966c1aa288e4035e7869725f9f5")]
    [InlineData(262145, "74f7cd47444049a63fa6b91536017fc0879aa966c1aa288e4035e7869725f9f5")]
    [InlineData(300000, "74f7cd47444049a63fa6b91536017fc0879aa966c1aa288e4035e7869725f9f5")]
    public async Task KeyAndFingerprint_ShouldBeTheOnesOfTheStoredRows(int bodyLength, string fingerprint)
    {
        // Arrange
        var harness = new Harness(Body(bodyLength));

        // Act
        await harness.SendAsync();

        // Assert
        harness.VerifyReserved(_storeKey, fingerprint);
        harness.NextCalls.Should().Be(1);
    }

    [Fact]
    public async Task Fingerprint_ShouldBeTheOneOfTheStoredRows_ForAnEndpointLongerThanItsColumn()
    {
        // Arrange
        var harness = new Harness(Body(5), new string('x', 200));

        // Act
        await harness.SendAsync();

        // Assert
        harness.VerifyReserved(_storeKey, "c7229722404f3e27b37bf6a16a3853e95b91325c363a1220e01b3f3cdf75354b");
    }

    [Fact]
    public async Task Fingerprint_ShouldBeTheSha256OfTheEndpointAndTheBody()
    {
        // Arrange: the value of printf 'POST api/v1/things{"name":"Viewer"}' | sha256sum
        var harness = new Harness("""{"name":"Viewer"}""");
        string bodySeenByTheAction = null;

        // Act
        await harness.SendAsync(async http =>
        {
            bodySeenByTheAction = await new StreamReader(http.Request.Body).ReadToEndAsync(TestContext.Current.CancellationToken);

            return new EmptyResult();
        });

        // Assert
        harness.VerifyReserved(_storeKey, "eade32b365bdb95f0334c447c83d66ba553f398ca840d2ba8c48005aea22f7ed");
        bodySeenByTheAction.Should().Be("""{"name":"Viewer"}""", "the body is read again by model binding");
    }

    [Fact]
    public void SplitKey_ShouldReturnTheColumnsOfThePrimaryKey()
    {
        IdempotentRequest.SplitKey(_storeKey).Should().Be((42, _clientKey));
    }

    [Theory]
    [InlineData("not a valid key!")]
    [InlineData("abc.1")]
    [InlineData("")]
    [InlineData("a123456789a123456789a123456789a123456789a123456789a123456789a1234")]
    public async Task MalformedKey_ShouldBe400(string clientKey)
    {
        // Arrange
        var harness = new Harness(clientKey: clientKey);

        // Act
        await harness.SendAsync();

        // Assert
        harness.Http.Response.StatusCode.Should().Be(400);
        harness.ReadResponse().Should().Be("""{"isSuccess":false,"statusCode":400,"messages":[{"key":"","message":"InvalidIdempotencyKey","type":5}]}""");
        harness.NextCalls.Should().Be(0);
        harness.VerifyNotReserved();
    }

    [Theory]
    [InlineData(null, _clientKey)]
    [InlineData("42", null)]
    [InlineData("not-a-number", _clientKey)]
    public async Task RequestWithoutUserOrKey_ShouldRunUntouched(string userId, string clientKey)
    {
        // Arrange
        var harness = new Harness(userId: userId, clientKey: clientKey);

        // Act
        await harness.SendAsync();

        // Assert
        harness.NextCalls.Should().Be(1);
        harness.VerifyNotReserved();
    }

    [Fact]
    public async Task KeyOfAnotherRequest_ShouldBe409()
    {
        // Arrange
        var harness = new Harness();
        harness.Returns((key, _) => IdempotencyReservation.InProgress(key, "00"));

        // Act
        await harness.SendAsync();

        // Assert
        harness.Http.Response.StatusCode.Should().Be(409);
        harness.ReadResponse().Should().Be("""{"isSuccess":false,"statusCode":409,"messages":[{"key":"","message":"IdempotencyKeyReused","type":5}]}""");
        harness.Http.Response.Headers.RetryAfter.Should().BeEmpty();
        harness.NextCalls.Should().Be(0);
    }

    [Fact]
    public async Task RetryWhileTheFirstAttemptRuns_ShouldBe409WithRetryAfter()
    {
        // Arrange
        var harness = new Harness();
        harness.Returns(IdempotencyReservation.InProgress);

        // Act
        await harness.SendAsync();

        // Assert
        harness.Http.Response.StatusCode.Should().Be(409);
        harness.Http.Response.ContentType.Should().Be("application/json; charset=utf-8");
        harness.ReadResponse().Should().Be("""{"isSuccess":false,"statusCode":409,"messages":[{"key":"","message":"RequestInProgress","type":5}]}""");
        harness.Http.Response.Headers.RetryAfter.ToString().Should().Be("1");
        harness.NextCalls.Should().Be(0);
    }

    [Fact]
    public async Task CompletedKey_ShouldReplayTheStoredResponse()
    {
        // Arrange
        const string storedBody = """{"data":7,"isSuccess":true,"statusCode":200}""";
        var harness = new Harness();
        harness.Returns((key, fingerprint) => IdempotencyReservation.Completed(key, fingerprint, new IdempotentResponse
        {
            StatusCode = 200,
            ContentType = "application/json; charset=utf-8",
            Body = Encoding.UTF8.GetBytes(storedBody)
        }));

        // Act
        await harness.SendAsync();

        // Assert
        harness.Http.Response.StatusCode.Should().Be(200);
        harness.Http.Response.ContentType.Should().Be("application/json; charset=utf-8");
        harness.ReadResponse().Should().Be(storedBody);
        harness.NextCalls.Should().Be(0);
    }

    [Fact]
    public async Task SuccessfulAttempt_ShouldBeStoredAndAnswered()
    {
        // Arrange
        const string body = """{"data":7,"isSuccess":true,"statusCode":200}""";
        var harness = new Harness();

        // Act
        await harness.SendAsync(http => WriteJsonAsync(http, Response<int>.Success(7), body));

        // Assert
        harness.Store.Verify(s => s.CompleteAsync(It.Is<IdempotencyReservation>(r => r.Key == _storeKey),
                                                  It.Is<IdempotentResponse>(r => Encoding.UTF8.GetString(r.Body) == body),
                                                  It.IsAny<TimeSpan>(),
                                                  CancellationToken.None), Times.Once);
        harness.ReadResponse().Should().Be(body);
    }

    [Fact]
    public async Task ResponseLargerThan16Kb_ShouldNotBeGivenToTheStore()
    {
        // Arrange
        var body = Body((16 * 1024) + 1);
        var harness = new Harness();

        // Act
        await harness.SendAsync(http => WriteJsonAsync(http, Response.Success(), body));

        // Assert
        harness.Store.Verify(s => s.CompleteAsync(It.IsAny<IdempotencyReservation>(), It.Is<IdempotentResponse>(r => r.Body == null), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Once);
        harness.ReadResponse().Should().Be(body);
    }

    [Fact]
    public async Task FailedAttempt_ShouldReleaseTheKey()
    {
        // Arrange
        var harness = new Harness();

        // Act
        await harness.SendAsync(http => WriteJsonAsync(http, Response.Error("failed"), "{}"));

        // Assert
        harness.Store.Verify(s => s.ReleaseAsync(It.Is<IdempotencyReservation>(r => r.Key == _storeKey), CancellationToken.None), Times.Once);
        harness.Store.Verify(s => s.CompleteAsync(It.IsAny<IdempotencyReservation>(), It.IsAny<IdempotentResponse>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UnreachableStore_ShouldBe503WithRetryAfterAndRunNothing()
    {
        // Arrange
        var harness = new Harness();
        harness.Returns((_, _) => throw new InvalidOperationException("down"));

        // Act
        await harness.SendAsync();

        // Assert
        harness.Http.Response.StatusCode.Should().Be(503);
        harness.ReadResponse().Should().Contain(MessageKey.IdempotencyStoreUnavailable).And.NotContain("down");
        harness.Http.Response.Headers.RetryAfter.ToString().Should().Be("1");
        harness.NextCalls.Should().Be(0);
    }
}
