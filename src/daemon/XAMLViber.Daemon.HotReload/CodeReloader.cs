using XAMLViber.Abstractions;

namespace XAMLViber.Daemon.HotReload;

/// <summary>
/// Produces metadata/IL/PDB deltas from Roslyn <c>EmitBaseline</c>/<c>EmitDifference</c>
/// and pushes them into the session's runtime.
/// </summary>
public sealed class CodeReloader
{
    private int _applicationCount;

    /// <summary>
    /// Applies code changes to a session's runtime via EnC (Edit and Continue).
    /// </summary>
    /// <remarks>
    /// DEFERRED: Full EnC implementation lands in a later phase after baseline establishment.
    /// For now, this returns without applying changes. The client (M3.P2) will request
    /// a clean build as a warmup, after which this component will have established the
    /// baseline from the build output assembly.
    /// </remarks>
    public async Task ApplyAsync(string projectPath, IReadOnlyList<string> changedFiles, ISession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        Interlocked.Increment(ref _applicationCount);

        if (changedFiles.Count == 0)
            return;

        await Task.CompletedTask;
    }
}
