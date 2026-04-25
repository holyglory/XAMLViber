using System.Collections.Concurrent;
using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;

#if NET10_0_OR_GREATER
using System.Threading.Channels;
#endif

namespace XAMLViber.Runtime.Diagnostics;

public sealed class DiagnosticsCollector : IDiagnosticsCollector, IDisposable
{
    private const int MaxBufferSize = 10_000;
    private readonly ConcurrentQueue<DiagnosticEntry> _buffer = new();
    private readonly List<DiagnosticEntry> _bufferSnapshot = new(); // Protected by _lock
    private readonly ReaderWriterLockSlim _lock = new();
#if NET10_0_OR_GREATER
    private readonly Channel<DiagnosticEntry> _streamChannel = Channel.CreateUnbounded<DiagnosticEntry>();
#endif
    private readonly List<BindingError> _bindingErrors = new(); // Protected by _lock

    public DiagnosticsCollector()
    {
    }

    public void Emit(DiagnosticEntry entry)
    {
        _buffer.Enqueue(entry);

        // Maintain buffer size
        while (_buffer.Count > MaxBufferSize)
        {
            _buffer.TryDequeue(out _);
        }

        // Update snapshot and binding errors
        _lock.EnterWriteLock();
        try
        {
            _bufferSnapshot.Add(entry);
            if (entry.Category == "Binding")
            {
                _bindingErrors.Add(new BindingError(
                    Timestamp: entry.Timestamp,
                    TargetElementId: entry.Source ?? string.Empty,
                    TargetProperty: string.Empty,
                    Path: null,
                    DataContextType: null,
                    Message: entry.Message,
                    Severity: entry.Severity.ToString()
                ));
            }
        }
        finally
        {
            _lock.ExitWriteLock();
        }

        // Send to stream
#if NET10_0_OR_GREATER
        _ = _streamChannel.Writer.TryWrite(entry);
#endif
    }

    public IAsyncEnumerable<DiagnosticEntry> StreamAsync(CancellationToken cancellationToken = default)
    {
#if NET10_0_OR_GREATER
        return _streamChannel.Reader.ReadAllAsync(cancellationToken);
#else
        throw new NotSupportedException("Streaming diagnostics requires .NET 10.0+");
#endif
    }

    public Task<IReadOnlyList<DiagnosticEntry>> SnapshotAsync(DateTimeOffset? since = null, CancellationToken cancellationToken = default)
    {
        _lock.EnterReadLock();
        try
        {
            var entries = _bufferSnapshot
                .Where(e => since == null || e.Timestamp >= since)
                .ToList();
            return Task.FromResult<IReadOnlyList<DiagnosticEntry>>(entries.AsReadOnly());
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public Task<IReadOnlyList<BindingError>> GetBindingErrorsAsync(CancellationToken cancellationToken = default)
    {
        _lock.EnterReadLock();
        try
        {
            return Task.FromResult<IReadOnlyList<BindingError>>(_bindingErrors.AsReadOnly());
        }
        finally
        {
            _lock.ExitReadLock();
        }
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _lock.EnterWriteLock();
        try
        {
            while (_buffer.TryDequeue(out _)) { }
            _bufferSnapshot.Clear();
            _bindingErrors.Clear();
            return Task.CompletedTask;
        }
        finally
        {
            _lock.ExitWriteLock();
        }
    }

    public void Dispose()
    {
#if NET10_0_OR_GREATER
        _streamChannel.Writer.TryComplete();
#endif
        _lock?.Dispose();
    }
}
