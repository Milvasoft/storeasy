using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;

namespace Storeasy.Application.Features.MsStore.GetMsSavedDraftDetail;

/// <summary>
/// Validations of <see cref="GetMsSavedDraftDetailQuery"/>.
/// </summary>
public sealed class GetMsSavedDraftDetailQueryValidator : AbstractValidator<GetMsSavedDraftDetailQuery>
{
    ///<inheritdoc cref="GetMsSavedDraftDetailQueryValidator"/>
    public GetMsSavedDraftDetailQueryValidator(IMilvaLocalizer localizer)
    {
        RuleFor(query => query.SavedDraftId)
            .GreaterThan(0)
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalMsSavedDraft]]);
    }
}
