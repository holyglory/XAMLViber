using XAMLViber.Abstractions;

namespace XAMLViber.Daemon.HotReload;

/// <summary>
/// Applies XAML changes to running sessions via hot reload.
/// </summary>
public sealed class XamlReloader
{
    private int _applicationCount;

    /// <summary>
    /// Applies an updated XAML document to a session's runtime.
    /// </summary>
    public async Task ApplyAsync(string documentUri, string xaml, ISession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        Interlocked.Increment(ref _applicationCount);

        try
        {
            await session.HotReload.ApplyXamlAsync(documentUri, xaml, cancellationToken);
        }
        catch (NotSupportedException)
        {
            // Session's runtime may not yet support XAML hot reload. This is not fatal.
        }
    }
}
