using FluentAssertions;
using Moq;
using Storeasy.Application.Utils.Models;
using Storeasy.Infrastructure.Revenue;
using Storeasy.Infrastructure.StoreClients;
using Storeasy.Infrastructure.Stores;
using Storeasy.UnitTests.TestSupport;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Storeasy.UnitTests.InfrastructureTests;

[Trait("Infrastructure Unit Tests", "Revenue reads against fake HTTP: the App Store Connect sales report request.")]
public class RevenueGatewayTests
{
    private static string AppleSecret()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        return JsonSerializer.Serialize(new { issuerId = "57246542-96fe-1a63-e053-0824d011072a", keyId = "ABC123DEFG", privateKey = key.ExportPkcs8PrivateKeyPem() });
    }

    private static byte[] Gzip(string text)
    {
        using var output = new MemoryStream();

        using (var zip = new GZipStream(output, CompressionLevel.Fastest))
            zip.Write(Encoding.UTF8.GetBytes(text));

        return output.ToArray();
    }

    [Fact]
    public async Task ReadAppleSales_ShouldAskForTheGzipReportLikeAppStoreConnectRequires()
    {
        // Arrange: like App Store Connect, the fake answers 406 unless Accept is application/a-gzip.
        HttpRequestMessage seen = null;
        var handler = new FakeHandler(request =>
        {
            seen = request;

            return request.Headers.Accept.Any(a => a.MediaType == "application/a-gzip")
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Gzip("Provider\tSKU\nAPPLE\tsku-1\n")) }
                : new HttpResponseMessage(HttpStatusCode.NotAcceptable) { Content = new StringContent("""{"errors":[{"detail":"The provided Accept header is not supported for this request"}]}""") };
        });
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(StoreGateway.HttpClientName)).Returns(() => new HttpClient(handler, disposeHandler: false));
        var gateway = new RevenueGateway(new StoreApiClient(factory.Object, TimeProvider.System), new RevenueOptions());

        // Act
        var report = await gateway.ReadAppleSalesAsync(AppleSecret(), "91222928", new DateOnly(2026, 11, 30), TestContext.Current.CancellationToken);

        // Assert
        report.Should().Contain("sku-1");
        seen.RequestUri.AbsolutePath.Should().Be("/v1/salesReports");
        seen.RequestUri.Query.Should().Contain("filter[vendorNumber]=91222928").And.Contain("filter[reportDate]=2026-11-30");
        seen.Headers.Authorization.Scheme.Should().Be("Bearer");
    }

    [Theory]
    [InlineData(2024, null, "YEARLY", "2024")]
    [InlineData(2026, 9, "MONTHLY", "2026-09")]
    public async Task ReadAppleSalesPeriod_ShouldAskForTheWholeYearOrMonth(int year, int? month, string frequency, string reportDate)
    {
        // Arrange
        var seen = new List<string>();
        var gateway = Create(request =>
        {
            seen.Add(request.RequestUri.Query);

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Gzip("Provider\tSKU\nAPPLE\tsku-1\n")) };
        });

        // Act
        var report = await gateway.ReadAppleSalesPeriodAsync(AppleSecret(), "85012345", year, month, TestContext.Current.CancellationToken);

        // Assert
        report.Should().Contain("sku-1");
        seen.Should().ContainSingle().Which.Should().Contain($"filter[frequency]={frequency}&").And.Contain($"filter[reportDate]={reportDate}&").And.Contain("filter[reportType]=SALES&");
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task ReadAppleSalesPeriod_ShouldAnswerNull_WhenAppleHasNoReport(HttpStatusCode status)
    {
        // Arrange
        var gateway = Create(_ => new HttpResponseMessage(status) { Content = new StringContent("""{"errors":[{"detail":"no report"}]}""") });

        // Act
        var report = await gateway.ReadAppleSalesPeriodAsync(AppleSecret(), "85012345", 2014, null, TestContext.Current.CancellationToken);

        // Assert
        report.Should().BeNull();
    }

    private static RevenueGateway Create(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new FakeHandler(respond);
        var factory = new Mock<IHttpClientFactory>();

        factory.Setup(f => f.CreateClient(StoreGateway.HttpClientName)).Returns(() => new HttpClient(handler, disposeHandler: false));

        return new RevenueGateway(new StoreApiClient(factory.Object, TimeProvider.System), new RevenueOptions());
    }

    [Theory]
    [InlineData("SUBSCRIPTION")]
    [InlineData("SUBSCRIPTION_EVENT")]
    public async Task ReadAppleSubscriptionReports_ShouldAskForTheCurrentVersion_AndAnswerNullWithoutAReport(string reportType)
    {
        // Arrange: Apple answers 404 for a day without a report.
        var seen = new List<string>();
        var handler = new FakeHandler(request =>
        {
            seen.Add(request.RequestUri.Query);

            return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("""{"errors":[{"status":"404","detail":"There were no sales for the date specified."}]}""") };
        });
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(StoreGateway.HttpClientName)).Returns(() => new HttpClient(handler, disposeHandler: false));
        var gateway = new RevenueGateway(new StoreApiClient(factory.Object, TimeProvider.System), new RevenueOptions());
        var day = new DateOnly(2026, 11, 30);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var report = reportType == "SUBSCRIPTION"
            ? await gateway.ReadAppleSubscriptionsAsync(AppleSecret(), "85012345", day, ct)
            : await gateway.ReadAppleSubscriptionEventsAsync(AppleSecret(), "85012345", day, ct);

        // Assert
        report.Should().BeNull();
        seen.Should().ContainSingle().Which.Should().Contain($"filter[reportType]={reportType}&").And.Contain("filter[reportSubType]=SUMMARY").And.Contain("filter[frequency]=DAILY").And.Contain("filter[version]=1_3");
    }
}
