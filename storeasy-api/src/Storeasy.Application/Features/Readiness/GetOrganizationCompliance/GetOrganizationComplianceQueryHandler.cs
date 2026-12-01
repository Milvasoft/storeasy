using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.ReadinessDtos;
using Storeasy.Application.Utils.Content;

namespace Storeasy.Application.Features.Readiness.GetOrganizationCompliance;

/// <summary>
/// Handles <see cref="GetOrganizationComplianceQuery"/>.
/// </summary>
/// <param name="contentService"></param>
/// <param name="readinessService"></param>
/// <param name="rulesCatalog"></param>
/// <param name="timeProvider"></param>
public class GetOrganizationComplianceQueryHandler(IStoreContentService contentService,
                                                   IReadinessService readinessService,
                                                   IRulesCatalog rulesCatalog,
                                                   TimeProvider timeProvider) : IInterceptable, IQueryHandler<GetOrganizationComplianceQuery, List<ComplianceItemDto>>
{
    private readonly IStoreContentService _contentService = contentService;
    private readonly IReadinessService _readinessService = readinessService;
    private readonly IRulesCatalog _rulesCatalog = rulesCatalog;
    private readonly TimeProvider _timeProvider = timeProvider;

    /// <inheritdoc/>
    public async Task<Response<List<ComplianceItemDto>>> Handle(GetOrganizationComplianceQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

        return Response<List<ComplianceItemDto>>.Success(await OrganizationCompliance.ListAsync(_contentService, _readinessService, _rulesCatalog, request.OrganizationId, today, request.From, request.To, request.OpenOnly, cancellationToken));
    }
}
