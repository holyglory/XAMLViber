using System.Collections.Concurrent;
using XAMLViber.Daemon.BuildHost;

namespace XAMLViber.Daemon;

/// <summary>
/// Registry of actively running processes (from run, attach, etc).
/// Lifecycle tools (run, stop, restart, attach) consult and update this.
/// </summary>
public sealed class RunningProcessRegistry
{
    private readonly ConcurrentDictionary<string, RunHandle> _handles = new();

    /// <summary>
    /// Register a running process handle keyed by session/run ID.
    /// </summary>
    public void Register(string key, RunHandle handle)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(handle);

        if (!_handles.TryAdd(key, handle))
        {
            throw new InvalidOperationException($"Process already registered with key: {key}");
        }
    }

    /// <summary>
    /// Try to get a running handle by key.
    /// </summary>
    public bool TryGet(string key, out RunHandle? handle)
    {
        return _handles.TryGetValue(key, out handle);
    }

    /// <summary>
    /// Remove a running handle from the registry (caller is responsible for cleanup).
    /// </summary>
    public bool TryRemove(string key, out RunHandle? handle)
    {
        return _handles.TryRemove(key, out handle);
    }

    /// <summary>
    /// List all active run keys.
    /// </summary>
    public IReadOnlyCollection<string> Keys => _handles.Keys.ToList().AsReadOnly();
}
