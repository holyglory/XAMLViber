namespace XAMLViber.Abstractions;

/// <summary>
/// Synthesizes mouse/touch/keyboard events against elements in the running app.
/// </summary>
public interface IInputSimulator
{
    Task ClickAsync(string elementId, CancellationToken cancellationToken = default);

    Task DoubleClickAsync(string elementId, CancellationToken cancellationToken = default);

    Task RightClickAsync(string elementId, CancellationToken cancellationToken = default);

    Task TapAsync(string elementId, CancellationToken cancellationToken = default);

    Task LongPressAsync(string elementId, TimeSpan duration, CancellationToken cancellationToken = default);

    Task SwipeAsync(string elementId, SwipeDirection direction, double distance, CancellationToken cancellationToken = default);

    Task ScrollAsync(string elementId, double deltaX, double deltaY, CancellationToken cancellationToken = default);

    Task TypeTextAsync(string elementId, string text, CancellationToken cancellationToken = default);

    Task SendKeyAsync(string elementId, string key, KeyModifiers modifiers = KeyModifiers.None, CancellationToken cancellationToken = default);
}

public enum SwipeDirection { Up, Down, Left, Right }

[Flags]
public enum KeyModifiers
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
    Meta = 8,
}
