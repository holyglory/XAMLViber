using XAMLViber.Protocol.Dto;

namespace XAMLViber.Abstractions;

public interface IDiagnosticsCollector
{
    IAsyncEnumerable<DiagnosticEntry> StreamAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DiagnosticEntry>> SnapshotAsync(DateTimeOffset? since = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BindingError>> GetBindingErrorsAsync(CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}
