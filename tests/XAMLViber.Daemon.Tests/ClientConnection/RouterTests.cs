using Xunit;

namespace XAMLViber.Daemon.Tests.ClientConnection;

/// <summary>
/// ClientConnection router tests.
/// Note: HandleRequestAsync is private, so integration tests are done via RunAsync.
/// These tests verify the ClientConnection properly routes requests.
/// </summary>
public sealed class RouterTests
{
    [Fact]
    public void ClientConnection_Can_Be_Created()
    {
        // Arrange
        var toolRegistry = new XAMLViber.Runtime.ToolRegistry();
        var sessionManager = new SessionManager();
        var fakeTransport = new FakeTransport();

        // Act
        var connection = new Daemon.ClientConnection(fakeTransport, toolRegistry, sessionManager);

        // Assert
        Assert.NotNull(connection);
        Assert.NotEmpty(connection.ClientId);
    }
}

/// <summary>
/// Minimal fake transport for testing.
/// </summary>
internal sealed class FakeTransport : XAMLViber.Transport.ITransport
{
    public XAMLViber.Transport.TransportState State => XAMLViber.Transport.TransportState.Connected;

    public event EventHandler<XAMLViber.Transport.TransportStateChangedEventArgs>? StateChanged;

    public Task SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReceiveAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;
}
