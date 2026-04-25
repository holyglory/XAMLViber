using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Maui.Shared;

public sealed class MauiAppHost : IAppHost
{
    public string PlatformName => throw new NotImplementedException();

    public Task RunOnUiThreadAsync(Func<Task> action, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<T> RunOnUiThreadAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public object? GetMainWindow() => throw new NotImplementedException();

    public object? GetResource(string key) => throw new NotImplementedException();
}
