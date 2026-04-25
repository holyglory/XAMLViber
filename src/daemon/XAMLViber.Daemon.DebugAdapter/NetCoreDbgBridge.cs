namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// Spawns netcoredbg, speaks DAP to it over stdio, exposes a managed facade for the MCP debug tools.
/// </summary>
public sealed class NetCoreDbgBridge : IAsyncDisposable
{
    public NetCoreDbgBridge(string netCoreDbgPath) => throw new NotImplementedException();

    public Task AttachAsync(int processId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task LaunchAsync(string executablePath, string[] args, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task DetachAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public ValueTask DisposeAsync() => throw new NotImplementedException();
}
