namespace XAMLViber.Abstractions;

/// <summary>
/// Platform-specific host abstraction that the runtime library uses to reach into the app.
/// Provides access to dispatcher, main window, application lifetime, and resource lookup.
/// </summary>
public interface IAppHost
{
    string PlatformName { get; }

    Task RunOnUiThreadAsync(Func<Task> action, CancellationToken cancellationToken = default);

    Task<T> RunOnUiThreadAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);

    object? GetMainWindow();

    object? GetResource(string key);
}
