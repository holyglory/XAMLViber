namespace XAMLViber.Protocol.Dto;

public sealed record BindingError(
    DateTimeOffset Timestamp,
    string TargetElementId,
    string TargetProperty,
    string? Path,
    string? DataContextType,
    string Message,
    string? Severity);
