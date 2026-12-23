using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The included EAS builds of the Expo account behind an app (docs/eas-builds.md) and the organization's rule about builds
/// that would be charged.
/// </summary>
public interface IEasUsageService
{
    /// <summary>
    /// The build usage of the account owning the app's EAS project. Kept for a short time; <paramref name="refresh"/> asks
    /// Expo again. A usage that cannot be read is answered with the unknown state and the reason, not as an error.
    /// </summary>
    Task<Response<EasUsageDto>> GetAsync(int organizationId, int appId, bool refresh, CancellationToken cancellationToken);

    /// <summary>The settings, or the defaults (paid builds are blocked).</summary>
    Task<EasSettingsDto> GetSettingsAsync(int organizationId, CancellationToken cancellationToken);

    /// <summary>Saves the settings.</summary>
    Task<Response<EasSettingsDto>> SaveSettingsAsync(int organizationId, bool blockPaidBuilds, CancellationToken cancellationToken);
}
