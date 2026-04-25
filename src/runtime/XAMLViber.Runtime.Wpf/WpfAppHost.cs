using System.Windows;
using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Wpf;

public sealed class WpfAppHost : IAppHost
{
    public string PlatformName => "WPF";

    public Task RunOnUiThreadAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        if (Application.Current?.Dispatcher == null)
        {
            return action();
        }

        var tcs = new TaskCompletionSource<object?>();
        Application.Current.Dispatcher.InvokeAsync(
            async () =>
            {
                try
                {
                    await action().ConfigureAwait(false);
                    tcs.SetResult(null);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });

        return tcs.Task;
    }

    public Task<T> RunOnUiThreadAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
    {
        if (Application.Current?.Dispatcher == null)
        {
            return action();
        }

        var tcs = new TaskCompletionSource<T>();
        Application.Current.Dispatcher.InvokeAsync(
            async () =>
            {
                try
                {
                    var result = await action().ConfigureAwait(false);
                    tcs.SetResult(result);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });

        return tcs.Task;
    }

    public object? GetMainWindow() => Application.Current?.MainWindow;

    public object? GetResource(string key)
    {
        if (Application.Current == null)
        {
            return null;
        }

        return Application.Current.TryFindResource(key);
    }
}
