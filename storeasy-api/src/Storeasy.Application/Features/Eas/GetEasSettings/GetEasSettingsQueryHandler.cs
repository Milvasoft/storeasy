using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.GetEasSettings;

/// <summary>
/// Handles <see cref="GetEasSettingsQuery"/>.
/// </summary>
/// <param name="EasUsageService"></param>
public record GetEasSettingsQueryHandler(IEasUsageService EasUsageService) : IInterceptable, IQueryHandler<GetEasSettingsQuery, EasSettingsDto>
{
    private readonly IEasUsageService _easUsageService = EasUsageService;

    /// <inheritdoc/>
    public async Task<Response<EasSettingsDto>> Handle(GetEasSettingsQuery request, CancellationToken cancellationToken) => Response<EasSettingsDto>.Success(await _easUsageService.GetSettingsAsync(request.OrganizationId, cancellationToken));
}
