using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Features.Marketing.SaveMarketingProject;

/// <summary>
/// Validations of <see cref="SaveMarketingProjectCommand"/>.
/// </summary>
public sealed class SaveMarketingProjectCommandValidator : AbstractValidator<SaveMarketingProjectCommand>
{
    ///<inheritdoc cref="SaveMarketingProjectCommandValidator"/>
    public SaveMarketingProjectCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Name)
            .Must(name => name?.Trim() is { Length: > 0 and <= MarketingProject.NameMaxLength })
            .WithMessage(localizer[MessageKey.MarketingProjectNameInvalid]);

        RuleFor(command => command.Parts)
            .Must(parts => parts is { Count: > 0 and <= MarketingProject.MaxParts } && parts.TrueForAll(p => p != null && Enum.IsDefined(p.Kind)))
            .WithMessage(localizer[MessageKey.MarketingProjectPartsInvalid]);
    }
}
