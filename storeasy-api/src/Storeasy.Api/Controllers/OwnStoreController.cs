using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Api.Utils;
using Storeasy.Application.Dtos.StorefrontDtos;
using Storeasy.Application.Features.OwnStore.GetStorefront;
using Storeasy.Application.Features.OwnStore.GetStorefrontApp;
using Storeasy.Application.Features.OwnStore.PublishStorefrontRelease;
using Storeasy.Application.Features.OwnStore.RemoveStorefrontApp;
using Storeasy.Application.Features.OwnStore.RemoveStorefrontRelease;
using Storeasy.Application.Features.OwnStore.RenewStorefrontLink;
using Storeasy.Application.Features.OwnStore.SaveStorefront;
using Storeasy.Application.Features.OwnStore.SaveStorefrontApp;
using Storeasy.Application.Features.OwnStore.UpdateStorefrontRelease;
using Storeasy.Application.Utils.Constants;
using Storeasy.Domain;

namespace Storeasy.Api.Controllers;

/// <summary>
/// The organization's own store (docs/own-store.md): a page where people download its Android packages without Google Play.
/// Answers 503 while the <c>OwnStore</c> feature flag is off.
/// </summary>
/// <param name="mediator"></param>
[ApiController]
[Route(GlobalConstant.FullRoute)]
[ApiVersion(GlobalConstant.CurrentApiVersion)]
[ApiExplorerSettings(GroupName = "v1.0")]
[FeatureFlag(FeatureFlagKeys.OwnStore)]
public class OwnStoreController(IMediator mediator) : ControllerBase
{
    private readonly IMediator _mediator = mediator;

    /// <summary>
    /// The own store and its apps.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet]
    public Task<Response<StorefrontOverviewDto>> GetAsync([FromQuery] GetStorefrontQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Creates the store or changes it.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut]
    [RateLimit(30, 3600, "own-store-save")]
    public Task<Response<StorefrontDto>> SaveAsync(SaveStorefrontCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// An app of the store with its releases and the packages that can be published.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpGet("app")]
    public Task<Response<StorefrontAppDetailDto>> GetAppAsync([FromQuery] GetStorefrontAppQuery request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Adds an app to the store or changes its page.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("app")]
    [RateLimit(120, 3600, "own-store-app")]
    public Task<Response<StorefrontAppDto>> SaveAppAsync(SaveStorefrontAppCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Removes an app and its releases from the store.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpDelete("app")]
    public Task<Response<int>> RemoveAppAsync(RemoveStorefrontAppCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Replaces the link of an app only people with the link open.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPost("app/link")]
    public Task<Response<StorefrontAppDto>> RenewLinkAsync(RenewStorefrontLinkCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Publishes an uploaded APK.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPost("release")]
    [RateLimit(60, 3600, "own-store-publish")]
    public Task<Response<StorefrontReleaseDto>> PublishAsync(PublishStorefrontReleaseCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Changes the notes of a release, or offers it for download again.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpPut("release")]
    public Task<Response<StorefrontReleaseDto>> UpdateReleaseAsync(UpdateStorefrontReleaseCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);

    /// <summary>
    /// Removes a release from the store.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellation"></param>
    /// <returns></returns>
    [HttpDelete("release")]
    public Task<Response<int>> RemoveReleaseAsync(RemoveStorefrontReleaseCommand request, CancellationToken cancellation) => _mediator.Send(request, cancellation);
}
