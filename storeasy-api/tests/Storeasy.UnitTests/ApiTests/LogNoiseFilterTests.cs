using Storeasy.Api.AppStartup;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Milvasoft.Core.Exceptions;
using Milvasoft.Middlewares.ExceptionHandling;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace Storeasy.UnitTests.ApiTests;

/// <summary>
/// <see cref="LogNoiseFilter"/> through the real Serilog pipeline: the expected token failure is dropped, everything else stays.
/// </summary>
[Trait("Api Unit Tests", "Log noise filter.")]
public class LogNoiseFilterTests
{
    private const string _jwtHandler = "Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerHandler";
    private static readonly EventId _processingMessageFailed = new(3, "ProcessingMessageFailed");

    private sealed class CapturingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }

    private static List<LogEvent> Write(string category, EventId eventId, Exception exception)
    {
        var sink = new CapturingSink();

        using var serilog = new LoggerConfiguration().Filter.ByExcluding(LogNoiseFilter.IsExpectedTokenFailure).WriteTo.Sink(sink).CreateLogger();
        using var factory = new SerilogLoggerFactory(serilog);

        factory.CreateLogger(category).LogError(eventId, exception, "Exception occurred while processing message.");

        return sink.Events;
    }

    [Fact]
    public void Filter_ShouldDropTheExpectedTokenFailure()
        => Write(_jwtHandler, _processingMessageFailed, new MilvaUserFriendlyException()).Should().BeEmpty();

    [Fact]
    public void Filter_ShouldKeepARealExceptionOfTheHandler()
        => Write(_jwtHandler, _processingMessageFailed, new InvalidOperationException("IDX20803: Unable to obtain configuration")).Should().ContainSingle();

    [Fact]
    public void Filter_ShouldKeepTheSameExceptionFromAnotherSource()
        => Write(typeof(MilvaExceptionHandlingMiddleware).FullName, new EventId(1, "Other"), new MilvaUserFriendlyException()).Should().ContainSingle();
}
