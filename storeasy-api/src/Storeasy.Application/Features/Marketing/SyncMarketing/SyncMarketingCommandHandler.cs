using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;

namespace Storeasy.Application.Features.Marketing.SyncMarketing;

/// <summary>
/// Handles <see cref="SyncMarketingCommand"/>.
/// </summary>
/// <param name="MarketingService"></param>
public record SyncMarketingCommandHandler(IMarketingService MarketingService) : IInterceptable, ICommandHandler<SyncMarketingCommand, List<long>>
{
    private readonly IMarketingService _marketingService = MarketingService;

    /// <inheritdoc/>
    public Task<Response<List<long>>> Handle(SyncMarketingCommand request, CancellationToken cancellationToken)
        => _marketingService.QueueAsync(request.OrganizationId, cancellationToken);
}
