using XAMLViber.Abstractions;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Daemon.Internal.RemoteAdapters;

/// <summary>
/// Remote-forwarding IInputSimulator that calls tools via MCP client.
/// </summary>
public sealed class RemoteInputSimulator : IInputSimulator
{
    private readonly IMcpClient _client;

    public RemoteInputSimulator(IMcpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async Task ClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("click", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Click failed: {GetErrorMessage(result)}");
        }
    }

    public async Task DoubleClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("double_click", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Double click failed: {GetErrorMessage(result)}");
        }
    }

    public async Task RightClickAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("right_click", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Right click failed: {GetErrorMessage(result)}");
        }
    }

    public async Task TapAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("tap", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Tap failed: {GetErrorMessage(result)}");
        }
    }

    public Task LongPressAsync(string elementId, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        // M2 scope: tool not yet defined
        throw new NotSupportedException("LongPress tool not yet available in M2");
    }

    public Task SwipeAsync(string elementId, SwipeDirection direction, double distance, CancellationToken cancellationToken = default)
    {
        // M2 scope: tool not yet defined
        throw new NotSupportedException("Swipe tool not yet available in M2");
    }

    public Task ScrollAsync(string elementId, double deltaX, double deltaY, CancellationToken cancellationToken = default)
    {
        // M2 scope: tool not yet defined
        throw new NotSupportedException("Scroll tool not yet available in M2");
    }

    public async Task TypeTextAsync(string elementId, string text, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("type", new { elementId, text });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Type failed: {GetErrorMessage(result)}");
        }
    }

    public async Task SendKeyAsync(string elementId, string key, KeyModifiers modifiers = KeyModifiers.None, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("send_key", new { elementId, key, modifiers = (int)modifiers });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Send key failed: {GetErrorMessage(result)}");
        }
    }

    private static string GetErrorMessage(ToolResult result)
    {
        var textContent = result.Content.FirstOrDefault(c => c is TextToolContent) as TextToolContent;
        return textContent?.Text ?? "Unknown error";
    }
}
