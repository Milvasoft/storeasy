using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorePageApp;

/// <summary>
/// Reads the page of an app in an own store as a visitor sees it. Anonymous; members see more.
/// </summary>
public record GetStorePageAppQuery : IQuery<StorefrontPageAppDetailDto>
{
    /// <summary>
    /// Address of the store.
    /// </summary>
    public string Store { get; set; }

    /// <summary>
    /// Address of the app.
    /// </summary>
    public string App { get; set; }

    /// <summary>
    /// Key of the link, for an app only people with the link open.
    /// </summary>
    public string Key { get; set; }
}
