using System.Collections.Concurrent;
using XAMLViber.Abstractions;
using XAMLViber.Daemon.BuildHost;

namespace XAMLViber.Daemon.HotReload;

public sealed class HotReloadEngine : IAsyncDisposable
{
    private readonly WatchedFileSet _files;
    private readonly XamlReloader _xaml;
    private readonly CodeReloader _code;
    private readonly ConcurrentDictionary<string, ISession> _sessions = new();
    private readonly ConcurrentDictionary<string, HotReloadSessionStatus> _statusBySession = new();
    private ProjectGraph? _projectGraph;
    private bool _running;
    private bool _disposed;

    public HotReloadEngine(WatchedFileSet files, XamlReloader xaml, CodeReloader code)
    {
        _files = files;
        _xaml = xaml;
        _code = code;
    }

    public void AttachSession(ISession session)
    {
        _sessions.TryAdd(session.Info.SessionId, session);

        // Subscribe to hot reload events
        var status = new HotReloadSessionStatus
        {
            SessionId = session.Info.SessionId,
            LastAppliedAt = null,
            LastAppliedFiles = Array.Empty<string>(),
            SupportedKinds = "both"
        };

        _statusBySession.TryAdd(session.Info.SessionId, status);

        session.HotReload.Applied += (sender, args) =>
        {
            if (_statusBySession.TryGetValue(session.Info.SessionId, out var currentStatus))
            {
                currentStatus.LastAppliedAt = args.Timestamp;
                currentStatus.LastAppliedFiles = args.ChangedFiles;
            }
        };
    }

    public void DetachSession(string sessionId)
    {
        _sessions.TryRemove(sessionId, out _);
        _statusBySession.TryRemove(sessionId, out _);
    }

    public void SetSolution(string solutionPath, ProjectGraph projectGraph)
    {
        _projectGraph = projectGraph;
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_running || _disposed)
            return Task.CompletedTask;

        _running = true;
        _files.Changed += OnFileChanged;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_running || _disposed)
            return Task.CompletedTask;

        _running = false;
        _files.Changed -= OnFileChanged;
        return Task.CompletedTask;
    }

    public async Task DispatchChangeAsync(string filePath, ISession session, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        try
        {
            if (extension == ".xaml")
            {
                var xaml = await File.ReadAllTextAsync(filePath, cancellationToken);
                await _xaml.ApplyAsync(filePath, xaml, session, cancellationToken);
            }
            else if (extension == ".cs")
            {
                var projectPath = FindProjectForFile(filePath);
                if (projectPath is not null)
                {
                    await _code.ApplyAsync(projectPath, new[] { filePath }, session, cancellationToken);
                }
            }
        }
        catch
        {
            // Silently ignore dispatch errors
        }
    }

    private void OnFileChanged(object? sender, FileChangedEventArgs e)
    {
        if (!_running || _disposed)
            return;

        foreach (var (sessionId, session) in _sessions)
        {
            _ = DispatchChangeAsync(e.Path, session);
        }
    }

    private string? FindProjectForFile(string filePath)
    {
        if (_projectGraph is null)
            return null;

        var directory = Path.GetDirectoryName(filePath);

        // Find project that contains this file
        foreach (var project in _projectGraph.Projects)
        {
            var projectDir = Path.GetDirectoryName(project.Path);
            if (directory is not null && projectDir is not null &&
                directory.StartsWith(projectDir, StringComparison.OrdinalIgnoreCase))
            {
                return project.Path;
            }
        }

        return null;
    }

    public object GetStatus()
    {
        var statusList = _statusBySession.Values.ToList();
        return new { sessions = statusList };
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;
        _running = false;
        _files.Changed -= OnFileChanged;
        await _files.DisposeAsync();
    }
}

public sealed class HotReloadSessionStatus
{
    public required string SessionId { get; set; }
    public DateTimeOffset? LastAppliedAt { get; set; }
    public required IReadOnlyList<string> LastAppliedFiles { get; set; }
    public required string SupportedKinds { get; set; }
}
