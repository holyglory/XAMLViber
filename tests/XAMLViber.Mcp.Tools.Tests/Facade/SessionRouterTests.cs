using Xunit;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Facade;

namespace XAMLViber.Mcp.Tools.Tests.Facade;

public sealed class SessionRouterTests
{
    [Fact]
    public void Resolve_NoSessions_ThrowsInvalidOperationException()
    {
        // Arrange
        var sessionManager = new SessionManager();
        var router = new SessionRouter(sessionManager);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => router.Resolve(null));
        Assert.Contains("No active sessions", ex.Message);
    }

    [Fact]
    public void Resolve_ExplicitSessionId_NotFound_Throws()
    {
        // Arrange
        var sessionManager = new SessionManager();
        var router = new SessionRouter(sessionManager);

        // Act & Assert - we can't directly verify this without access to SessionManager internals
        var ex = Assert.Throws<KeyNotFoundException>(() => router.Resolve("session-1"));
        Assert.Contains("not found", ex.Message);
    }

    [Fact]
    public void AllSessions_ReturnsSnapshot()
    {
        // Arrange
        var sessionManager = new SessionManager();
        var router = new SessionRouter(sessionManager);

        // Act
        var sessions = router.AllSessions;

        // Assert
        Assert.Empty(sessions);
    }
}
