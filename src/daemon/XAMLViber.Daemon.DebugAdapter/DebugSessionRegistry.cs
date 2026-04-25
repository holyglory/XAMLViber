using System.Collections.Concurrent;

namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// Registry of active debug sessions. In v0.1, there's typically one session,
/// but the registry supports multiple sessions for future expansion.
/// </summary>
public sealed class DebugSessionRegistry
{
    private readonly ConcurrentDictionary<string, DebugSession> _sessions = new();
    private DebugSession? _current;

    public void Register(DebugSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        _sessions[session.SessionId] = session;
        _current = session;
    }

    public bool TryGet(string sessionId, out DebugSession? session)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            session = null;
            return false;
        }

        return _sessions.TryGetValue(sessionId, out session);
    }

    public bool TryRemove(string sessionId, out DebugSession? session)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            session = null;
            return false;
        }

        var removed = _sessions.TryRemove(sessionId, out session);
        if (removed && _current?.SessionId == sessionId)
            _current = _sessions.Values.FirstOrDefault();

        return removed;
    }

    public DebugSession? Current
    {
        get => _current;
        set => _current = value;
    }

    public IReadOnlyList<string> AllSessionIds => _sessions.Keys.ToList();
}
