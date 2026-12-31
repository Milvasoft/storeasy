using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Domain.Storefronts;

namespace Storeasy.Application.Features.OwnStore.UpdateStorefrontRelease;

/// <summary>
/// Validations of <see cref="UpdateStorefrontReleaseCommand"/>.
/// </summary>
public sealed class UpdateStorefrontReleaseCommandValidator : AbstractValidator<UpdateStorefrontReleaseCommand>
{
    ///<inheritdoc cref="UpdateStorefrontReleaseCommandValidator"/>
    public UpdateStorefrontReleaseCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Notes).OptionalText(StorefrontRules.TextMaxLength, localizer);
    }
}
