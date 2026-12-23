using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Features.Dashboard.SaveRevenueCatConnection;

/// <summary>
/// Validations of <see cref="SaveRevenueCatConnectionCommand"/>.
/// </summary>
public sealed class SaveRevenueCatConnectionCommandValidator : AbstractValidator<SaveRevenueCatConnectionCommand>
{
    /// <summary>
    /// Longest key accepted.
    /// </summary>
    public const int KeyMaxLength = 500;

    ///<inheritdoc cref="SaveRevenueCatConnectionCommandValidator"/>
    public SaveRevenueCatConnectionCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Key)
            .Must(key => !string.IsNullOrWhiteSpace(key) && key.Trim().Length is >= 8 and <= KeyMaxLength && !key.Trim().Any(char.IsWhiteSpace))
            .When(command => command.ConnectionId == null || !string.IsNullOrWhiteSpace(command.Key))
            .WithMessage(localizer[MessageKey.RevenueCatKeyInvalid]);

        RuleFor(command => command.Name)
            .Must(name => name == null || name.Trim().Length <= RevenueCatConnection.NameMaxLength)
            .WithMessage(localizer[MessageKey.RevenueCatNameInvalid]);
    }
}
