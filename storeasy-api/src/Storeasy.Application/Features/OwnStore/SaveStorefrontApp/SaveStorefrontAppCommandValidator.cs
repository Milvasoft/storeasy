using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Domain.Storefronts;

namespace Storeasy.Application.Features.OwnStore.SaveStorefrontApp;

/// <summary>
/// Validations of <see cref="SaveStorefrontAppCommand"/>.
/// </summary>
public sealed class SaveStorefrontAppCommandValidator : AbstractValidator<SaveStorefrontAppCommand>
{
    ///<inheritdoc cref="SaveStorefrontAppCommandValidator"/>
    public SaveStorefrontAppCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Name)
            .Must(name => name?.Trim() is { Length: > 0 and <= StorefrontRules.TitleMaxLength })
            .WithMessage(localizer[MessageKey.StorefrontAppNameInvalid]);

        RuleFor(command => command.Summary).OptionalText(StorefrontRules.SummaryMaxLength, localizer);

        RuleFor(command => command.Description).OptionalText(StorefrontRules.TextMaxLength, localizer);

        RuleFor(command => command.Visibility).IsInEnum();

        RuleFor(command => command.ScreenshotAssetIds)
            .Must(ids => ids == null || ids.Count <= StorefrontRules.MaxScreenshots)
            .WithMessage(localizer[MessageKey.StorefrontTooManyScreenshots]);
    }
}
