using System.Net;
using System.Net.Sockets;
using Xunit;

namespace XAMLViber.Transport.Tests;

[Trait("Category", "Integration")]
public sealed class WebSocketTransportIntegrationTests : IAsyncDisposable, IAsyncLifetime
{
    private WebSocketTransportServer? _server;
    private AuthToken _token;
    private Uri? _endpoint;

    public async Task InitializeAsync()
    {
        _token = AuthToken.Generate();

        // Find an available port
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        var serverUri = new Uri($"http://127.0.0.1:{port}/");
        _server = new WebSocketTransportServer(serverUri, _token);
        await _server.StartAsync();
        _endpoint = new Uri($"ws://127.0.0.1:{port}/");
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

    [Fact(Timeout = 5000, Skip = "HttpListener not available on Linux")]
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
        var client = new WebSocketTransport(_endpoint!, _token);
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

    [Fact(Timeout = 5000, Skip = "HttpListener not available on Linux")]
    public async Task Wrong_Token_Returns_Unauthorized()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var wrongToken = new AuthToken("wrong_token_value");

        // Act & Assert - Should fail to connect with wrong token
        var client = new WebSocketTransport(_endpoint!, wrongToken);

        var exception = await Assert.ThrowsAsync<Exception>(async () =>
        {
            // Try to send with wrong token - this should fail during connection
            await client.SendAsync(new byte[] { 1, 2, 3 }, cts.Token);
        });

        await client.DisposeAsync();
    }

    [Fact(Timeout = 5000, Skip = "HttpListener not available on Linux")]
    public async Task Multiple_Clients_Can_Connect()
    {
        // Arrange
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var connectedTransports = new List<ITransport>();

        // Start server accept task
        _ = Task.Run(async () =>
        {
            var count = 0;
            await foreach (var transport in _server!.AcceptAsync(cts.Token))
            {
                connectedTransports.Add(transport);
                count++;
                if (count >= 2)
                    break;
            }
        }, cts.Token);

        // Act - Create two clients
        var client1 = new WebSocketTransport(_endpoint!, _token);
        var client2 = new WebSocketTransport(_endpoint!, _token);

        await client1.SendAsync(new byte[] { 1 }, cts.Token);
        await client2.SendAsync(new byte[] { 2 }, cts.Token);

        // Wait a bit for server to accept connections
        await Task.Delay(500, cts.Token);

        // Assert
        Assert.Equal(2, connectedTransports.Count);

        // Cleanup
        await client1.DisposeAsync();
        await client2.DisposeAsync();
        cts.Cancel();
    }
}
