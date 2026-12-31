using Milvasoft.Core.Exceptions;
using Serilog.Events;

namespace Storeasy.Api.AppStartup;

/// <summary>
/// Events kept out of the log, applied to the Serilog pipeline.
/// </summary>
public static class LogNoiseFilter
{
    /// <summary>
    /// True for the "Exception occurred while processing message." error of an expired or invalid token. OnAuthenticationFailed
    /// answers those with 419/401 by throwing <see cref="MilvaUserFriendlyException"/>, which JwtBearerHandler logs as an
    /// error on every such request. Any other exception there (e.g. the signing keys could not be fetched) is a real one and stays.
    /// </summary>
    /// <param name="logEvent">The log event.</param>
    /// <returns>True when the event is the expected token failure.</returns>
    public static bool IsExpectedTokenFailure(LogEvent logEvent)
        => logEvent.Exception is MilvaUserFriendlyException
           && logEvent.Properties.TryGetValue("SourceContext", out var sourceContext)
           && sourceContext.ToString().Contains("JwtBearerHandler")
           && logEvent.Properties.TryGetValue("EventId", out var eventId)
           && eventId.ToString().Contains("ProcessingMessageFailed");
}
