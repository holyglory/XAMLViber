namespace XAMLViber.Transport;

/// <summary>
/// A bidirectional, framed byte-level transport. Concrete implementations: WebSocket, named pipe.
/// </summary>
public interface ITransport : IAsyncDisposable
{
    TransportState State { get; }

    event EventHandler<TransportStateChangedEventArgs>? StateChanged;

    Task SendAsync(ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default);

    IAsyncEnumerable<ReadOnlyMemory<byte>> ReceiveAsync(CancellationToken cancellationToken = default);
}

public enum TransportState
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting,
    Faulted,
    Closed,
}

public sealed class TransportStateChangedEventArgs : EventArgs
{
    public required TransportState Previous { get; init; }
    public required TransportState Current { get; init; }
    public Exception? Exception { get; init; }
}
