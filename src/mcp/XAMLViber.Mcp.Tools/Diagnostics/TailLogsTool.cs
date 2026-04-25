using System.Globalization;
using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Diagnostics;

public sealed class TailLogsTool : IMcpTool
{
    private readonly IDiagnosticsCollector _collector;

    public TailLogsTool(IDiagnosticsCollector collector)
    {
        _collector = collector ?? throw new ArgumentNullException(nameof(collector));
    }

    public static ToolDefinition Definition => new(
        Name: "tail_logs",
        Description: "Stream recent diagnostic log entries, optionally filtered by severity and time.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["since"] = new ToolSchema("string", Description: "ISO 8601 timestamp; only logs after this time are returned (optional)."),
                ["severity_min"] = new ToolSchema("string", Description: "Minimum severity level: Trace, Debug, Info, Warning, Error, Critical (optional; defaults to Info)."),
                ["limit"] = new ToolSchema("integer", Description: "Maximum number of entries to return (optional; defaults to 500).")
            }));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var sinceStr = ToolArgs.GetOptionalString(call.Arguments, "since");
            var severityMinStr = ToolArgs.GetOptionalString(call.Arguments, "severity_min") ?? "Info";
            var limit = ToolArgs.GetOptionalInt(call.Arguments, "limit") ?? 500;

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

            if (!Enum.TryParse<DiagnosticSeverity>(severityMinStr, ignoreCase: true, out var severityMin))
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Invalid severity level: {severityMinStr}") });
            }

            var entries = await _collector.SnapshotAsync(since, cancellationToken).ConfigureAwait(false);

            var filtered = entries
                .Where(e => e.Severity >= severityMin)
                .OrderByDescending(e => e.Timestamp)
                .Take(limit)
                .ToList();

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new JsonToolContent(filtered) });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to retrieve logs: {ex.Message}") });
        }
    }
}
