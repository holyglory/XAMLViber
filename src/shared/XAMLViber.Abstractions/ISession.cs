using XAMLViber.Protocol.Dto;

namespace XAMLViber.Abstractions;

/// <summary>
/// A live connection from the daemon to one running debuggee.
/// </summary>
public interface ISession : IAsyncDisposable
{
    SessionInfo Info { get; }

    IVisualTreeInspector VisualTree { get; }

    IInputSimulator Input { get; }

    IXamlSource Xaml { get; }

    IScreenshotProvider Screenshots { get; }

    IDiagnosticsCollector Diagnostics { get; }

    IHotReloadClient HotReload { get; }

    event EventHandler<SessionStateChangedEventArgs>? StateChanged;
}

public sealed class SessionStateChangedEventArgs : EventArgs
{
    public required SessionState Previous { get; init; }
    public required SessionState Current { get; init; }
}
