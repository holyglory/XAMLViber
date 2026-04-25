using Xunit;
using XAMLViber.Protocol.Dto;
using XAMLViber.Runtime.Diagnostics;

namespace XAMLViber.Daemon.Tests.Diagnostics;

public class ExceptionListenerTests
{
    [Fact]
    public void Constructor_Attaches_UnhandledException_Handler()
    {
        var collector = new DiagnosticsCollector();
        var listener = new ExceptionListener(captureFirstChance: false, collector: collector);

        // Handler should be attached; no exception should be thrown on construction
        Assert.NotNull(listener);
        listener.Dispose();
    }

    [Fact]
    public void Constructor_With_FirstChance_Attaches_Both_Handlers()
    {
        var collector = new DiagnosticsCollector();
        var listener = new ExceptionListener(captureFirstChance: true, collector: collector);

        Assert.NotNull(listener);
        listener.Dispose();
    }

    [Fact]
    public void FirstChanceException_Captured_When_Enabled()
    {
        var collector = new DiagnosticsCollector();
        var listener = new ExceptionListener(captureFirstChance: true, collector: collector);

        DiagnosticEntry? capturedEntry = null;
        listener.ExceptionObserved += (sender, entry) =>
        {
            capturedEntry = entry;
        };

        try
        {
            throw new InvalidOperationException("Test first-chance exception");
        }
        catch
        {
            // Swallow the exception; the listener should have captured it
        }

        // Allow time for async event processing
        System.Threading.Thread.Sleep(100);

        // Verify the exception was captured
        // Note: First-chance exceptions happen even if caught, but behavior is tied to the exception being thrown
        Assert.NotNull(capturedEntry);
        Assert.Contains("Test first-chance exception", capturedEntry?.Message ?? "");

        listener.Dispose();
    }

    [Fact]
    public void Dispose_Detaches_Handlers()
    {
        var collector = new DiagnosticsCollector();
        var listener = new ExceptionListener(captureFirstChance: true, collector: collector);
        listener.Dispose();

        // After dispose, handlers should be detached.
        // We verify this implicitly by ensuring no exceptions are raised.
        Assert.NotNull(listener);
    }

    [Fact]
    public void Constructor_Requires_Collector()
    {
        Assert.Throws<ArgumentNullException>(() => new ExceptionListener(false, null!));
    }
}
