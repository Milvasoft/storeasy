using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Milvasoft.Interception.Interceptors.Logging;
using Storeasy.Application.Dtos.IntakeDtos;

namespace Storeasy.Application.Features.Artifacts.RedeliverArtifactSession;

/// <summary>
/// Handles <see cref="RedeliverArtifactSessionCommand"/>.
/// </summary>
/// <param name="IntakeService"></param>
[Log]
public record RedeliverArtifactSessionCommandHandler(IArtifactIntakeService IntakeService) : IInterceptable, ICommandHandler<RedeliverArtifactSessionCommand, ArtifactSessionDetailDto>
{
    private readonly IArtifactIntakeService _intakeService = IntakeService;

    /// <inheritdoc/>
    public Task<Response<ArtifactSessionDetailDto>> Handle(RedeliverArtifactSessionCommand request, CancellationToken cancellationToken)
        => _intakeService.RedeliverAsync(request.OrganizationId, request.SessionId, cancellationToken);
}
