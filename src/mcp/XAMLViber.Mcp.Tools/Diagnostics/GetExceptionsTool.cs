using System.Globalization;
using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Diagnostics;

public sealed class GetExceptionsTool : IMcpTool
{
    private readonly IDiagnosticsCollector _collector;

    public GetExceptionsTool(IDiagnosticsCollector collector)
    {
        _collector = collector ?? throw new ArgumentNullException(nameof(collector));
    }

    public static ToolDefinition Definition => new(
        Name: "get_exceptions",
        Description: "Retrieve recorded exceptions from the runtime.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["since"] = new ToolSchema("string", Description: "ISO 8601 timestamp; only exceptions after this time are returned (optional)."),
                ["first_chance"] = new ToolSchema("boolean", Description: "If true, include first-chance exceptions; if false (default), only unhandled exceptions.")
            }));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var sinceStr = ToolArgs.GetOptionalString(call.Arguments, "since");
            var firstChance = ToolArgs.GetOptionalBool(call.Arguments, "first_chance") ?? false;

            DateTimeOffset? since = null;
            if (!string.IsNullOrEmpty(sinceStr))
            {
                if (DateTimeOffset.TryParse(sinceStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
                {
                    since = parsed;
                }
                else
                {
                    return new ToolResult(
                        IsError: true,
                        Content: new ToolContent[] { new TextToolContent($"Invalid ISO 8601 timestamp: {sinceStr}") });
                }
            }

            var entries = await _collector.SnapshotAsync(since, cancellationToken).ConfigureAwait(false);

            var exceptions = entries
                .Where(e => e.Category == "Exception" && (firstChance || e.Severity == DiagnosticSeverity.Critical))
                .OrderByDescending(e => e.Timestamp)
                .ToList();

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(exceptions) });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to retrieve exceptions: {ex.Message}") });
        }
    }
}
