using Milvasoft.Components.CQRS.Command;
using Milvasoft.Interception.Interceptors.Logging;
using Storeasy.Application.Dtos.MarketingDtos;

namespace Storeasy.Application.Features.Marketing.SaveOpenPanelConnection;

/// <summary>
/// Saves the organization's OpenPanel: the address of its API and a root client. OpenPanel lists its projects first; the
/// client secret is sealed and never returned.
/// </summary>
[OrgAuth(OrgPermission.ManageConnections)]
public record SaveOpenPanelConnectionCommand : ICommand<OpenPanelConnectionDto>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// Address of the OpenPanel API: <c>https://api.openpanel.dev</c>, or the address of a self hosted one, usually ending in <c>/api</c>.
    /// </summary>
    public string BaseUrl { get; set; }

    /// <summary>
    /// Client id.
    /// </summary>
    public string ClientId { get; set; }

    /// <summary>
    /// Client secret; may be left out while neither the address nor the client id changes.
    /// </summary>
    [LogMasked]
    public string ClientSecret { get; set; }

    /// <summary>
    /// Whether every OpenPanel project gets a site here by itself, new ones at the next read. Left out, the saved choice stays.
    /// </summary>
    public bool? FollowProjects { get; set; }
}
