using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using XAMLViber.Abstractions;

#pragma warning disable CA1310, CA1822

namespace XAMLViber.Runtime.Wpf;

public sealed class WpfInputSimulator : IInputSimulator
{
    private readonly IAppHost _host;
    private readonly WpfVisualTreeInspector _inspector;

    public WpfInputSimulator(IAppHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _inspector = new WpfVisualTreeInspector(host);
    }

    public async Task ClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is Button btn)
            {
                btn.Focus();
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            else if (element is UIElement uie)
            {
                uie.Focus();
                var evt = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
                };
                uie.RaiseEvent(evt);

                var upEvt = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent
                };
                uie.RaiseEvent(upEvt);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task DoubleClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is UIElement uie)
            {
                uie.Focus();
                // Simulate double-click as two clicks in rapid succession
                var evt1 = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
                };
                uie.RaiseEvent(evt1);

                var evt2 = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                {
                    RoutedEvent = UIElement.PreviewMouseLeftButtonUpEvent
                };
                uie.RaiseEvent(evt2);

                uie.RaiseEvent(evt1);
                uie.RaiseEvent(evt2);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task RightClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is UIElement uie)
            {
                uie.Focus();
                var evt = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
                {
                    RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent
                };
                uie.RaiseEvent(evt);

                var upEvt = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
                {
                    RoutedEvent = UIElement.PreviewMouseRightButtonUpEvent
                };
                uie.RaiseEvent(upEvt);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task TapAsync(string elementId, CancellationToken cancellationToken = default)
    {
        // On desktop, tap is equivalent to click
        await ClickAsync(elementId, cancellationToken).ConfigureAwait(false);
    }

    public async Task LongPressAsync(string elementId, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is UIElement uie)
            {
                uie.Focus();
                Mouse.Capture(uie);
                await Task.Delay(duration, cancellationToken).ConfigureAwait(false);
                Mouse.Capture(null);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task SwipeAsync(string elementId, SwipeDirection direction, double distance, CancellationToken cancellationToken = default)
    {
        // Desktop fallback: raise scroll events
        await ScrollAsync(elementId,
            direction == SwipeDirection.Left ? distance : (direction == SwipeDirection.Right ? -distance : 0),
            direction == SwipeDirection.Up ? distance : (direction == SwipeDirection.Down ? -distance : 0),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task ScrollAsync(string elementId, double deltaX, double deltaY, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is UIElement uie)
            {
                uie.Focus();
                var evt = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, (int)deltaY * 120)
                {
                    RoutedEvent = UIElement.PreviewMouseWheelEvent
                };
                uie.RaiseEvent(evt);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task TypeTextAsync(string elementId, string text, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is TextBox tb)
            {
                tb.Focus();
                tb.Text += text;
            }
            else if (element is UIElement uie)
            {
                uie.Focus();
                foreach (var ch in text)
                {
                    var evt = new TextCompositionEventArgs(InputManager.Current.PrimaryKeyboardDevice, new TextComposition(InputManager.Current, uie, ch.ToString()))
                    {
                        RoutedEvent = UIElement.PreviewTextInputEvent
                    };
                    uie.RaiseEvent(evt);
                }
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task SendKeyAsync(string elementId, string key, KeyModifiers modifiers = KeyModifiers.None, CancellationToken cancellationToken = default)
    {
        await _host.RunOnUiThreadAsync(async () =>
        {
            var element = await FindElementAsync(elementId).ConfigureAwait(false);
            if (element is UIElement uie)
            {
                uie.Focus();

                var keyCode = KeyInterop.VirtualKeyFromKey(ParseKey(key));
                var keyState = new System.Windows.Input.KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(uie), Environment.TickCount, (Key)ParseKey(key))
                {
                    RoutedEvent = UIElement.PreviewKeyDownEvent
                };
                uie.RaiseEvent(keyState);

                var keyUpState = new System.Windows.Input.KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(uie), Environment.TickCount, (Key)ParseKey(key))
                {
                    RoutedEvent = UIElement.PreviewKeyUpEvent
                };
                uie.RaiseEvent(keyUpState);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    private Key ParseKey(string keyName)
    {
        return keyName.ToLowerInvariant() switch
        {
            "return" or "enter" => Key.Return,
            "escape" or "esc" => Key.Escape,
            "tab" => Key.Tab,
            "space" => Key.Space,
            "backspace" => Key.Back,
            "delete" => Key.Delete,
            "left" => Key.Left,
            "right" => Key.Right,
            "up" => Key.Up,
            "down" => Key.Down,
            "home" => Key.Home,
            "end" => Key.End,
            "pageup" => Key.PageUp,
            "pagedown" => Key.PageDown,
            _ => Key.A
        };
    }

    private async Task<DependencyObject?> FindElementAsync(string elementId)
    {
        var root = _host.GetMainWindow() as DependencyObject;
        if (root == null) return null;

        return FindElementByIdRecursive(root, elementId);
    }

    private DependencyObject? FindElementByIdRecursive(DependencyObject root, string elementId)
    {
        // Since we don't have access to the internal ID map from the inspector,
        // we'll search by name as a fallback for now
        if (root is FrameworkElement fe && fe.Name == elementId)
        {
            return root;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < childCount; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            var result = FindElementByIdRecursive(child, elementId);
            if (result != null) return result;
        }

        return null;
    }
}
