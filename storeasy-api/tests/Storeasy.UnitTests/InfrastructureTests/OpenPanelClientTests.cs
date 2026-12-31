using FluentAssertions;
using Moq;
using Storeasy.Application.Interfaces;
using Storeasy.Application.Utils.Marketing;
using Storeasy.Application.Utils.Models;
using Storeasy.Infrastructure.Marketing;
using Storeasy.UnitTests.TestSupport;
using System.Net;

namespace Storeasy.UnitTests.InfrastructureTests;

[Trait("Infrastructure Unit Tests", "OpenPanel reads against fake HTTP: addresses, headers, periods and failures.")]
public class OpenPanelClientTests
{
    private static readonly OpenPanelAccess _access = new("https://stats.example.com/api", "client-1", "sec_1");

    private readonly List<HttpRequestMessage> _seen = [];

    private OpenPanelClient Client(string answer, HttpStatusCode status = HttpStatusCode.OK, Exception failure = null)
    {
        var handler = new FakeHandler(request =>
        {
            _seen.Add(request);

            return failure == null ? new HttpResponseMessage(status) { Content = new StringContent(answer) } : throw failure;
        });
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(OpenPanelClient.HttpClientName)).Returns(() => new HttpClient(handler, disposeHandler: false));

        return new OpenPanelClient(factory.Object, new MarketingOptions { BusyPauseSeconds = 0 });
    }

    [Fact]
    public async Task Projects_ShouldBeAskedWithTheClientHeaders()
    {
        // Act
        var projects = await Client("""{"data":[{"id":"mola","name":"Mola","organizationId":"kuzey","domain":"https://mola.example"}]}""").ListProjectsAsync(_access, TestContext.Current.CancellationToken);

        // Assert
        projects.Should().Equal(new OpenPanelProject("mola", "Mola", "kuzey", "https://mola.example"));
        _seen.Single().RequestUri.AbsoluteUri.Should().Be("https://stats.example.com/api/manage/projects");
        _seen.Single().Headers.GetValues("openpanel-client-id").Should().Equal("client-1");
        _seen.Single().Headers.GetValues("openpanel-client-secret").Should().Equal("sec_1");
    }

    [Fact]
    public async Task Traffic_ShouldAskForTheDayAfter_AndLeaveItOut()
    {
        // Arrange
        const string answer = """{"series":[{"date":"2026-11-28T00:00:00.000Z","total_sessions":1},{"date":"2026-11-29T00:00:00.000Z","total_sessions":2},{"date":"2026-11-30T00:00:00.000Z","total_sessions":"3"},{"date":"2026-12-01T00:00:00.000Z","total_sessions":4}]}""";

        // Act
        var days = await Client(answer).GetTrafficAsync(_access, "mola web", new DateOnly(2026, 11, 29), new DateOnly(2026, 11, 30), TestContext.Current.CancellationToken);

        // Assert
        days.Select(d => (d.Date, d.Visits)).Should().Equal((new DateOnly(2026, 11, 29), 2L), (new DateOnly(2026, 11, 30), 3L));
        _seen.Single().RequestUri.PathAndQuery.Should().Be("/api/insights/mola%20web/overview?startDate=2026-11-29&endDate=2026-12-01&interval=day");
    }

    [Fact]
    public async Task Search_ShouldKeepTheEndDay_AndAcceptAnEmptyAnswer()
    {
        // Act
        var days = await Client("""{"data":[]}""").GetSearchAsync(_access, "mola", new DateOnly(2026, 11, 29), new DateOnly(2026, 11, 30), TestContext.Current.CancellationToken);

        // Assert
        days.Should().BeEmpty("a project without Search Console answers an empty list");
        _seen.Single().RequestUri.PathAndQuery.Should().Be("/api/insights/mola/gsc/overview?startDate=2026-11-29&endDate=2026-11-30&interval=day");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, 401, false)]
    [InlineData(HttpStatusCode.NotFound, 404, false)]
    [InlineData(HttpStatusCode.TooManyRequests, 429, true)]
    [InlineData(HttpStatusCode.BadGateway, 502, true)]
    public async Task Refusals_ShouldTellWhetherToTryAgain(HttpStatusCode status, int code, bool transient)
    {
        // Act
        var act = () => Client("no", status).ListProjectsAsync(_access, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<StoreCallException>()).Which.Should().BeEquivalentTo(new { StatusCode = (int?)code, Transient = transient });
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 2)]
    [InlineData(HttpStatusCode.BadGateway, 1)]
    public async Task TooManyRequests_ShouldBeAskedOnceMore(HttpStatusCode status, int requests)
    {
        // Act
        var act = () => Client("slow down", status).ListProjectsAsync(_access, TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<StoreCallException>();
        _seen.Should().HaveCount(requests);
    }

    [Theory]
    [InlineData("<html>the dashboard</html>")]
    [InlineData("{\"message\":\"hello\"}")]
    public async Task AnotherPage_ShouldNotPassForAnOpenPanelApi(string answer)
    {
        // Act
        var act = () => Client(answer).ListProjectsAsync(_access, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<StoreCallException>()).Which.Transient.Should().BeFalse();
    }

    [Fact]
    public async Task NoConnection_ShouldBeTransient()
    {
        // Act
        var act = () => Client(null, failure: new HttpRequestException("refused")).ListProjectsAsync(_access, TestContext.Current.CancellationToken);

        // Assert
        (await act.Should().ThrowAsync<StoreCallException>()).Which.Transient.Should().BeTrue();
    }
}
