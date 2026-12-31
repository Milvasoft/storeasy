namespace Storeasy.Application.Dtos.StoreMetricDtos;

/// <summary>
/// First time downloads over all time, with how far back the count goes.
/// </summary>
public class DownloadTotalDto
{
    /// <summary>
    /// Downloads; null when there is no data yet.
    /// </summary>
    public long? Downloads { get; set; }

    /// <summary>
    /// Whether the store's whole history is in the count. False counts from <see cref="Since"/> only.
    /// </summary>
    public bool Complete { get; set; }

    /// <summary>
    /// First day the count covers; null when there is no data.
    /// </summary>
    public DateOnly? Since { get; set; }
}

/// <summary>
/// Downloads of one store over all time.
/// </summary>
public class StoreDownloadTotalDto : DownloadTotalDto
{
    /// <summary>
    /// Store; null for the organization's own store.
    /// </summary>
    public StoreKind? Store { get; set; }
}

/// <summary>
/// Downloads of one app over all time.
/// </summary>
public class AppDownloadTotalDto : DownloadTotalDto
{
    /// <summary>
    /// App.
    /// </summary>
    public int AppId { get; set; }

    /// <summary>
    /// App name.
    /// </summary>
    public string AppName { get; set; }

    /// <summary>
    /// Downloads per store.
    /// </summary>
    public List<StoreDownloadTotalDto> Stores { get; set; } = [];
}

/// <summary>
/// Downloads of the organization over all time.
/// </summary>
public class DownloadTotalsDto : DownloadTotalDto
{
    /// <summary>
    /// Downloads per store.
    /// </summary>
    public List<StoreDownloadTotalDto> Stores { get; set; } = [];

    /// <summary>
    /// Apps, most downloads first; the ones without data last.
    /// </summary>
    public List<AppDownloadTotalDto> Apps { get; set; } = [];
}
