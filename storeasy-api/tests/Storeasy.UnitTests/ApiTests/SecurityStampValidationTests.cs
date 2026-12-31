using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.Caching.Redis.Accessor;
using Milvasoft.Middlewares;
using Moq;
using Storeasy.Api.Middlewares;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Helpers;
using Storeasy.Application.Utils.Models;
using Storeasy.Domain;
using Storeasy.UnitTests.TestSupport;
using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Json;

namespace Storeasy.UnitTests.ApiTests;

/// <summary>
/// Token revocation with the registrations of the application: the stamp of the token is compared with the cached stamp of
/// the user, or with the one in the database when the cache has none or is unreachable. The token of a session signed out on its own is
/// rejected by <see cref="TokenRevocationMiddleware"/>.
/// </summary>
[Trait("Api Unit Tests", "Security stamp validation.")]
public class SecurityStampValidationTests
{
    private const string _currentStamp = "current-stamp";
    private const string _accessToken = "access-token";

    private readonly Mock<IRedisAccessor> _cache = new();
    private readonly Mock<IStoreasyRepositoryBase<User>> _users = new();
    private readonly Mock<ITokenRevocationList> _revocationList = new();

    public SecurityStampValidationTests()
    {
        _cache.Setup(c => c.IsConnected()).Returns(true);
        _cache.Setup(c => c.GetAsync<string>(new CacheKeys(new CacheKeyOptions()).SecurityStamp(42))).ReturnsAsync(_currentStamp);
    }

    [Theory]
    [InlineData("42", _currentStamp, true)]
    [InlineData("42", "revoked-stamp", false)]
    [InlineData("42", "CURRENT-STAMP", false)]
    [InlineData("42", "", false)]
    [InlineData("42", null, false)]
    [InlineData("43", _currentStamp, false)]
    [InlineData("not-a-number", _currentStamp, false)]
    [InlineData(null, _currentStamp, false)]
    public async Task AuthenticatedRequest_ShouldPassOnlyWithTheCurrentStampOfTheUser(string userId, string stamp, bool shouldPass)
    {
        // Act
        var (context, passed) = await SendAsync(AuthenticatedUser(userId, stamp));

        // Assert
        passed.Should().Be(shouldPass);

        if (!shouldPass)
            await AssertEnvelopeAsync(context, StatusCodes.Status401Unauthorized, MessageKey.Unauthorized);
    }

    [Theory]
    [InlineData(_currentStamp, true)]
    [InlineData("revoked-stamp", false)]
    public async Task AuthenticatedRequest_ShouldBeCheckedAgainstTheDatabase_WhenRedisIsDisconnected(string stamp, bool shouldPass)
    {
        // Arrange
        _cache.Setup(c => c.IsConnected()).Returns(false);
        SetupDatabaseRead().ReturnsAsync(_currentStamp);

        // Act
        var (context, passed) = await SendAsync(AuthenticatedUser("42", stamp));

        // Assert
        passed.Should().Be(shouldPass);
        _cache.Verify(c => c.GetAsync<string>(It.IsAny<string>()), Times.Never);

        if (!shouldPass)
            await AssertEnvelopeAsync(context, StatusCodes.Status401Unauthorized, MessageKey.Unauthorized);
    }

