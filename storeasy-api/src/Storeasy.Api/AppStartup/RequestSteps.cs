using OpenTelemetry;
using OpenTelemetry.Trace;
using System.Diagnostics;

namespace Storeasy.Api.AppStartup;

/// <summary>
/// Makes every place a request goes to visible as a step of its trace: database commands, Redis, messages and outgoing HTTP calls (object storage and gRPC included).
/// </summary>
public static class RequestSteps
{
    /// <summary>
    /// Adds the sources of the steps. Parameter values are never recorded: the database command is the parameterized text, Redis writes only the command name.
    /// Call it before the exporter, so that addresses are masked before they leave.
    /// </summary>
    /// <param name="tracing"></param>
    /// <returns></returns>
    public static TracerProviderBuilder AddRequestSteps(this TracerProviderBuilder tracing) => tracing.SetSampler(new ParentBasedSampler(new RootSampler()))
                                                                                                      .AddSource("Npgsql", "MassTransit")
                                                                                                      .AddRedisInstrumentation()
                                                                                                      .AddProcessor(new AddressMask());

    /// <summary>
    /// False for probes and polling endpoints: they would fill the traces without telling anything.
    /// </summary>
    /// <param name="context"></param>
    /// <returns></returns>
    public static bool IsTraced(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        return !path.Contains("/health", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Hides what may be a credential or a personal identifier in an address: the user info, the query values and long path segments
    /// (incoming webhook tokens, push device tokens).
    /// </summary>
    /// <param name="address"></param>
    /// <returns></returns>
    public static string Mask(string address)
    {
        if (string.IsNullOrEmpty(address))
            return address;

        var query = address.IndexOf('?');
        var plain = query < 0 ? address : address[..query];
        var start = plain.IndexOf("://", StringComparison.Ordinal);
        var host = start < 0 ? 0 : start + 3;
        var pathStart = plain.IndexOf('/', host);

        if (pathStart < 0)
            pathStart = plain.Length;

        var user = plain.LastIndexOf('@', Math.Max(pathStart - 1, 0));
        var origin = user >= host ? plain[..host] + plain[(user + 1)..pathStart] : plain[..pathStart];
        var segments = plain[pathStart..].Split('/').Select(s => s.Length >= 24 && s.Any(char.IsAsciiDigit) ? "***" : s);

        return origin + string.Join('/', segments);
    }

    /// <summary>
    /// Database and cache commands that belong to no request or job come from polling loops; they are not recorded.
    /// Outgoing HTTP calls of background work are kept.
    /// </summary>
    private sealed class RootSampler : Sampler
    {
        public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
            => new(samplingParameters.Kind != ActivityKind.Client || samplingParameters.Name.StartsWith("System.Net.Http", StringComparison.Ordinal));
    }

    private sealed class AddressMask : BaseProcessor<Activity>
    {
        private static readonly string[] _tags = ["url.full", "url.path"];

        public override void OnEnd(Activity data)
        {
            foreach (var tag in _tags)
                if (data.GetTagItem(tag) is string address)
                    data.SetTag(tag, Mask(address));
        }
    }
}
