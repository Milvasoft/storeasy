using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Milvasoft.Core.Abstractions.Localization;
using Milvasoft.Interception.Interceptors.Logging;
using Storeasy.Application.Dtos.ContentDtos;
using Storeasy.Application.Utils.Content;
using Storeasy.Domain.Apps;
using Storeasy.Domain.Content;

namespace Storeasy.Application.Features.Releases.PlanVersionCreate;

/// <summary>
/// Handles <see cref="PlanVersionCreateCommand"/>.
/// </summary>
/// <param name="ContentService"></param>
/// <param name="ChangePlanService"></param>
/// <param name="BuildRepository"></param>
/// <param name="Localizer"></param>
[Log]
public record PlanVersionCreateCommandHandler(IStoreContentService ContentService,
                                              IChangePlanService ChangePlanService,
                                              IStoreasyRepositoryBase<Build> BuildRepository,
                                              IMilvaLocalizer Localizer) : IInterceptable, ICommandHandler<PlanVersionCreateCommand, ChangePlanDto>
{
    private readonly IStoreContentService _contentService = ContentService;
    private readonly IChangePlanService _changePlanService = ChangePlanService;
    private readonly IStoreasyRepositoryBase<Build> _buildRepository = BuildRepository;
    private readonly IMilvaLocalizer _localizer = Localizer;

    /// <inheritdoc/>
    public async Task<Response<ChangePlanDto>> Handle(PlanVersionCreateCommand request, CancellationToken cancellationToken)
    {
        Build build = null;

        if (request.BuildId != null)
        {
            build = await _buildRepository.GetFirstOrDefaultAsync(b => b.Id == request.BuildId && b.StoreAppId == request.StoreAppId && b.OrganizationId == request.OrganizationId,
                                                                  projection: b => new Build { ExternalId = b.ExternalId, ProcessingState = b.ProcessingState, BuildNumber = b.BuildNumber },
                                                                  cancellationToken: cancellationToken);

            if (build == null)
                return Response<ChangePlanDto>.Error(null, MessageKey.BuildNotFound);

            if (build.ProcessingState != BuildProcessingState.Valid)
                return Response<ChangePlanDto>.Error(null, MessageKey.BuildNotValid);
        }

        var read = await _contentService.ReadStoreAppAsync(request.OrganizationId, request.StoreAppId, ContentParts.Release, cancellationToken, null, StoreKind.Apple);

        if (!read.IsSuccess)
            return read.Error<ChangePlanDto>();

        var versionString = request.VersionString.Trim();
        var platform = string.IsNullOrWhiteSpace(request.Platform) ? read.Snapshot.Platform ?? VersionCreatePlanner.Platforms[0] : request.Platform;

        if (VersionCreatePlanner.Check(read.Snapshot, platform, versionString) is { } problem)
            return Response<ChangePlanDto>.Error(null, new ResponseMessage(problem.ErrorKey, _localizer[problem.ErrorKey, problem.Detail]));

        var change = new VersionCreateChange
        {
            Platform = platform,
            VersionString = versionString,
            Copyright = string.IsNullOrWhiteSpace(request.Copyright) ? null : request.Copyright.Trim(),
            ReleaseType = request.ReleaseType switch
            {
                null => null,
                ReleaseType.Manual => "MANUAL",
                ReleaseType.Scheduled => "SCHEDULED",
                _ => "AFTER_APPROVAL",
            },
            EarliestReleaseDate = request.ReleaseType == ReleaseType.Scheduled ? request.EarliestReleaseDate?.ToUniversalTime() : null,
            BuildId = build?.ExternalId,
        };

        var draft = VersionCreatePlanner.Plan(read.Snapshot, change, build?.BuildNumber);

        draft.ConfirmText = ChangePlanRules.ConfirmationText(read.App.AppName, versionString);

        return await _changePlanService.SaveAsync(read.App, read.Snapshot, draft, request.DryRun, request.Confirm, cancellationToken);
    }
}
