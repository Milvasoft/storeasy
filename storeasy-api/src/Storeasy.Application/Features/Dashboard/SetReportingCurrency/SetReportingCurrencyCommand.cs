using Milvasoft.Components.CQRS.Command;
using Storeasy.Application.Dtos.RevenueDtos;

namespace Storeasy.Application.Features.Dashboard.SetReportingCurrency;

/// <summary>
/// Sets the currency the dashboard reports revenue in (USD by default).
/// </summary>
[OrgAuth(OrgPermission.ManageOrganization)]
public record SetReportingCurrencyCommand : ICommand<string>, IOrganizationRequest
{
    /// <inheritdoc/>
    public int OrganizationId { get; set; }

    /// <summary>
    /// ISO 4217 code.
    /// </summary>
    public string Currency { get; set; }
}
