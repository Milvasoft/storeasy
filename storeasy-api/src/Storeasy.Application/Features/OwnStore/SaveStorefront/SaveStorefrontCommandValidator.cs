using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Domain.Storefronts;

namespace Storeasy.Application.Features.OwnStore.SaveStorefront;

/// <summary>
/// Validations of <see cref="SaveStorefrontCommand"/>.
/// </summary>
public sealed class SaveStorefrontCommandValidator : AbstractValidator<SaveStorefrontCommand>
{
    ///<inheritdoc cref="SaveStorefrontCommandValidator"/>
    public SaveStorefrontCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Slug)
            .Must(slug => StorefrontRules.IsSlug(slug?.Trim()))
            .WithMessage(localizer[MessageKey.StorefrontSlugInvalid]);

        RuleFor(command => command.Title)
            .Must(title => title?.Trim() is { Length: > 0 and <= StorefrontRules.TitleMaxLength })
            .WithMessage(localizer[MessageKey.StorefrontTitleInvalid]);

        RuleFor(command => command.Description).OptionalText(StorefrontRules.TextMaxLength, localizer);
    }
}
