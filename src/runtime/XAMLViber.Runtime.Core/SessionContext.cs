using XAMLViber.Protocol.Dto;

namespace XAMLViber.Runtime;

/// <summary>
/// Describes the single session owned by an in-process runtime. Every app instance is one session.
/// </summary>
public sealed class SessionContext
{
    public SessionContext()
    {
        SessionId = Guid.NewGuid().ToString();
        StartedAt = DateTimeOffset.UtcNow;
    }

    public SessionContext(string sessionId)
    {
        SessionId = sessionId;
        StartedAt = DateTimeOffset.UtcNow;
    }

    public string SessionId { get; }

    public required SessionInfo Info { get; set; }

    public DateTimeOffset StartedAt { get; }
}