    [Fact]
    public async Task AnonymousRequest_ShouldPassWithoutReadingAStamp()
    {
        // Act
        var (_, passed) = await SendAsync(new ClaimsPrincipal(new ClaimsIdentity()));

        // Assert
        passed.Should().BeTrue();
        _cache.Verify(c => c.GetAsync<string>(It.IsAny<string>()), Times.Never);
        _revocationList.Verify(l => l.IsRevokedAsync(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("42")]
    [InlineData(null)]
    public async Task StoreasyToken_ShouldPassWithoutAStamp(string userId)
    {
        // Arrange: a personal access token belongs to a user, a CI or upload token does not. Neither is a session.
        var user = AuthenticatedUser(userId, null, new Claim(TokenClaimNames.Kind, "1"));

        // Act
        var (_, passed) = await SendAsync(user);

        // Assert
        passed.Should().BeTrue();
        _cache.Verify(c => c.GetAsync<string>(It.IsAny<string>()), Times.Never);
        _revocationList.Verify(l => l.IsRevokedAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task TokenOfASignedOutSession_ShouldBe401_AlthoughItsStampIsCurrent()
    {
        // Arrange
        _revocationList.Setup(l => l.IsRevokedAsync(_accessToken)).ReturnsAsync(true);

        // Act
        var (context, passed) = await SendAsync(AuthenticatedUser("42", _currentStamp));

        // Assert
        passed.Should().BeFalse();
        await AssertEnvelopeAsync(context, StatusCodes.Status401Unauthorized, MessageKey.Unauthorized);
    }

    [Fact]
    public async Task AuthenticatedRequest_ShouldBeRejectedWith500_WhenTheStampCannotBeRead()
    {
        // Arrange
        _cache.Setup(c => c.IsConnected()).Returns(false);
        SetupDatabaseRead().ThrowsAsync(new InvalidOperationException("The database is unreachable."));

        // Act
        var (context, passed) = await SendAsync(AuthenticatedUser("42", _currentStamp));

        // Assert
        passed.Should().BeFalse();
        context.Items[nameof(Exception)].Should().BeOfType<InvalidOperationException>();
        await AssertEnvelopeAsync(context, StatusCodes.Status500InternalServerError, MessageKey.UnhandledException);
    }

    private Moq.Language.Flow.ISetup<IStoreasyRepositoryBase<User>, Task<string>> SetupDatabaseRead()
        => _users.Setup(u => u.GetFirstOrDefaultAsync(It.IsAny<Expression<Func<User, bool>>>(),
                                                      It.IsAny<Expression<Func<User, string>>>(),
                                                      It.IsAny<Expression<Func<string, bool>>>(),
                                                      It.IsAny<bool>(),
                                                      It.IsAny<bool>(),
                                                      It.IsAny<CancellationToken>()));

    private static ClaimsPrincipal AuthenticatedUser(string userId, string stamp, params Claim[] otherClaims)
    {
        List<Claim> claims = [new(ClaimTypes.Name, "test-user"), .. otherClaims];

        if (userId is not null)
            claims.Add(new(GlobalConstant.UserIdClaimName, userId));

        if (stamp is not null)
            claims.Add(new(GlobalConstant.SessionStampClaimName, stamp));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuthType"));
    }

    private async Task<(HttpContext Context, bool Passed)> SendAsync(ClaimsPrincipal user)
    {
        var context = new DefaultHttpContext { User = user };

        context.Request.Headers.Authorization = $"Bearer {_accessToken}";
        context.Response.Body = new MemoryStream();

        using var serviceProvider = InfrastructureServices.Create(context, services =>
        {
            services.AddSingleton(_cache.Object);
            services.AddSingleton(_users.Object);
            services.AddSingleton(_revocationList.Object);
        });
        using var scope = serviceProvider.CreateScope();

        context.RequestServices = scope.ServiceProvider;

        var passed = false;
        var app = new ApplicationBuilder(serviceProvider);

        // The order of Program.cs.
        app.UseMilvaSecurityStampValidation();
        app.UseMiddleware<TokenRevocationMiddleware>();
        app.Run(_ =>
        {
            passed = true;

            return Task.CompletedTask;
        });

        await ExceptionHandling.Create(app.Build()).InvokeAsync(context);

        return (context, passed);
    }

    private static async Task AssertEnvelopeAsync(HttpContext context, int statusCode, string messageKey)
    {
        context.Response.StatusCode.Should().Be(statusCode);
        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(context.Response.Body);

        document.RootElement.GetProperty("statusCode").GetInt32().Should().Be(statusCode);
        document.RootElement.GetProperty("messages")[0].GetProperty("message").GetString().Should().Be(messageKey);
    }
}
