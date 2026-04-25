using System.Windows;
using System.Windows.Threading;

namespace XAMLViber.Runtime.Wpf.Tests;

/// <summary>
/// Helper to run WPF tests on an STA thread with a dispatcher.
/// </summary>
public static class WpfTestHost
{
    public static Task RunAsync(Func<Task> testFunc)
    {
        var tcs = new TaskCompletionSource<object?>();

        var thread = new Thread(() =>
        {
            try
            {
                // Ensure we have a dispatcher
                var dispatcher = Dispatcher.CurrentDispatcher;

                // Create a minimal application
                if (Application.Current == null)
                {
                    var app = new Application();
                }

                // Run the test
                dispatcher.InvokeAsync(async () =>
                {
                    try
                    {
                        await testFunc().ConfigureAwait(false);
                        tcs.SetResult(null);
                    }
                    catch (Exception ex)
                    {
                        tcs.SetException(ex);
                    }
                    finally
                    {
                        Dispatcher.CurrentDispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
                    }
                }, DispatcherPriority.Normal);

                Dispatcher.Run();
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        })
        {
            IsBackground = true
        };
        thread.TrySetApartmentState(ApartmentState.STA);

        thread.Start();
        return tcs.Task;
    }
}
