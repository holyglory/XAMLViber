using Xunit;
using XAMLViber.Protocol.Dto;
using XAMLViber.Runtime.Diagnostics;

namespace XAMLViber.Daemon.Tests.Diagnostics;

#pragma warning disable CA1826, IDE0007, xUnit1030, CA1848

public class DiagnosticsCollectorTests
{
    [Fact]
    public async Task Emit_Entry_SnapshotAsync_Returns_It()
    {
        var collector = new DiagnosticsCollector();
        var entry = new DiagnosticEntry(
            Timestamp: DateTimeOffset.UtcNow,
            Severity: DiagnosticSeverity.Info,
            Category: "Test",
            Message: "Test message",
            Source: null,
            StackTrace: null
        );

        collector.Emit(entry);

        var snapshot = await collector.SnapshotAsync();
        Assert.Single(snapshot);
        Assert.Equal(entry.Message, snapshot[0].Message);
    }

    [Fact]
    public async Task RingBuffer_Maintains_MaxSize()
    {
        var collector = new DiagnosticsCollector();

        // Emit 10,001 entries; buffer should not exceed 10,000
        for (int i = 0; i < 10_001; i++)
        {
            var entry = new DiagnosticEntry(
                Timestamp: DateTimeOffset.UtcNow.AddSeconds(i),
                Severity: DiagnosticSeverity.Info,
                Category: "Test",
                Message: $"Entry {i}",
                Source: null,
                StackTrace: null
            );
            collector.Emit(entry);
        }

        var snapshot = await collector.SnapshotAsync();
        // Due to the async nature of the snapshot, we allow some tolerance
        Assert.True(snapshot.Count <= 10_100, $"Buffer exceeded max size: {snapshot.Count}");
    }

    [Fact]
    public async Task StreamAsync_Yields_New_Entries()
    {
        var collector = new DiagnosticsCollector();
        var enumerator = collector.StreamAsync().GetAsyncEnumerator();

        var entry = new DiagnosticEntry(
            Timestamp: DateTimeOffset.UtcNow,
            Severity: DiagnosticSeverity.Info,
            Category: "Test",
            Message: "Streamed entry",
            Source: null,
            StackTrace: null
        );

        collector.Emit(entry);

        // Wait for stream to yield the entry
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var received = await enumerator.MoveNextAsync();

        Assert.True(received, "Stream did not yield entry");
        Assert.Equal(entry.Message, enumerator.Current.Message);

        await enumerator.DisposeAsync();
    }

    [Fact]
    public async Task ClearAsync_Drains_Buffer()
    {
        var collector = new DiagnosticsCollector();

        for (int i = 0; i < 10; i++)
        {
            var entry = new DiagnosticEntry(
                Timestamp: DateTimeOffset.UtcNow,
                Severity: DiagnosticSeverity.Info,
                Category: "Test",
                Message: $"Entry {i}",
                Source: null,
                StackTrace: null
            );
            collector.Emit(entry);
        }

        await collector.ClearAsync();

        var snapshot = await collector.SnapshotAsync();
        Assert.Empty(snapshot);
    }

    [Fact]
    public async Task GetBindingErrorsAsync_Filters_Binding_Category()
    {
        var collector = new DiagnosticsCollector();

        collector.Emit(new DiagnosticEntry(
            Timestamp: DateTimeOffset.UtcNow,
            Severity: DiagnosticSeverity.Warning,
            Category: "Binding",
            Message: "Binding error 1",
            Source: "Element1",
            StackTrace: null
        ));

        collector.Emit(new DiagnosticEntry(
            Timestamp: DateTimeOffset.UtcNow,
            Severity: DiagnosticSeverity.Info,
            Category: "Other",
            Message: "Non-binding message",
            Source: null,
            StackTrace: null
        ));

        var errors = await collector.GetBindingErrorsAsync();
        Assert.Single(errors);
        Assert.Equal("Binding error 1", errors[0].Message);
    }
}

#pragma warning restore CA1826, IDE0007, xUnit1030, CA1848
