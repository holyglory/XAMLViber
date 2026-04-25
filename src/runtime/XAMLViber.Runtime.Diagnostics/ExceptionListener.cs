using System.Runtime.ExceptionServices;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Runtime.Diagnostics;

public sealed class ExceptionListener : IDisposable
{
    private readonly bool _captureFirstChance;
    private readonly DiagnosticsCollector _collector;

    public ExceptionListener(bool captureFirstChance, DiagnosticsCollector collector)
    {
        _captureFirstChance = captureFirstChance;
        _collector = collector ?? throw new ArgumentNullException(nameof(collector));

        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        if (captureFirstChance)
        {
            AppDomain.CurrentDomain.FirstChanceException += OnFirstChanceException;
        }
    }

    public event EventHandler<DiagnosticEntry>? ExceptionObserved;

    private void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            var entry = new DiagnosticEntry(
                Timestamp: DateTimeOffset.UtcNow,
                Severity: DiagnosticSeverity.Critical,
                Category: "Exception",
                Message: ex.Message,
                Source: ex.GetType().FullName,
                StackTrace: ex.StackTrace
            );
            _collector.Emit(entry);
            ExceptionObserved?.Invoke(this, entry);
        }
    }

    private void OnFirstChanceException(object? sender, FirstChanceExceptionEventArgs e)
    {
        var entry = new DiagnosticEntry(
            Timestamp: DateTimeOffset.UtcNow,
            Severity: DiagnosticSeverity.Error,
            Category: "Exception",
            Message: e.Exception.Message,
            Source: e.Exception.GetType().FullName,
            StackTrace: e.Exception.StackTrace
        );
        _collector.Emit(entry);
        ExceptionObserved?.Invoke(this, entry);
    }

    public void Dispose()
    {
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        if (_captureFirstChance)
        {
            AppDomain.CurrentDomain.FirstChanceException -= OnFirstChanceException;
        }
    }
}
