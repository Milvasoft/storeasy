using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Domain.Storefronts;

namespace Storeasy.Application.Features.OwnStore.PublishStorefrontRelease;

/// <summary>
/// Validations of <see cref="PublishStorefrontReleaseCommand"/>.
/// </summary>
public sealed class PublishStorefrontReleaseCommandValidator : AbstractValidator<PublishStorefrontReleaseCommand>
{
    ///<inheritdoc cref="PublishStorefrontReleaseCommandValidator"/>
    public PublishStorefrontReleaseCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Notes).OptionalText(StorefrontRules.TextMaxLength, localizer);
    }
}
