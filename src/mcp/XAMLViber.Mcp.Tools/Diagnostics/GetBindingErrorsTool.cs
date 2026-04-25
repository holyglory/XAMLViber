using XAMLViber.Abstractions;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Diagnostics;

public sealed class GetBindingErrorsTool : IMcpTool
{
    private readonly IDiagnosticsCollector _collector;

    public GetBindingErrorsTool(IDiagnosticsCollector collector)
    {
        _collector = collector ?? throw new ArgumentNullException(nameof(collector));
    }

    public static ToolDefinition Definition => new(
        Name: "get_binding_errors",
        Description: "Retrieve all recorded binding errors.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>()));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var errors = await _collector.GetBindingErrorsAsync(cancellationToken).ConfigureAwait(false);
            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(errors) });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to retrieve binding errors: {ex.Message}") });
        }
    }
}
