using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Xaml;

public sealed class ReadFileTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "path" };
    private readonly Daemon.DaemonSolutionState _solutionState;

    public ReadFileTool(Daemon.DaemonSolutionState solutionState)
    {
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "read_file",
        Description: "Read the contents of a file within the open solution.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["path"] = new ToolSchema("string", Description: "Path to the file to read (must be within the solution directory).")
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

            var content = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);

            return new ToolResult(
                IsError: false,
                Content: new ToolContent[] { new TextToolContent(content) });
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
                Content: new ToolContent[] { new TextToolContent($"Failed to read file: {ex.Message}") });
        }
    }
}
