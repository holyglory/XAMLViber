using System.Text.Json;
using XAMLViber.Daemon.HotReload;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Xaml;

public sealed class ApplyEditTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "path", "edits" };
    private static readonly string[] HotReloadExtensions = { ".xaml", ".cs", ".razor" };
    private static readonly string[] EditRequiredFields = { "start_line", "start_column", "end_line", "end_column", "new_text" };
    private static readonly string[] LineSeparators = { "\r\n", "\r", "\n" };

    private readonly Daemon.DaemonSolutionState _solutionState;
    private readonly HotReloadEngine _hotReloadEngine;

    public ApplyEditTool(Daemon.DaemonSolutionState solutionState, HotReloadEngine hotReloadEngine)
    {
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
        _hotReloadEngine = hotReloadEngine ?? throw new ArgumentNullException(nameof(hotReloadEngine));
    }

    public static ToolDefinition Definition => new(
        Name: "apply_edit",
        Description: "Apply text edits to a file within the open solution. Edits are applied in reverse order to preserve offsets.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["path"] = new ToolSchema("string", Description: "Path to the file to edit (must be within the solution directory)."),
                ["edits"] = new ToolSchema(
                    Type: "array",
                    Items: new ToolSchema(
                        Type: "object",
                        Properties: new Dictionary<string, ToolSchema>
                        {
                            ["start_line"] = new ToolSchema("integer", Description: "Zero-based line number where the edit starts."),
                            ["start_column"] = new ToolSchema("integer", Description: "Zero-based column number where the edit starts."),
                            ["end_line"] = new ToolSchema("integer", Description: "Zero-based line number where the edit ends."),
                            ["end_column"] = new ToolSchema("integer", Description: "Zero-based column number where the edit ends."),
                            ["new_text"] = new ToolSchema("string", Description: "The text to insert in place of the selected range.")
                        },
                        Required: EditRequiredFields),
                    Description: "Array of edits to apply.")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            if (_solutionState.SolutionPath is null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("No solution is currently open.") });
            }

            var path = ToolArgs.GetRequiredString(call.Arguments, "path");
            var solutionDir = Path.GetDirectoryName(_solutionState.SolutionPath)
                ?? throw new InvalidOperationException("Could not determine solution directory.");

            PathValidator.EnsureWithin(solutionDir, path);

            if (!File.Exists(path))
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"File not found: {path}") });
            }

            // Read the file
            var content = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var lines = content.Split(LineSeparators, StringSplitOptions.None).ToList();

            // Parse edits
            var edits = ParseEdits(call.Arguments);

            if (edits.Count == 0)
            {
                return new ToolResult(
                    IsError: false,
                    Content: new ToolContent[] {
                        new JsonToolContent(new { edits_applied = 0, new_length = content.Length, hot_reload_triggered = false })
                    });
            }

            // Apply edits in reverse order (from last to first) to preserve offsets
            var sortedEdits = edits.OrderByDescending(e => (e.StartLine, e.StartColumn)).ToList();

            foreach (var edit in sortedEdits)
            {
                lines = ApplyEdit(lines, edit);
            }

            var newContent = string.Join("\n", lines);
            var fullPath = Path.GetFullPath(path);
            var tmpPath = $"{fullPath}.tmp";

            // Write atomically
            await File.WriteAllTextAsync(tmpPath, newContent, cancellationToken).ConfigureAwait(false);
            File.Move(tmpPath, fullPath, overwrite: true);

            var newBytes = new System.Text.UTF8Encoding(false).GetByteCount(newContent);
            var extension = Path.GetExtension(fullPath).ToLowerInvariant();
            var hotReloadTriggered = HotReloadExtensions.Contains(extension);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] {
                    new JsonToolContent(new {
                        edits_applied = sortedEdits.Count,
                        new_length = newBytes,
                        hot_reload_triggered = hotReloadTriggered
                    })
                });
        }
        catch (InvalidOperationException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent(ex.Message) });
        }
        catch (ArgumentException ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Invalid argument: {ex.Message}") });
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new ToolContent[] { new TextToolContent($"Failed to apply edits: {ex.Message}") });
        }
    }

    private static List<(int StartLine, int StartColumn, int EndLine, int EndColumn, string NewText)> ParseEdits(object? args)
    {
        var result = new List<(int, int, int, int, string)>();

        if (args is not JsonElement je || je.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Arguments must be a JSON object.");
        }

        if (!je.TryGetProperty("edits", out var editsElement) || editsElement.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("Missing or invalid 'edits' array.");
        }

        foreach (var editElement in editsElement.EnumerateArray())
        {
            var startLine = editElement.GetProperty("start_line").GetInt32();
            var startColumn = editElement.GetProperty("start_column").GetInt32();
            var endLine = editElement.GetProperty("end_line").GetInt32();
            var endColumn = editElement.GetProperty("end_column").GetInt32();
            var newText = editElement.GetProperty("new_text").GetString()
                ?? throw new ArgumentException("new_text must be a string");

            result.Add((startLine, startColumn, endLine, endColumn, newText));
        }

        return result;
    }

    private static List<string> ApplyEdit(
        List<string> lines,
        (int StartLine, int StartColumn, int EndLine, int EndColumn, string NewText) edit)
    {
        var (startLine, startColumn, endLine, endColumn, newText) = edit;

        if (startLine < 0 || startLine >= lines.Count || endLine < 0 || endLine >= lines.Count)
        {
            throw new ArgumentException($"Edit line coordinates out of bounds: [{startLine}, {endLine}] in file with {lines.Count} lines.");
        }

        if (startLine == endLine)
        {
            // Single-line edit
            var line = lines[startLine];
            if (startColumn < 0 || startColumn > line.Length || endColumn < startColumn || endColumn > line.Length)
            {
                throw new ArgumentException($"Edit column coordinates out of bounds: [{startColumn}, {endColumn}] in line of length {line.Length}.");
            }

            var newLine = string.Concat(line.AsSpan(0, startColumn), newText, line.AsSpan(endColumn));
            lines[startLine] = newLine;
        }
        else
        {
            // Multi-line edit
            var startLineText = lines[startLine];
            var endLineText = lines[endLine];

            if (startColumn < 0 || startColumn > startLineText.Length)
            {
                throw new ArgumentException($"Start column {startColumn} out of bounds in start line of length {startLineText.Length}.");
            }

            if (endColumn < 0 || endColumn > endLineText.Length)
            {
                throw new ArgumentException($"End column {endColumn} out of bounds in end line of length {endLineText.Length}.");
            }

            // Build the replacement text
            var prefix = startLineText.AsSpan(0, startColumn);
            var suffix = endLineText.AsSpan(endColumn);
            var replacementLine = string.Concat(prefix, newText, suffix);

            // Remove lines between start and end (inclusive), then insert the replacement
            lines.RemoveRange(startLine, endLine - startLine + 1);
            lines.Insert(startLine, replacementLine);
        }

        return lines;
    }
}
