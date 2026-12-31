using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Milvasoft.Core.Exceptions;
using Milvasoft.Identity.Abstract;
using Milvasoft.Identity.Accessor;
using Milvasoft.Middlewares.Http;
using Storeasy.Application.Utils.Constants;
using Storeasy.Application.Utils.Extensions;
using Storeasy.Domain.Enums;
using Storeasy.UnitTests.TestSupport;
using Moq;
using System.Net;
using System.Security.Claims;

namespace Storeasy.UnitTests.UtilsTests;

[Trait("Utils Unit Tests", "Extensions unit tests.")]
public class ExtensionsTests
{
    [Fact]
    public void GenerateMetadata_ShouldReturnTrue_HeaderExistsAndIsTrue()
    {
        // Arrange
        var headers = new HeaderDictionary
        {
            { GlobalConstant.GenerateMetadataHeaderKey, "true" }
        };
        var httpContext = new DefaultHttpContext();
        foreach (var item in headers)
        {
            httpContext.Request.Headers.Add(item);
        }

        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider.Setup(sp => sp.GetService(typeof(IHttpContextAccessor)))
                       .Returns(new HttpContextAccessor { HttpContext = httpContext });

        // Act
        var result = StoreasyExtensions.GenerateMetadata(serviceProvider.Object);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("Bearer test-token")]
    [InlineData("bearer test-token")]
    [InlineData("test-token")]
    public void GetTokenFromHeader_ShouldReturnToken_HeaderExists(string authorization)
    {
        // Arrange
        var headers = new HeaderDictionary
        {
            { "Authorization", authorization }
        };
        var httpContext = new DefaultHttpContext();

        foreach (var item in headers)
        {
            httpContext.Request.Headers.Add(item);
        }

        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        // Act
        var result = httpContextAccessor.GetTokenFromHeader(allowMissingScheme: true);

        // Assert
        result.Should().Be("test-token");
    }

    [Theory]
    [InlineData("203.0.113.9", "203.0.113.9")]
    [InlineData("::ffff:203.0.113.9", "203.0.113.9")]
    [InlineData("::1", GlobalConstant.DefaultIp)]
    [InlineData(null, null)]
    public void GetClientIpAddress_ShouldReturnTheConnectionAddressAsIPv4(string remoteAddress, string expected)
    {
        // Arrange
        var httpContext = new DefaultHttpContext();

        httpContext.Request.Headers["X-Real-IP"] = "198.51.100.1";
        httpContext.Connection.RemoteIpAddress = remoteAddress == null ? null : IPAddress.Parse(remoteAddress);

        // Act
        var result = httpContext.GetClientIpAddress(alwaysMapToIPv4: true);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsCurrentUser_ShouldReturnTrue_UserNameMatches()
    {
        // Arrange
        var claims = new List<Claim> { new(ClaimTypes.Name, "test-user") };
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = user };
        var httpContextAccessor = new HttpContextAccessor { HttpContext = httpContext };

        // Act
        var result = httpContextAccessor.IsCurrentUser("test-user");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void CurrentUser_ShouldReadIdUserNameAndTypeFromTheClaims()
    {
        // Arrange
        List<Claim> claims =
        [
            new(ClaimTypes.Name, "test-user"),
            new(GlobalConstant.UserIdClaimName, "42"),
            new(GlobalConstant.UserTypeClaimName, nameof(UserType.Manager))
        ];
        using var serviceProvider = InfrastructureServices.Create(new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuthType")) });
        using var scope = serviceProvider.CreateScope();
        var currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();

        // Act & Assert
        currentUser.IsAuthenticated.Should().BeTrue();
        currentUser.GetUserId().Should().Be(42);
        currentUser.GetRequiredUserId<int>().Should().Be(42);
        currentUser.UserName.Should().Be("test-user");
        currentUser.GetUserType().Should().Be(UserType.Manager);
    }

    [Fact]
    public async Task CurrentUser_GetRequiredUserId_ShouldAnswer401_WhenTheIdClaimIsMissing()
    {
        // Arrange
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) };
        using var serviceProvider = InfrastructureServices.Create(httpContext);
        using var scope = serviceProvider.CreateScope();
        var currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();

        httpContext.RequestServices = scope.ServiceProvider;

        // Act
        var act = () => currentUser.GetRequiredUserId<int>();

        await ExceptionHandling.Create(_ => Task.FromResult(currentUser.GetRequiredUserId<int>())).InvokeAsync(httpContext);

        // Assert
        act.Should().Throw<MilvaUserFriendlyException>().WithMessage(MessageKey.Unauthorized);
        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        currentUser.IsAuthenticated.Should().BeFalse();
        currentUser.GetUserId().Should().BeNull();
        currentUser.GetUserType().Should().BeNull();
    }

