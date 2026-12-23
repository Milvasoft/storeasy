using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;

namespace Storeasy.Application.Features.MsStore.GetMsSavedDraftList;

/// <summary>
/// Validations of <see cref="GetMsSavedDraftListQuery"/>.
/// </summary>
public sealed class GetMsSavedDraftListQueryValidator : AbstractValidator<GetMsSavedDraftListQuery>
{
    ///<inheritdoc cref="GetMsSavedDraftListQueryValidator"/>
    public GetMsSavedDraftListQueryValidator(IMilvaLocalizer localizer)
    {
        RuleFor(query => query.StoreAppId)
            .GreaterThan(0)
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalStoreApp]]);
    }
}
