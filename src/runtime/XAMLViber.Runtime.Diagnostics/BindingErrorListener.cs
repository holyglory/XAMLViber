using XAMLViber.Protocol.Dto;

namespace XAMLViber.Runtime.Diagnostics;

/// <summary>
/// Listens to platform-specific binding error traces and normalizes them to <see cref="BindingError"/>.
/// Platform adapters (WPF in M1.P3, MAUI in M4.P1) wire their respective trace sources to call Report.
///
/// For WPF: PresentationTraceSources.DataBindingSource yields binding errors.
/// For MAUI: Platform-specific binding error hooks will call Report.
///
/// This cross-platform API allows consumers to stream all binding errors through a unified interface.
/// </summary>
public sealed class BindingErrorListener : IDisposable
{
    private readonly DiagnosticsCollector? _collector;

    public BindingErrorListener(DiagnosticsCollector? collector = null)
    {
        _collector = collector;
    }

    public event EventHandler<BindingError>? ErrorObserved;

    /// <summary>
    /// Called by platform adapters when they observe a binding error.
    /// </summary>
    public void Report(BindingError error)
    {
        // Emit to collector if available
        if (_collector != null)
        {
            var entry = new DiagnosticEntry(
                Timestamp: error.Timestamp,
                Severity: error.Severity switch
                {
                    "Error" => DiagnosticSeverity.Error,
                    "Warning" => DiagnosticSeverity.Warning,
                    _ => DiagnosticSeverity.Info,
                },
                Category: "Binding",
                Message: error.Message,
                Source: error.TargetElementId,
                StackTrace: null
            );
            _collector.Emit(entry);
        }

        // Raise event
        ErrorObserved?.Invoke(this, error);
    }

    public void Dispose()
    {
        // No-op; collector lifetime is managed separately.
    }
}
