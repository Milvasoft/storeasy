using Milvasoft.Components.CQRS.Query;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.GetStorePage;

/// <summary>
/// Reads the page of an own store as a visitor sees it. Anonymous; members see more.
/// </summary>
public record GetStorePageQuery : IQuery<StorefrontPageDto>
{
    /// <summary>
    /// Address of the store.
    /// </summary>
    public string Store { get; set; }
}