    [Fact]
    public void CurrentUser_ShouldHaveNoUserId_ForAMachineToken()
    {
        // Arrange: a CI or upload token is authenticated and has a name, but no user.
        List<Claim> claims = [new(ClaimTypes.Name, "ci-token"), new(TokenClaimNames.Kind, "2")];
        using var serviceProvider = InfrastructureServices.Create(new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuthType")) });
        using var scope = serviceProvider.CreateScope();
        var currentUser = scope.ServiceProvider.GetRequiredService<ICurrentUser>();

        // Act & Assert
        currentUser.IsAuthenticated.Should().BeTrue();
        currentUser.UserName.Should().Be("ci-token");
        currentUser.GetUserId().Should().BeNull();
        currentUser.GetUserType().Should().BeNull();
    }

    [Fact]
    public void CurrentUserName_ShouldReturnUserName_UserIsAuthenticated()
    {
        // Arrange
        var claims = new List<Claim> { new(ClaimTypes.Name, "test-user") };
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = user };

        // Act
        var result = httpContext.CurrentUserName();

        // Assert
        result.Should().Be("test-user");
    }

    [Fact]
    public void GetCurrentUserType_ShouldReturnUserType_ClaimExists()
    {
        // Arrange
        var claims = new List<Claim> { new(GlobalConstant.UserTypeClaimName, "Manager") };
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = user };
        var serviceProviderMock = new Mock<IServiceProvider>();
        var tokenManagerMock = new Mock<IMilvaTokenManager>();
        httpContext.RequestServices = serviceProviderMock.Object;

        tokenManagerMock.Setup(t => t.GetClaimsPrincipalIfValid(It.IsAny<string>())).Returns(new ClaimsPrincipal(new ClaimsIdentity(claims)));
        serviceProviderMock.Setup(sp => sp.GetService(typeof(IMilvaTokenManager))).Returns(tokenManagerMock.Object);

        // Act
        var result = httpContext.GetCurrentUserType();

