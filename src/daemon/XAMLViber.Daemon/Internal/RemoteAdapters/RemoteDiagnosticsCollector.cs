using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Daemon.Internal.RemoteAdapters;

/// <summary>
/// Remote-forwarding IDiagnosticsCollector that calls tools via MCP client.
/// </summary>
internal sealed class RemoteDiagnosticsCollector : IDiagnosticsCollector
{
    private readonly IMcpClient _client;

    public RemoteDiagnosticsCollector(IMcpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async IAsyncEnumerable<DiagnosticEntry> StreamAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // M9 scope: advanced diagnostics not yet implemented
        await Task.CompletedTask.ConfigureAwait(false);
        yield break;
    }

    public Task<IReadOnlyList<DiagnosticEntry>> SnapshotAsync(DateTimeOffset? since = null, CancellationToken cancellationToken = default)
    {
        // M9 scope: advanced diagnostics not yet implemented
        throw new NotSupportedException("Diagnostics snapshot not yet implemented; pending M9");
    }

    public Task<IReadOnlyList<BindingError>> GetBindingErrorsAsync(CancellationToken cancellationToken = default)
    {
        // M9 scope: advanced diagnostics not yet implemented
        throw new NotSupportedException("Binding error collection not yet implemented; pending M9");
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        // M9 scope: advanced diagnostics not yet implemented
        throw new NotSupportedException("Diagnostics clear not yet implemented; pending M9");
    }
}
