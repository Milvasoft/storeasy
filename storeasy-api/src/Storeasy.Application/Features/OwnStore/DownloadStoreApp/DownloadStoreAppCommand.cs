using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.StorefrontDtos;

namespace Storeasy.Application.Features.OwnStore.DownloadStoreApp;

/// <summary>
/// Hands out a download address of an app's current release and counts the download. Anonymous.
/// </summary>
public record DownloadStoreAppCommand : ICommand<StorefrontDownloadDto>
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
