using XAMLViber.Abstractions;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Daemon.Internal.RemoteAdapters;

/// <summary>
/// Remote-forwarding IScreenshotProvider that calls tools via MCP client.
/// </summary>
internal sealed class RemoteScreenshotProvider : IScreenshotProvider
{
    private readonly IMcpClient _client;

    public RemoteScreenshotProvider(IMcpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async Task<byte[]> CaptureWindowAsync(CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("screenshot", new { });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Screenshot failed: {GetErrorMessage(result)}");
        }

        return ExtractImageBytes(result.Content);
    }

    public async Task<byte[]> CaptureElementAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("screenshot", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Element screenshot failed: {GetErrorMessage(result)}");
        }

        return ExtractImageBytes(result.Content);
    }

    private static byte[] ExtractImageBytes(IReadOnlyList<ToolContent> content)
    {
        var imageContent = content.FirstOrDefault(c => c is ImageToolContent) as ImageToolContent
            ?? throw new InvalidOperationException("Expected image content from screenshot");

        try
        {
            return Convert.FromBase64String(imageContent.Base64Data);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("Invalid base64 encoding in screenshot response", ex);
        }
    }

    private static string GetErrorMessage(ToolResult result)
    {
        var textContent = result.Content.FirstOrDefault(c => c is TextToolContent) as TextToolContent;
        return textContent?.Text ?? "Unknown error";
    }
}
