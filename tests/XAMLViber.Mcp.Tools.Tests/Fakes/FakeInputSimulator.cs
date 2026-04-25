using XAMLViber.Abstractions;

namespace XAMLViber.Mcp.Tools.Tests.Fakes;

public sealed class FakeInputSimulator : IInputSimulator
{
    public List<(string Action, string ElementId)> ActionLog { get; } = new();

    public Func<string, CancellationToken, Task>? OnClick { get; set; }
    public Func<string, CancellationToken, Task>? OnDoubleClick { get; set; }
    public Func<string, CancellationToken, Task>? OnRightClick { get; set; }
    public Func<string, CancellationToken, Task>? OnTypeText { get; set; }
    public Func<string, string, KeyModifiers, CancellationToken, Task>? OnSendKey { get; set; }

    public Task ClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        ActionLog.Add(("click", elementId));

        if (OnClick != null)
            return OnClick(elementId, cancellationToken);

        return Task.CompletedTask;
    }

    public Task DoubleClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        ActionLog.Add(("double_click", elementId));

        if (OnDoubleClick != null)
            return OnDoubleClick(elementId, cancellationToken);

        return Task.CompletedTask;
    }

    public Task RightClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        ActionLog.Add(("right_click", elementId));

        if (OnRightClick != null)
            return OnRightClick(elementId, cancellationToken);

        return Task.CompletedTask;
    }

    public Task TapAsync(string elementId, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task LongPressAsync(string elementId, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task SwipeAsync(string elementId, SwipeDirection direction, double distance, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task ScrollAsync(string elementId, double deltaX, double deltaY, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task TypeTextAsync(string elementId, string text, CancellationToken cancellationToken = default)
    {
        ActionLog.Add(("type_text", elementId));

        if (OnTypeText != null)
            return OnTypeText(elementId, cancellationToken);

        return Task.CompletedTask;
    }

    public Task SendKeyAsync(string elementId, string key, KeyModifiers modifiers = KeyModifiers.None, CancellationToken cancellationToken = default)
    {
        ActionLog.Add(("send_key", elementId));

        if (OnSendKey != null)
            return OnSendKey(elementId, key, modifiers, cancellationToken);

        return Task.CompletedTask;
    }
}
