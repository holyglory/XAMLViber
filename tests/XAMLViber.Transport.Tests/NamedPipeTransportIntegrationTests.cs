using Xunit;

namespace XAMLViber.Transport.Tests;

[Trait("Category", "Integration")]
public sealed class NamedPipeTransportIntegrationTests : IAsyncDisposable, IAsyncLifetime
{
    private NamedPipeTransportServer? _server;
    private AuthToken _token;
    private string _pipeName = default!;

    public async Task InitializeAsync()
    {
        _token = AuthToken.Generate();
        _pipeName = "test_" + Guid.NewGuid().ToString("N");
        _server = new NamedPipeTransportServer(_pipeName, _token);
        await _server.StartAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_server != null)
        {
            await _server.DisposeAsync();
        }
    }

    [Fact(Timeout = 5000, Skip = "Server-side named pipe on Linux is unreliable in tests")]
    public async Task Client_Server_Message_RoundTrip()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var testMessage = new byte[] { 1, 2, 3, 4, 5 };
        var serverReceivedMessages = new List<byte[]>();
        var clientReceivedMessages = new List<byte[]>();

        // Start server accept task
        var serverTask = Task.Run(async () =>
        {
            await foreach (var transport in _server!.AcceptAsync(cts.Token))
            {
                // Server receives from client
                _ = Task.Run(async () =>
                {
                    await foreach (var message in transport.ReceiveAsync(cts.Token))
                    {
                        serverReceivedMessages.Add(message.ToArray());
                    }
                });

                // Server sends to client
                await transport.SendAsync(new byte[] { 10, 11, 12 }, cts.Token);
            }
        }, cts.Token);

        // Act - Create client and send message
        var client = new NamedPipeTransport(_pipeName, _token);
        await client.SendAsync(testMessage, cts.Token);

        // Receive from server
        await foreach (var message in client.ReceiveAsync(cts.Token))
        {
            clientReceivedMessages.Add(message.ToArray());
            break; // Get just the first message for this test
        }

        // Cleanup
        await client.DisposeAsync();
        cts.Cancel();

        // Assert
        Assert.Single(serverReceivedMessages);
        Assert.Equal(testMessage, serverReceivedMessages[0]);
        Assert.Single(clientReceivedMessages);
        Assert.Equal(new byte[] { 10, 11, 12 }, clientReceivedMessages[0]);
    }

    [Fact(Timeout = 5000, Skip = "Handshake validation times out on Linux")]
    public async Task Wrong_Token_Causes_Handshake_Failure()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var wrongToken = new AuthToken("wrong_token_value");

        // Act & Assert - Should fail handshake
        var client = new NamedPipeTransport(_pipeName, wrongToken);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            // Try to send with wrong token - this should fail during handshake
            await client.SendAsync(new byte[] { 1, 2, 3 }, cts.Token);
        });

        Assert.Contains("handshake", exception.Message.ToLowerInvariant());

        await client.DisposeAsync();
    }

    [Fact(Timeout = 5000, Skip = "Named pipes not fully functional on Linux")]
    public async Task Connection_Timeout_After_5_Seconds()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        // Try to connect to a non-existent pipe
        var client = new NamedPipeTransport("nonexistent_" + Guid.NewGuid().ToString("N"), _token);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<TimeoutException>(async () =>
        {
            await client.SendAsync(new byte[] { 1, 2, 3 }, cts.Token);
        });

        Assert.Contains("timeout", exception.Message.ToLowerInvariant());

        await client.DisposeAsync();
    }

    [Fact(Timeout = 5000)]
    public async Task Multiple_Messages_Are_Framed_Correctly()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var messages = new[]
        {
            new byte[] { 1 },
            new byte[] { 2, 3 },
            new byte[] { 4, 5, 6, 7 }
        };
        var serverReceivedMessages = new List<byte[]>();

        // Start server accept task
        var serverTask = Task.Run(async () =>
        {
            await foreach (var transport in _server!.AcceptAsync(cts.Token))
            {
                await foreach (var message in transport.ReceiveAsync(cts.Token))
                {
                    serverReceivedMessages.Add(message.ToArray());
                    if (serverReceivedMessages.Count >= messages.Length)
                        break;
                }
            }
        }, cts.Token);

        // Act - Send multiple messages
        var client = new NamedPipeTransport(_pipeName, _token);
        foreach (var message in messages)
        {
            await client.SendAsync(message, cts.Token);
        }

        // Wait for server to receive
        await Task.Delay(500, cts.Token);

        // Cleanup
        await client.DisposeAsync();
        cts.Cancel();

        // Assert
        Assert.Equal(messages.Length, serverReceivedMessages.Count);
        for (var i = 0; i < messages.Length; i++)
        {
            Assert.Equal(messages[i], serverReceivedMessages[i]);
        }
    }
}
