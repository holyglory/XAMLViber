using Microsoft.Extensions.Logging;
using Xunit;
using XAMLViber.Protocol.Dto;
using XAMLViber.Runtime.Diagnostics;

namespace XAMLViber.Daemon.Tests.Diagnostics;

#pragma warning disable CA1848

public class LoggerSinkTests
{
    [Fact]
    public async Task LogError_Creates_Entry_With_Error_Severity()
    {
        var collector = new DiagnosticsCollector();
        var sink = new LoggerSink(collector);
        var logger = sink.CreateLogger("TestCategory");

        logger.LogError("Test error message");

        var snapshot = await collector.SnapshotAsync();
        var entry = snapshot.FirstOrDefault(e => e.Category == "TestCategory");

        Assert.NotNull(entry);
        Assert.Equal(DiagnosticSeverity.Error, entry!.Severity);
        Assert.Equal("Test error message", entry.Message);
    }

    [Fact]
    public async Task LogWarning_Creates_Entry_With_Warning_Severity()
    {
        var collector = new DiagnosticsCollector();
        var sink = new LoggerSink(collector);
        var logger = sink.CreateLogger("TestCategory");

        logger.LogWarning("Test warning message");

        var snapshot = await collector.SnapshotAsync();
        var entry = snapshot.FirstOrDefault(e => e.Category == "TestCategory");

        Assert.NotNull(entry);
        Assert.Equal(DiagnosticSeverity.Warning, entry!.Severity);
        Assert.Equal("Test warning message", entry.Message);
    }

    [Fact]
    public async Task LogInformation_Creates_Entry_With_Info_Severity()
    {
        var collector = new DiagnosticsCollector();
        var sink = new LoggerSink(collector);
        var logger = sink.CreateLogger("TestCategory");

        logger.LogInformation("Test info message");

        var snapshot = await collector.SnapshotAsync();
        var entry = snapshot.FirstOrDefault(e => e.Category == "TestCategory");

        Assert.NotNull(entry);
        Assert.Equal(DiagnosticSeverity.Info, entry!.Severity);
        Assert.Equal("Test info message", entry.Message);
    }

    [Fact]
    public async Task LogError_With_Exception_Captures_StackTrace()
    {
        var collector = new DiagnosticsCollector();
        var sink = new LoggerSink(collector);
        var logger = sink.CreateLogger("TestCategory");

        Exception? thrownEx = null;
        try
        {
            throw new InvalidOperationException("Test exception");
        }
        catch (Exception ex)
        {
            thrownEx = ex;
            logger.LogError(ex, "Error with exception");
        }

        var snapshot = await collector.SnapshotAsync();
        var entry = snapshot.FirstOrDefault(e => e.Category == "TestCategory");

        Assert.NotNull(entry);
        Assert.NotNull(entry!.StackTrace);
        Assert.Contains("LogError_With_Exception_Captures_StackTrace", entry.StackTrace!);
    }

    [Fact]
    public void Constructor_Requires_Collector()
    {
        Assert.Throws<ArgumentNullException>(() => new LoggerSink(null!));
    }

    [Fact]
    public void CreateLogger_Returns_Logger()
    {
        var collector = new DiagnosticsCollector();
        var sink = new LoggerSink(collector);

        var logger = sink.CreateLogger("TestCategory");
        Assert.NotNull(logger);
        Assert.IsAssignableFrom<ILogger>(logger);
    }

    [Fact]
    public void Dispose_Is_Safe()
    {
        var collector = new DiagnosticsCollector();
        var sink = new LoggerSink(collector);

        // Should not throw
        sink.Dispose();
    }
}

#pragma warning restore CA1848
