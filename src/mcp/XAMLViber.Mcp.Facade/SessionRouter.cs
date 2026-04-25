using XAMLViber.Abstractions;
using XAMLViber.Daemon;

namespace XAMLViber.Mcp.Facade;

/// <summary>
/// Resolves a session by ID or by default logic (single active session).
/// </summary>
public sealed class SessionRouter
{
    internal readonly SessionManager _sessionManager;

    public SessionRouter(SessionManager sessionManager)
    {
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
    }

    /// <summary>
    /// Returns a snapshot of all active sessions.
    /// </summary>
    public IReadOnlyCollection<ISession> AllSessions => _sessionManager.Active;

    /// <summary>
    /// Resolve a session by ID or by default.
    /// </summary>
    /// <param name="sessionId">Session ID; if null, returns the single active session.</param>
    /// <returns>The resolved session.</returns>
    /// <exception cref="InvalidOperationException">If no sessions are active or multiple sessions are active when sessionId is null.</exception>
    /// <exception cref="KeyNotFoundException">If the specified sessionId is not found.</exception>
    public ISession Resolve(string? sessionId)
    {
        if (sessionId is not null)
        {
            return _sessionManager.Find(sessionId) ?? throw new KeyNotFoundException($"Session '{sessionId}' not found.");
        }

        // No explicit session ID — resolve by default logic
        var activeSessions = _sessionManager.Active;

        if (activeSessions.Count == 0)
        {
            throw new InvalidOperationException("No active sessions. Start one with `sessions/attach`.");
        }

        if (activeSessions.Count > 1)
        {
            throw new InvalidOperationException($"Multiple sessions active ({activeSessions.Count}). Specify sessionId in tool arguments.");
        }

        return activeSessions.First();
    }
}
