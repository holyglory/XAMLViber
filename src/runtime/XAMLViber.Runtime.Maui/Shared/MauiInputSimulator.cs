using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Maui.Shared;

public sealed partial class MauiInputSimulator : IInputSimulator
{
    public MauiInputSimulator(IAppHost host) => throw new NotImplementedException();

    public Task ClickAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task DoubleClickAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task RightClickAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task TapAsync(string elementId, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task LongPressAsync(string elementId, TimeSpan duration, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task SwipeAsync(string elementId, SwipeDirection direction, double distance, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task ScrollAsync(string elementId, double deltaX, double deltaY, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task TypeTextAsync(string elementId, string text, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task SendKeyAsync(string elementId, string key, KeyModifiers modifiers = KeyModifiers.None, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    // Platform-specific partial method implementations live under Platforms/{Android,iOS,MacCatalyst,Windows}/.
    partial void InjectNativeTouch(string elementId, double x, double y);
}
