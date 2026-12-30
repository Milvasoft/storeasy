using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;

namespace Storeasy.Application.Features.Marketing.GetMarketingProject;

/// <summary>
/// Validations of <see cref="GetMarketingProjectQuery"/>.
/// </summary>
public sealed class GetMarketingProjectQueryValidator : AbstractValidator<GetMarketingProjectQuery>
{
    ///<inheritdoc cref="GetMarketingProjectQueryValidator"/>
    public GetMarketingProjectQueryValidator(IMilvaLocalizer localizer)
    {
        RuleFor(query => query)
            .Must(query => query.AppId.HasValue != query.SiteId.HasValue)
            .WithMessage(localizer[MessageKey.MarketingProjectRequired]);
    }
}
