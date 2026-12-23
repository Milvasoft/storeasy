using Milvasoft.Components.Rest.MilvaResponse;
using Storeasy.Application.Dtos.EasDtos;

namespace Storeasy.Application.Interfaces;

/// <summary>
/// The read-only check of an iOS build before it starts (docs/eas-builds.md). Nothing is written to Apple or Expo.
/// </summary>
public interface IEasPreflightService
{
    /// <summary>
    /// Compares what the app needs with its App ID and the signing files EAS holds. A source that cannot be read becomes a
    /// warning, not an error.
    /// </summary>
    Task<Response<EasPreflightDto>> CheckAsync(int organizationId, int appId, string profile, string gitRef, CancellationToken cancellationToken);
}
