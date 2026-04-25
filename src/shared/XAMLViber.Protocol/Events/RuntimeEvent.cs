namespace XAMLViber.Protocol.Events;

/// <summary>
/// Base type for push notifications emitted by the runtime library to subscribed clients.
/// </summary>
public abstract record RuntimeEvent(string SessionId, DateTimeOffset Timestamp);

public sealed record VisualTreeChangedEvent(string SessionId, DateTimeOffset Timestamp, string? RootId)
    : RuntimeEvent(SessionId, Timestamp);

public sealed record BindingErrorEvent(string SessionId, DateTimeOffset Timestamp, Dto.BindingError Error)
    : RuntimeEvent(SessionId, Timestamp);

public sealed record ExceptionEvent(string SessionId, DateTimeOffset Timestamp, string TypeName, string Message, string? StackTrace)
    : RuntimeEvent(SessionId, Timestamp);

public sealed record HotReloadAppliedEvent(string SessionId, DateTimeOffset Timestamp, IReadOnlyList<string> ChangedFiles)
    : RuntimeEvent(SessionId, Timestamp);
