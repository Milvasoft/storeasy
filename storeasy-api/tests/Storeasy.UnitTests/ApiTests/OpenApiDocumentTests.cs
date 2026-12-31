using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Milvasoft.Components.Rest.Request;
using Storeasy.Api.AppStartup;
using Storeasy.Application.Utils.Constants;
using Storeasy.Domain.Enums;
using System.Text.Json.Nodes;

namespace Storeasy.UnitTests.ApiTests;

/// <summary>
/// <see cref="StartupExtensions.AddOpenApi"/>: the document carries the API information, the request example and the enum values.
/// </summary>
[Trait("Api Unit Tests", "OpenAPI document.")]
public class OpenApiDocumentTests
{
    [Fact]
    public async Task AddOpenApi_ShouldDescribeTheApiAndTheListRequestExample()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseUrls("http://127.0.0.1:0");
        // The scheme provider of the bearer transformer; AddAuthentication would also load the data protection keys of the machine.
        builder.Services.AddAuthenticationCore();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddOpenApi([]);

        await using var app = builder.Build();

        app.MapPost("/list", (ListRequest request) => Results.Ok()).WithGroupName(GlobalConstant.DefaultApiVersion);

        await app.StartAsync(TestContext.Current.CancellationToken);

        // Act
        var document = await app.Services.GetRequiredKeyedService<IOpenApiDocumentProvider>(GlobalConstant.DefaultApiVersion)
                                         .GetOpenApiDocumentAsync(TestContext.Current.CancellationToken);

        var json = await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0, TestContext.Current.CancellationToken);

        // Assert
        document.Info.Title.Should().Be("Storeasy Api");
        document.Info.Version.Should().Be("v1");
        document.Info.Description.Should().Be("Storeasy api.");
        document.Info.Contact.Name.Should().Be("Storeasy");
        document.Info.Contact.Email.Should().Be("info@milvasoft.com");

        var example = JsonNode.Parse(json)["components"]["schemas"][nameof(ListRequest)]["example"];

        example["pageNumber"].GetValue<int>().Should().Be(1);
        example["rowCount"].GetValue<int>().Should().Be(10);
        example["filtering"]["criterias"][0]["filterBy"].GetValue<string>().Should().Be("Id");
        example["sorting"]["sortBy"].GetValue<string>().Should().Be("Id");
        example["aggregation"]["criterias"][0]["aggregateBy"].GetValue<string>().Should().Be("Id");
    }

    [Fact]
    public async Task AddOpenApi_ShouldListTheValuesOfAnEnum_ThatIsOnlyUsedAsANullableProperty()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddAuthenticationCore();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddOpenApi([]);

        await using var app = builder.Build();

        app.MapPost("/users", (NullableEnumRequest request) => Results.Ok()).WithGroupName(GlobalConstant.DefaultApiVersion);

        await app.StartAsync(TestContext.Current.CancellationToken);

        // Act
        var document = await app.Services.GetRequiredKeyedService<IOpenApiDocumentProvider>(GlobalConstant.DefaultApiVersion)
                                         .GetOpenApiDocumentAsync(TestContext.Current.CancellationToken);

        var json = await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_0, TestContext.Current.CancellationToken);

        // Assert
        var schema = JsonNode.Parse(json)["components"]["schemas"].AsObject().Single(s => s.Key.Contains(nameof(UserType))).Value;

        schema["type"].GetValue<string>().Should().Be("string");
        schema["enum"].AsArray().Select(value => value.GetValue<string>()).Should().Equal(Enum.GetValues<UserType>().Select(value => $"{(int)value} -> {value}"));
    }

    private sealed record NullableEnumRequest(UserType? UserType);
}
