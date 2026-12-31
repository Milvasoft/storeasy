using FluentAssertions;
using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Milvasoft.Core.Utils.Constants;
using Milvasoft.Identity.Abstract;
using Moq;
using Storeasy.Application.Behaviours;
using Storeasy.Application.Features.Users.CreateUser;
using Storeasy.Application.Features.Users.DeleteUser;
using Storeasy.Application.Utils.Constants;
using Storeasy.Domain;
using Storeasy.Domain.Enums;
using Storeasy.UnitTests.TestSupport;

namespace Storeasy.UnitTests.UtilsTests;

/// <summary>
/// The common validation rules accept the same values and answer with the same messages in every validator.
/// </summary>
[Trait("Utils Unit Tests", "Common validation rules.")]
public class ValidationRuleTests
{
    private readonly IMilvaLocalizer _localizer = FakeLocalizer.Create(new() { [LocalizerKeys.IdentityPasswordTooShort] = "The password is too short." }).Object;
    private readonly Mock<IMilvaUserManager<User, int>> _userManager = new();

    [Theory]
    [InlineData(-1, $"{MessageKey.PleaseSendCorrect}|{MessageKey.User}")]
    [InlineData(0, $"{MessageKey.PleaseSendCorrect}|{MessageKey.User}")]
    [InlineData(1, MessageKey.DefaultValueCannotModify)]
    [InlineData(20, MessageKey.DefaultValueCannotModify)]
    [InlineData(21)]
    [InlineData(22)]
    public void NotBeDefaultData_ShouldRejectOnlyTheIdsOfTheSeedRecords(int userId, params string[] expectedMessages)
        => Messages(new DeleteUserCommandValidator(_localizer), new DeleteUserCommand { UserId = userId }).Should().BeEquivalentTo(expectedMessages);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void RequiredFields_ShouldAnswerWithTheMessageOfTheirType(string text)
    {
        // Arrange
        _userManager.Setup(m => m.ValidatePassword(text)).Returns(LocalizerKeys.IdentityPasswordTooShort);

        var command = new CreateUserCommand { UserType = UserType.Manager, UserName = text, Password = text, RoleIdList = [] };

        // Act
        var messages = Messages(new CreateUserCommandValidator(_localizer, _userManager.Object), command);

        // Assert: a text cannot be empty, any other value is asked for again; the password policy answers in its localized text.
        messages.Should().BeEquivalentTo(
            $"{MessageKey.CannotBeEmpty}|{MessageKey.GlobalUsername}",
            $"{MessageKey.CannotBeEmpty}|{MessageKey.GlobalPassword}",
            "The password is too short.",
            $"{MessageKey.PleaseSendCorrect}|{MessageKey.Role}");
    }

    [Fact]
    public void RequiredFields_ShouldAcceptAValidUser()
    {
        // Arrange
        var command = new CreateUserCommand { UserType = UserType.Manager, UserName = "test-user", Password = "a valid password", RoleIdList = [1] };

        // Act & Assert
        Messages(new CreateUserCommandValidator(_localizer, _userManager.Object), command).Should().BeEmpty();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("+9055512", true)]
    [InlineData("+905551234567890", true)]
    [InlineData("+905551", false)]
    [InlineData("+9055512345678901", false)]
    [InlineData("+0555123456", false)]
    [InlineData("905551234567", false)]
    [InlineData("+90 555 123 45 67", false)]
    [InlineData("", false)]
    public void PhoneNumber_ShouldAcceptOnlyTheE164Form(string phoneNumber, bool isValid)
    {
        // Arrange
        var validator = new InlineValidator<User>();

        validator.RuleFor(u => u.PhoneNumber).PhoneNumber(_localizer);

        // Act & Assert
        Messages(validator, new User { PhoneNumber = phoneNumber }).Should().BeEquivalentTo(isValid ? [] : new[] { MessageKey.InvalidPhoneNumber });
    }

    // The validation behavior answers with every message once.
    private static List<string> Messages<T>(IValidator<T> validator, T instance)
        => [.. validator.Validate(instance).Errors.Select(e => e.ErrorMessage).Distinct()];
}
