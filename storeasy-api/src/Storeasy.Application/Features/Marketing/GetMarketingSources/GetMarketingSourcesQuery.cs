using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.GetMarketingSources;

/// <summary>
/// The organization's OpenPanel connection (never its secret) and the marketing sites with the state of their last read.
/// </summary>
[OrgAuth(OrgPermission.View)]
public record GetMarketingSourcesQuery : IQuery<MarketingSourcesDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }
}
