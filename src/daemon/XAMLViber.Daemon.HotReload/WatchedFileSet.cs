using System.Collections.Concurrent;

namespace XAMLViber.Daemon.HotReload;

/// <summary>
/// Cross-platform file watcher scoped to a project graph. Debounces and coalesces events.
/// </summary>
public sealed class WatchedFileSet : IAsyncDisposable
{
    private readonly TimeSpan _debounce;
    private readonly ConcurrentDictionary<string, Timer> _timers = new();
    private readonly List<FileSystemWatcher> _watchers = [];
    private bool _disposed;

    public WatchedFileSet(IReadOnlyList<string> rootPaths, TimeSpan debounce)
    {
        _debounce = debounce;

        foreach (var rootPath in rootPaths)
        {
            if (!Directory.Exists(rootPath))
                continue;

            var watcher = new FileSystemWatcher(rootPath)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.DirectoryName
            };

            // Subscribe to all relevant events
            watcher.Changed += OnFileChanged;
            watcher.Created += OnFileChanged;
            watcher.Deleted += OnFileChanged;
            watcher.Renamed += OnFileRenamed;
            watcher.Error += OnWatcherError;

            try
            {
                watcher.EnableRaisingEvents = true;
                _watchers.Add(watcher);
            }
            catch
            {
                watcher.Dispose();
            }
        }
    }

    public event EventHandler<FileChangedEventArgs>? Changed;

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        if (!IsTrackedFile(e.Name))
            return;

        DebounceEvent(e.FullPath, GetChangeKind(e.ChangeType));
    }

    private void OnFileRenamed(object sender, RenamedEventArgs e)
    {
        if (!IsTrackedFile(e.Name))
            return;

        DebounceEvent(e.FullPath, FileChangeKind.Renamed);
    }

    private void OnWatcherError(object sender, ErrorEventArgs e)
    {
        if (e.GetException() is not null)
        {
            // Log but don't crash
        }
    }

    private static bool IsTrackedFile(string? filename)
    {
        if (filename is null)
            return false;

        var extension = Path.GetExtension(filename).ToLowerInvariant();
        return extension is ".xaml" or ".cs" or ".razor" or ".json";
    }

    private static FileChangeKind GetChangeKind(WatcherChangeTypes changeType) => changeType switch
    {
        WatcherChangeTypes.Created => FileChangeKind.Created,
        WatcherChangeTypes.Deleted => FileChangeKind.Deleted,
        WatcherChangeTypes.Changed => FileChangeKind.Modified,
        _ => FileChangeKind.Modified
    };

    private void DebounceEvent(string path, FileChangeKind kind)
    {
        if (_disposed)
            return;

        // If timer exists for this path, reset it
        if (_timers.TryGetValue(path, out var existingTimer))
        {
            existingTimer.Dispose();
        }

        // Create new timer
        var timer = new Timer(
            _ => FireEvent(path, kind),
            null,
            _debounce,
            Timeout.InfiniteTimeSpan
        );

        _timers[path] = timer;
    }

    private void FireEvent(string path, FileChangeKind kind)
    {
        if (_disposed)
            return;

        _timers.TryRemove(path, out var timer);
        timer?.Dispose();

        Changed?.Invoke(this, new FileChangedEventArgs { Path = path, Kind = kind });
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;

        // Dispose all watchers
        foreach (var watcher in _watchers)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }
        _watchers.Clear();

        // Dispose all timers
        foreach (var timer in _timers.Values)
        {
            timer.Dispose();
        }
        _timers.Clear();

        await Task.CompletedTask;
    }
}

public sealed class FileChangedEventArgs : EventArgs
{
    public required string Path { get; init; }
    public required FileChangeKind Kind { get; init; }
}

public enum FileChangeKind { Created, Modified, Deleted, Renamed }
