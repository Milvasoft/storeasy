using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Features.Eas.SaveEasSettings;

/// <summary>
/// Handles <see cref="SaveEasSettingsCommand"/>.
/// </summary>
/// <param name="EasUsageService"></param>
public record SaveEasSettingsCommandHandler(IEasUsageService EasUsageService) : IInterceptable, ICommandHandler<SaveEasSettingsCommand, EasSettingsDto>
{
    private readonly IEasUsageService _easUsageService = EasUsageService;

    /// <inheritdoc/>
    public Task<Response<EasSettingsDto>> Handle(SaveEasSettingsCommand request, CancellationToken cancellationToken) => _easUsageService.SaveSettingsAsync(request.OrganizationId, request.BlockPaidBuilds, cancellationToken);
}
