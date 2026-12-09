using FluentValidation;
using Milvasoft.Core.Abstractions.Localization;
using Storeasy.Application.Dtos.ContentDtos;
using Storeasy.Application.Utils.Content;

namespace Storeasy.Application.Features.Releases.PlanVersionCreate;

/// <summary>
/// Validates <see cref="PlanVersionCreateCommand"/>.
/// </summary>
public sealed class PlanVersionCreateCommandValidator : AbstractValidator<PlanVersionCreateCommand>
{
    /// <summary>
    /// Builds the rules.
    /// </summary>
    /// <param name="localizer"></param>
    public PlanVersionCreateCommandValidator(IMilvaLocalizer localizer)
    {
        RuleFor(x => x.StoreAppId)
            .GreaterThan(0)
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalStoreApp]]);

        RuleFor(x => x.VersionString)
            .Must(VersionCreatePlanner.IsValidVersionString)
            .WithMessage(x => localizer[MessageKey.VersionStringInvalid, x.VersionString ?? string.Empty]);

        RuleFor(x => x.Platform)
            .Must(p => VersionCreatePlanner.Platforms.Contains(p))
            .When(x => !string.IsNullOrWhiteSpace(x.Platform))
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalPlatform]]);

        RuleFor(x => x.Copyright)
            .MaximumLength(200)
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalCopyright]]);

        RuleFor(x => x.ReleaseType)
            .IsInEnum()
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalReleaseType]]);

        RuleFor(x => x.EarliestReleaseDate)
            .NotNull()
            .When(x => x.ReleaseType == ReleaseType.Scheduled)
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalReleaseType]]);

        RuleFor(x => x.BuildId)
            .GreaterThan(0)
            .When(x => x.BuildId != null)
            .WithMessage(localizer[MessageKey.PleaseSendCorrect, localizer[MessageKey.GlobalBuild]]);
    }
}
