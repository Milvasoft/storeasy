using FluentAssertions;
using Milvasoft.Components.Rest.Enums;
using Milvasoft.Components.Rest.Request;
using Storeasy.Domain.Enums;
using Storeasy.IntegrationTests.TestBase;
using System.Net;
using System.Text.Json;

namespace Storeasy.IntegrationTests.ControllersTests;

/// <summary>
/// A list sorts and filters only by the properties its row type opens with <c>[Filterable]</c>, and answers 400 for any
/// other. These are the ones the web app asks for (SortBy and FilterBy under storeasy-app/src), sent as it sends them.
/// </summary>
[Collection(nameof(StoreasyApiCollection))]
[Trait("Controller Integration Tests", "The sort and filter properties the web app uses.")]
public class ListRequestTests(StoreasyApiFactory factory) : IntegrationTestBase(factory)
{
    private static readonly string _day = "2026-12-01T00:00:00Z";

    [Fact]
    public async Task Lists_ShouldSortAndFilter_ByWhatTheWebAppAsksFor()
    {
        // Arrange
        var owner = await _factory.CreateAndLoginUserAsync();
        var root = await _factory.LoginAsRootAsync();
        var (_, organization) = await owner.Client.PostAsync<int>("organizations/organization", new { name = $"Org {TestApi.Unique()}" });
        (HttpClient Client, string Path, string Sort, FilterCriteria[] Filters)[] requests =
        [
            (owner.Client, "apps", "Name", [Has("Name")]),
            (owner.Client, "artifacts/sessions", "StartDate", []),
            (owner.Client, "account/notifications", "CreationDate", [Is("IsSeen", false), Is("Type", 1)]),
            (owner.Client, "rejections", "OpenedDate", []),
            (owner.Client, "reviews", "ReviewDate", []),
            (owner.Client, "mockups/templates", "LastModificationDate", []),
            (owner.Client, "webhooks/events", "ReceivedDate", []),
            (owner.Client, "webhooks/deliveries", "CreationDate", []),
            (owner.Client, "storejobs", "Id", [Is("Kind", (int)StoreJobKind.MockupExport), Is("Status", (int)StoreJobStatus.Succeeded), Is("Store", 1), Is("Channel", 1)]),
            (owner.Client, "organizations/audit-logs", "Date", [Is("Channel", 1), Is("Action", 1), Is("Store", 1), Has("UserName"), Between("Date")]),
            (root.Client, "activityLogs", "ActivityDate", [Between("ActivityDate"), Is("Activity", 1), Has("UserName"), Is("RelatedId", "1")]),
            (root.Client, "roles", "Name", [Has("Name")]),
            (root.Client, "users", "UserName", [Has("UserName"), Has("Name"), Is("UserType", 1), new() { FilterBy = "LockoutEnd", Value = _day, Type = FilterType.GreaterThan }]),
            (root.Client, "languages", null, [Is("Supported", true)]),
            (root.Client, "rules/proposals", "CreationDate", [Is("Status", 1)]),
        ];

        // Act
        var refused = new List<string>();

        foreach (var (client, path, sort, filters) in requests)
        {
            foreach (var filter in filters.Prepend(null))
            {
                var (http, body) = await client.PatchListAsync<JsonElement>(path, new
                {
                    organizationId = organization.Data,
                    pageNumber = 1,
                    rowCount = 5,
                    sorting = sort == null ? null : new SortRequest { SortBy = sort, Type = SortType.Desc },
                    filtering = filter == null ? null : new FilterRequest { Criterias = [filter] },
                });

                if (http.StatusCode != HttpStatusCode.OK)
                    refused.Add($"{path} {filter?.FilterBy ?? $"sort {sort}"}: {(int)http.StatusCode} {string.Join(' ', body?.Messages?.Select(m => m.Message) ?? [])}");
            }
        }

        // Assert
        string.Join(Environment.NewLine, refused).Should().BeEmpty();
    }

    private static FilterCriteria Is(string property, object value) => new() { FilterBy = property, Value = value, Type = FilterType.EqualTo };

    private static FilterCriteria Has(string property) => new() { FilterBy = property, Value = "a", Type = FilterType.Contains };

    private static FilterCriteria Between(string property) => new() { FilterBy = property, Value = _day, OtherValue = "2026-12-31T00:00:00Z", Type = FilterType.Between };
}
