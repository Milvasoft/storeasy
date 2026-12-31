using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Api.Utils;
using Storeasy.Application.Dtos.StorefrontDtos;
using Storeasy.Application.Features.OwnStore.DownloadStoreApp;
using Storeasy.Application.Features.OwnStore.GetStorePage;
using Storeasy.Application.Features.OwnStore.GetStorePageApp;
using Storeasy.Application.Utils.Constants;
using Storeasy.Domain;

namespace Storeasy.Api.Controllers;

/// <summary>
/// The pages of the own stores people open (docs/own-store.md). Anonymous; a signed in member of the store's organization
/// also sees what is shown to members only. What a visitor may not see answers 404.
/// </summary>
/// <param name="mediator"></param>
[ApiController]
[Route(GlobalConstant.FullRoute)]
[ApiVersion(GlobalConstant.CurrentApiVersion)]
[ApiExplorerSettings(GroupName = "v1.0")]
[FeatureFlag(FeatureFlagKeys.OwnStore)]
[AllowAnonymous]
public class StorePagesController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// The store page.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet]
    [RateLimit(120, 60, "store-page")]
    public Task<Response<StorefrontPageDto>> GetPageAsync([FromQuery] GetStorePageQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// The page of an app.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("app")]
    [RateLimit(120, 60, "store-page-app")]
    public Task<Response<StorefrontPageAppDetailDto>> GetAppAsync([FromQuery] GetStorePageAppQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// A download address of the app's current release; works for an hour.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPost("download")]
    [RateLimit(30, 60, "store-page-download")]
    public Task<Response<StorefrontDownloadDto>> DownloadAsync(DownloadStoreAppCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);
}
