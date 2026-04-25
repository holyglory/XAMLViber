using Microsoft.Extensions.Logging;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Runtime.Diagnostics;

/// <summary>
/// ILoggerProvider that funnels app log output into the DiagnosticsCollector.
/// </summary>
public sealed class LoggerSink : ILoggerProvider
{
    private readonly DiagnosticsCollector _collector;

    public LoggerSink(DiagnosticsCollector collector)
    {
        _collector = collector ?? throw new ArgumentNullException(nameof(collector));
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new LoggerImpl(_collector, categoryName);
    }

    public void Dispose()
    {
        // No-op; collector lifetime is managed separately.
    }

    private sealed class LoggerImpl : ILogger
    {
        private readonly DiagnosticsCollector _collector;
        private readonly string _categoryName;

        public LoggerImpl(DiagnosticsCollector collector, string categoryName)
        {
            _collector = collector;
            _categoryName = categoryName;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return NullScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel level,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            var severity = level switch
            {
                LogLevel.Trace => DiagnosticSeverity.Trace,
                LogLevel.Debug => DiagnosticSeverity.Debug,
                LogLevel.Information => DiagnosticSeverity.Info,
                LogLevel.Warning => DiagnosticSeverity.Warning,
                LogLevel.Error => DiagnosticSeverity.Error,
                LogLevel.Critical => DiagnosticSeverity.Critical,
                _ => DiagnosticSeverity.Info,
            };

            var entry = new DiagnosticEntry(
                Timestamp: DateTimeOffset.UtcNow,
                Severity: severity,
                Category: _categoryName,
                Message: message,
                Source: eventId.Name,
                StackTrace: exception?.StackTrace
            );
            _collector.Emit(entry);
        }

        private sealed class NullScope : IDisposable
        {
            public static NullScope Instance { get; } = new();

            public void Dispose()
            {
            }
        }
    }
}
