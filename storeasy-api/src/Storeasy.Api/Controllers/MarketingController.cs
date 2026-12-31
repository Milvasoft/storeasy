using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Api.Utils;
using Storeasy.Application.Dtos.MarketingDtos;
using Storeasy.Application.Features.Marketing.GetMarketingOverview;
using Storeasy.Application.Features.Marketing.GetMarketingProject;
using Storeasy.Application.Features.Marketing.GetMarketingProjects;
using Storeasy.Application.Features.Marketing.GetMarketingSources;
using Storeasy.Application.Features.Marketing.GetOpenPanelProjects;
using Storeasy.Application.Features.Marketing.RemoveMarketingProject;
using Storeasy.Application.Features.Marketing.RemoveMarketingSite;
using Storeasy.Application.Features.Marketing.RemoveOpenPanelConnection;
using Storeasy.Application.Features.Marketing.SaveMarketingProject;
using Storeasy.Application.Features.Marketing.SaveMarketingSite;
using Storeasy.Application.Features.Marketing.SaveOpenPanelConnection;
using Storeasy.Application.Features.Marketing.SyncMarketing;
using Storeasy.Application.Utils.Constants;

namespace Storeasy.Api.Controllers;

/// <summary>
/// The marketing screen (docs/marketing.md): site visits and Google Search results from OpenPanel next to store page views,
/// downloads and revenue, per project. Read only towards OpenPanel; the writes are storeasy's own settings.
/// </summary>
/// <param name="mediator"></param>
[ApiController]
[Route(GlobalConstant.FullRoute)]
[ApiVersion(GlobalConstant.CurrentApiVersion)]
[ApiExplorerSettings(GroupName = "v1.0")]
public class MarketingController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// The marketing figures of a period, every project side by side.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("overview")]
    public Task<Response<MarketingOverviewDto>> GetOverviewAsync([FromQuery] GetMarketingOverviewQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// One project of the marketing screen in detail.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("project")]
    public Task<Response<MarketingProjectDetailDto>> GetProjectAsync([FromQuery] GetMarketingProjectQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The projects put together, and the apps, sites and packages a project can be made of.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("projects")]
    public Task<Response<MarketingProjectsDto>> GetMarketingProjectsAsync([FromQuery] GetMarketingProjectsQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Puts apps, sites and packages together as one project, or changes one.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("project")]
    public Task<Response<MarketingProjectNameDto>> SaveProjectAsync(SaveMarketingProjectCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Takes a project apart; its apps, sites and packages stay.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpDelete("project")]
    public Task<Response<int>> RemoveProjectAsync(RemoveMarketingProjectCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The OpenPanel connection and the marketing sites with their state.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("sources")]
    public Task<Response<MarketingSourcesDto>> GetSourcesAsync([FromQuery] GetMarketingSourcesQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Queues a read of the sites from OpenPanel now.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPost("sync")]
    [RateLimit(30, 3600, "marketing-sync")]
    public Task<Response<List<long>>> SyncAsync(SyncMarketingCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Saves the OpenPanel connection after OpenPanel listed its projects.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("openpanel/connection")]
    [RateLimit(30, 3600, "openpanel-connection")]
    public Task<Response<OpenPanelConnectionDto>> SaveConnectionAsync(SaveOpenPanelConnectionCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Removes the OpenPanel connection.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpDelete("openpanel/connection")]
    public Task<Response<int>> RemoveConnectionAsync(RemoveOpenPanelConnectionCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The projects the OpenPanel client reaches.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("openpanel/projects")]
    [RateLimit(120, 3600, "openpanel-projects")]
    public Task<Response<List<OpenPanelProjectDto>>> GetProjectsAsync([FromQuery] GetOpenPanelProjectsQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Adds or changes a marketing site.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("site")]
    public Task<Response<MarketingSiteDto>> SaveSiteAsync(SaveMarketingSiteCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Removes a marketing site and its daily figures.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpDelete("site")]
    public Task<Response<int>> RemoveSiteAsync(RemoveMarketingSiteCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);
}
