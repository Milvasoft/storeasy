using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SetVendorNumber;

/// <summary>
/// Handles <see cref="SetVendorNumberCommand"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record SetVendorNumberCommandHandler(IRevenueService RevenueService) : IInterceptable, ICommandHandler<SetVendorNumberCommand, string>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<string>> Handle(SetVendorNumberCommand request, CancellationToken cancellationToken)
        => _revenueService.SetVendorNumberAsync(request.OrganizationId, request.ConnectionId, request.VendorNumber, cancellationToken);
}
