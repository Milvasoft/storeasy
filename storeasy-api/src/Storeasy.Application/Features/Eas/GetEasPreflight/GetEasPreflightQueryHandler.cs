using Milvasoft.Components.CQRS.Query;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.GetEasPreflight;

/// <summary>
/// Handles <see cref="GetEasPreflightQuery"/>.
/// </summary>
/// <param name="EasPreflightService"></param>
public record GetEasPreflightQueryHandler(IEasPreflightService EasPreflightService) : IInterceptable, IQueryHandler<GetEasPreflightQuery, EasPreflightDto>
{
    private readonly IEasPreflightService _easPreflightService = EasPreflightService;

    /// <inheritdoc/>
    public Task<Response<EasPreflightDto>> Handle(GetEasPreflightQuery request, CancellationToken cancellationToken) => _easPreflightService.CheckAsync(request.OrganizationId, request.AppId, request.Profile, request.GitRef, cancellationToken);
}
