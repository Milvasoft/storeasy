using Milvasoft.Components.CQRS.Command;
using Milvasoft.Components.Rest.MilvaResponse;
using Milvasoft.Core.Abstractions;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SetReportingCurrency;

/// <summary>
/// Handles <see cref="SetReportingCurrencyCommand"/>.
/// </summary>
/// <param name="RevenueService"></param>
public record SetReportingCurrencyCommandHandler(IRevenueService RevenueService) : IInterceptable, ICommandHandler<SetReportingCurrencyCommand, string>
{
    private readonly IRevenueService _revenueService = RevenueService;

    /// <inheritdoc/>
    public Task<Response<string>> Handle(SetReportingCurrencyCommand request, CancellationToken cancellationToken)
        => _revenueService.SetReportingCurrencyAsync(request.OrganizationId, request.Currency, cancellationToken);
}
