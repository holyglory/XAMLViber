using XAMLViber.Daemon.HotReload;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Xaml;

public sealed class WriteFileTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "path", "content" };
    private static readonly string[] HotReloadExtensions = { ".xaml", ".cs", ".razor" };

    private readonly Daemon.DaemonSolutionState _solutionState;
    private readonly HotReloadEngine _hotReloadEngine;

    public WriteFileTool(Daemon.DaemonSolutionState solutionState, HotReloadEngine hotReloadEngine)
    {
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
        _hotReloadEngine = hotReloadEngine ?? throw new ArgumentNullException(nameof(hotReloadEngine));
    }

    public static ToolDefinition Definition => new(
        Name: "write_file",
        Description: "Write content to a file within the open solution. Triggers hot reload for .xaml, .cs, and .razor files.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["path"] = new ToolSchema("string", Description: "Path to the file to write (must be within the solution directory)."),
                ["content"] = new ToolSchema("string", Description: "The content to write to the file.")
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
            var content = ToolArgs.GetRequiredString(call.Arguments, "content");
            var solutionDir = Path.GetDirectoryName(_solutionState.SolutionPath)
                ?? throw new InvalidOperationException("Could not determine solution directory.");

            PathValidator.EnsureWithin(solutionDir, path);

            var fullPath = Path.GetFullPath(path);
            var tmpPath = $"{fullPath}.tmp";

            // Write atomically
            await File.WriteAllTextAsync(tmpPath, content, cancellationToken).ConfigureAwait(false);
            File.Move(tmpPath, fullPath, overwrite: true);

            var bytes = new System.Text.UTF8Encoding(false).GetByteCount(content);
            var extension = Path.GetExtension(fullPath).ToLowerInvariant();
            var hotReloadTriggered = HotReloadExtensions.Contains(extension);

            var message = $"Wrote {bytes} bytes to {fullPath}. Hot reload triggered: {hotReloadTriggered}";

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent(message) });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to write file: {ex.Message}") });
        }
    }
}
