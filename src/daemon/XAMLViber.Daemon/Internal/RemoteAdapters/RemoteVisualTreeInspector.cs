using System.Text.Json;
using XAMLViber.Abstractions;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Daemon.Internal.RemoteAdapters;

/// <summary>
/// Remote-forwarding IVisualTreeInspector that calls tools via MCP client.
/// </summary>
internal sealed class RemoteVisualTreeInspector : IVisualTreeInspector
{
    private readonly IMcpClient _client;

    public RemoteVisualTreeInspector(IMcpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async Task<VisualTreeNode> GetRootAsync(CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("get_visual_tree", new { });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Failed to get visual tree: {GetErrorMessage(result)}");
        }

        return ParseVisualTreeNode(result.Content);
    }

    public async Task<VisualTreeNode?> GetElementAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("get_element", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Failed to get element: {GetErrorMessage(result)}");
        }

        return ParseVisualTreeNode(result.Content);
    }

    public async Task<IReadOnlyList<VisualTreeNode>> QueryAsync(string selector, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("query_xaml", new { selector });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Failed to query elements: {GetErrorMessage(result)}");
        }

        return ParseVisualTreeNodeList(result.Content);
    }

    public async Task<IReadOnlyList<ElementProperty>> GetPropertiesAsync(string elementId, CancellationToken cancellationToken = default)
    {
        var call = new ToolCall("get_properties", new { elementId });
        var result = await _client.CallToolAsync(call, cancellationToken).ConfigureAwait(false);

        if (result.IsError)
        {
            throw new InvalidOperationException($"Failed to get properties: {GetErrorMessage(result)}");
        }

        return ParseElementProperties(result.Content);
    }

    public async Task SetPropertyAsync(string elementId, string propertyName, string? value, CancellationToken cancellationToken = default)
    {
        // M2 scope: remote property set not yet wired
        throw new NotSupportedException("Remote property set not yet implemented in M2");
    }

    private static VisualTreeNode ParseVisualTreeNode(IReadOnlyList<ToolContent> content)
    {
        var jsonContent = content.FirstOrDefault(c => c is JsonToolContent) as JsonToolContent
            ?? throw new InvalidOperationException("Expected JSON response from get_visual_tree");

        var doc = ((JsonElement)jsonContent.Value).Deserialize<VisualTreeNode>()
            ?? throw new InvalidOperationException("Failed to deserialize VisualTreeNode");

        return doc;
    }

    private static VisualTreeNode[] ParseVisualTreeNodeList(IReadOnlyList<ToolContent> content)
    {
        var jsonContent = content.FirstOrDefault(c => c is JsonToolContent) as JsonToolContent
            ?? throw new InvalidOperationException("Expected JSON response from query_xaml");

        return ((JsonElement)jsonContent.Value).Deserialize<VisualTreeNode[]>()
            ?? Array.Empty<VisualTreeNode>();
    }

    private static ElementProperty[] ParseElementProperties(IReadOnlyList<ToolContent> content)
    {
        var jsonContent = content.FirstOrDefault(c => c is JsonToolContent) as JsonToolContent
            ?? throw new InvalidOperationException("Expected JSON response from get_properties");

        return ((JsonElement)jsonContent.Value).Deserialize<ElementProperty[]>()
            ?? Array.Empty<ElementProperty>();
    }

    private static string GetErrorMessage(ToolResult result)
    {
        var textContent = result.Content.FirstOrDefault(c => c is TextToolContent) as TextToolContent;
        return textContent?.Text ?? "Unknown error";
    }
}
