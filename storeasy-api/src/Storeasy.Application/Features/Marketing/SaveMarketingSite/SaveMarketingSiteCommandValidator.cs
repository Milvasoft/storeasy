using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Domain.Analytics;

namespace Storeasy.Application.Features.Marketing.SaveMarketingSite;

/// <summary>
/// Validations of <see cref="SaveMarketingSiteCommand"/>.
/// </summary>
public sealed class SaveMarketingSiteCommandValidator : AbstractValidator<SaveMarketingSiteCommand>
{
    ///<inheritdoc cref="SaveMarketingSiteCommandValidator"/>
    public SaveMarketingSiteCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(command => command.Name)
            .Must(name => name?.Trim() is { Length: > 0 and <= MarketingSite.ShortMaxLength })
            .WithMessage(localizer[MessageKey.MarketingSiteNameInvalid]);

        RuleFor(command => command.Url)
            .Must(url => OpenPanelRules.NormalizeSiteUrl(url) is { Length: <= MarketingSite.LongMaxLength })
            .WithMessage(localizer[MessageKey.MarketingSiteUrlInvalid]);

        RuleFor(command => command.ProjectId)
            .Must(id => id?.Trim() is { Length: > 0 and <= MarketingSite.ShortMaxLength })
            .WithMessage(localizer[MessageKey.MarketingSiteProjectRequired]);
    }
}
