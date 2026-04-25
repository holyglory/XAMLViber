namespace XAMLViber.Protocol.Dto;

public sealed record DiagnosticEntry(
    DateTimeOffset Timestamp,
    DiagnosticSeverity Severity,
    string Category,
    string Message,
    string? Source,
    string? StackTrace);

public enum DiagnosticSeverity
{
    Trace,
    Debug,
    Info,
    Warning,
    Error,
    Critical,
}
