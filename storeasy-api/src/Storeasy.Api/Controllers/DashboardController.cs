using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Api.Utils;
using Storeasy.Application.Dtos.RevenueDtos;
using Storeasy.Application.Features.Dashboard.GetDashboard;
using Storeasy.Application.Features.Dashboard.GetRevenue;
using Storeasy.Application.Features.Dashboard.GetRevenueCatProjects;
using Storeasy.Application.Features.Dashboard.GetRevenueSources;
using Storeasy.Application.Features.Dashboard.LinkRevenueCatProject;
using Storeasy.Application.Features.Dashboard.RemoveRevenueCatConnection;
using Storeasy.Application.Features.Dashboard.SaveRevenueCatConnection;
using Storeasy.Application.Features.Dashboard.SetReportingCurrency;
using Storeasy.Application.Features.Dashboard.SetVendorNumber;
using Storeasy.Application.Features.Dashboard.SyncRevenue;
using Storeasy.Application.Utils.Constants;

namespace Storeasy.Api.Controllers;

/// <summary>
/// The organization dashboard (docs/dashboard.md) and revenue: the stores' sales reports read with the existing
/// connections, RevenueCat metrics, the reporting currency and the vendor numbers. Read only towards the stores and
/// RevenueCat.
/// </summary>
/// <param name="mediator"></param>
[ApiController]
[Route(GlobalConstant.FullRoute)]
[ApiVersion(GlobalConstant.CurrentApiVersion)]
[ApiExplorerSettings(GroupName = "v1.0")]
public class DashboardController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// The organization dashboard of a period.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("summary")]
    public Task<Response<DashboardDto>> GetDashboardAsync([FromQuery] GetDashboardQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The revenue report of a period, filtered by app, store, country and product type.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("revenue")]
    public Task<Response<RevenueReportDto>> GetRevenueAsync([FromQuery] GetRevenueQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The organization's revenue sources and their state.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("revenue/sources")]
    public Task<Response<RevenueSourcesDto>> GetSourcesAsync([FromQuery] GetRevenueSourcesQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Queues a read of the sales reports and RevenueCat now.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPost("revenue/sync")]
    [RateLimit(30, 3600, "revenue-sync")]
    public Task<Response<List<long>>> SyncAsync(SyncRevenueCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Sets or clears an App Store Connect connection's vendor number.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("revenue/vendor-number")]
    public Task<Response<string>> SetVendorNumberAsync(SetVendorNumberCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Sets the organization's reporting currency.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("revenue/currency")]
    public Task<Response<string>> SetCurrencyAsync(SetReportingCurrencyCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Adds a RevenueCat key after RevenueCat listed its projects, or changes the key or name of an existing connection.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPost("revenuecat/connection")]
    [RateLimit(30, 3600, "revenuecat-connection")]
    public Task<Response<RevenueCatConnectionDto>> SaveRevenueCatAsync(SaveRevenueCatConnectionCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Removes a RevenueCat key and its project links.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpDelete("revenuecat/connection")]
    public Task<Response<int>> RemoveRevenueCatAsync(RemoveRevenueCatConnectionCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The RevenueCat projects the keys reach.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("revenuecat/projects")]
    [RateLimit(120, 3600, "revenuecat-projects")]
    public Task<Response<List<RevenueCatProjectDto>>> GetRevenueCatProjectsAsync([FromQuery] GetRevenueCatProjectsQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Links an app to a RevenueCat project, or unlinks it.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("revenuecat/project")]
    public Task<Response<RevenueCatProjectDto>> LinkRevenueCatProjectAsync(LinkRevenueCatProjectCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);
}