        // Assert
        result.Should().Be(UserType.Manager);
    }

    [Fact]
    public void GetCurrentUserPermissions_ShouldReturnPermissions_ClaimsExist()
    {
        // Arrange
        var claims = new List<Claim> { new(ClaimTypes.Role, "Admin"), new(ClaimTypes.Role, "User") };
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);
        var httpContext = new DefaultHttpContext { User = user };
        var serviceProviderMock = new Mock<IServiceProvider>();
        var tokenManagerMock = new Mock<IMilvaTokenManager>();
        httpContext.RequestServices = serviceProviderMock.Object;

        tokenManagerMock.Setup(t => t.GetClaimsPrincipalIfValid(It.IsAny<string>())).Returns(new ClaimsPrincipal(new ClaimsIdentity(claims)));
        serviceProviderMock.Setup(sp => sp.GetService(typeof(IMilvaTokenManager))).Returns(tokenManagerMock.Object);

        // Act
        var result = httpContext.GetCurrentUserPermissions();

        // Assert
        result.Should().BeEquivalentTo("Admin", "User");
    }

    [Fact]
    public void IsBase64StringValidLength_ShouldReturnFalse_StringIsTooLong()
    {
        // Arrange
        var base64String = Convert.ToBase64String(new byte[1024 * 1024 + 1]);

        // Act
        var result = StoreasyExtensions.IsBase64StringValidLength(base64String);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void DataUriToPlainText_ShouldConvertDataUriToPlainTextCorrectly()
    {
        // Arrange
        var dataUriBase64 = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAUA";

        // Act
        var result = StoreasyExtensions.DataUriToPlainText(dataUriBase64);

        // Assert
        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public void DataUriToPlainText_ShouldReturnEmptyArray_InputIsNullOrEmpty()
    {
        // Arrange
        string dataUriBase64 = null;

        // Act
        var result = StoreasyExtensions.DataUriToPlainText(dataUriBase64);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void DataUriToPlainText_ShouldReturnEmptyArray_InputIsInvalid()
    {
        // Arrange
        var dataUriBase64 = "invalid_uri_data";

        // Act
        var result = StoreasyExtensions.DataUriToPlainText(dataUriBase64);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ToLowerAndNonSpacingUnicode_ShouldConvertStringCorrectly()
    {
        // Arrange
        var input = "Äpfel Über Öl";
        var expected = "apfeluberol";

        // Act
        var result = StoreasyExtensions.ToLowerAndNonSpacingUnicode(input);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ToLowerAndNonSpacingUnicode_ShouldReturnEmptyString_InputIsEmpty()
    {
        // Arrange
        var input = "";
        var expected = "";

        // Act
        var result = StoreasyExtensions.ToLowerAndNonSpacingUnicode(input);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsBase64StringValidLength_ForValidLength_ShouldReturnTrue()
    {
        // Arrange
        var base64String = Convert.ToBase64String(new byte[1024 * 1024]); // 1 MB

        // Act
        var result = StoreasyExtensions.IsBase64StringValidLength(base64String);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBase64StringValidLength_ForInvalidLength_ShouldReturnFalse()
    {
        // Arrange
        var invalid = new byte[1024 * 1024 + 1];
        var base64String = Convert.ToBase64String(invalid); // > 1 MB

        // Act
        var result = StoreasyExtensions.IsBase64StringValidLength(base64String);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsBase64StringValidLength_ForEmptyString_ShouldReturnTrue()
    {
        // Arrange
        var base64String = string.Empty;

        // Act
        var result = StoreasyExtensions.IsBase64StringValidLength(base64String);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBase64StringValidLength_ForNullString_ShouldReturnTrue()
    {
        // Arrange
        string base64String = null;

        // Act
        var result = StoreasyExtensions.IsBase64StringValidLength(base64String);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBase64StringHasValidFileExtension_ForValidJpegBase64String_ShouldReturnTrue()
    {
        // Arrange
        var base64String = "data:image/jpeg;base64,R0lGODlhAQABAAAAACH5BAEKAAEALAAAAAABAAEAAAICTAEAOw==";

        // Act
        var result = StoreasyExtensions.IsBase64StringHasValidFileExtension(base64String);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBase64StringHasValidFileExtension_ForValidPngBase64String_ShouldReturnTrue()
    {
        // Arrange
        var base64String = "data:image/png;base64,R0lGODlhAQABAAAAACH5BAEKAAEALAAAAAABAAEAAAICTAEAOw==";

        // Act
        var result = StoreasyExtensions.IsBase64StringHasValidFileExtension(base64String);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsBase64StringHasValidFileExtension_ForInvalidBase64String_ShouldReturnFalse()
    {
        // Arrange
        var base64String = "R0lGODlhAQABAAAAACH5BAEKAAEALAAAAAABAAEAAAICTAEAOw==";

        // Act
        var result = StoreasyExtensions.IsBase64StringHasValidFileExtension(base64String);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsBase64StringHasValidFileExtension_ForEmptyBase64String_ShouldReturnTrue()
    {
        // Arrange
        var base64String = "";

        // Act
        var result = StoreasyExtensions.IsBase64StringHasValidFileExtension(base64String);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValidDataUri_ForValidDataUri_ShouldReturnTrue()
    {
        // Arrange
        var dataUri = "data:image/png;base64,R0lGODlhAQABAAAAACH5BAEKAAEALAAAAAABAAEAAAICTAEAOw==";

        // Act
        var result = StoreasyExtensions.IsValidDataUri(dataUri);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsValidDataUri_ForInvalidDataUri_ShouldReturnFalse()
    {
        // Arrange
        var dataUri = "R0lGODlhAQABAAAAACH5BAEKAAEALAAAAAABAAEAAAICTAEAOw==";

        // Act
        var result = StoreasyExtensions.IsValidDataUri(dataUri);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsValidDataUri_ForEmptyDataUri_ShouldReturnFalse()
    {
        // Arrange
        var dataUri = "";

        // Act
        var result = StoreasyExtensions.IsValidDataUri(dataUri);

        // Assert
        result.Should().BeFalse();
    }
}