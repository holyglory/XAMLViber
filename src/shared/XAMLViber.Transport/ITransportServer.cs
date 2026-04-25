namespace XAMLViber.Transport;

public interface ITransportServer : IAsyncDisposable
{
    Uri Endpoint { get; }

    Task StartAsync(CancellationToken cancellationToken = default);

    Task StopAsync(CancellationToken cancellationToken = default);

    IAsyncEnumerable<ITransport> AcceptAsync(CancellationToken cancellationToken = default);
}
