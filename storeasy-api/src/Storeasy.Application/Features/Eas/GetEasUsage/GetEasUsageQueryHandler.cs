using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.GetEasUsage;

/// <summary>
/// Handles <see cref="GetEasUsageQuery"/>.
/// </summary>
/// <param name="EasUsageService"></param>
public record GetEasUsageQueryHandler(IEasUsageService EasUsageService) : IInterceptable, IQueryHandler<GetEasUsageQuery, EasUsageDto>
{
    private readonly IEasUsageService _easUsageService = EasUsageService;

    /// <inheritdoc/>
    public Task<Response<EasUsageDto>> Handle(GetEasUsageQuery request, CancellationToken cancellationToken) => _easUsageService.GetAsync(request.OrganizationId, request.AppId, request.Refresh, cancellationToken);
}
