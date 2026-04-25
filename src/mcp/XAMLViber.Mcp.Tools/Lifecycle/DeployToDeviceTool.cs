using XAMLViber.Abstractions;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Internal;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Lifecycle;

public sealed class DeployToDeviceTool : IMcpTool
{
    private static readonly string[] RequiredArgs = { "project_path", "device_id" };
    private readonly DeviceRegistry _deviceRegistry;
    private readonly DaemonSolutionState _solutionState;

    public DeployToDeviceTool(DeviceRegistry deviceRegistry, DaemonSolutionState solutionState)
    {
        _deviceRegistry = deviceRegistry ?? throw new ArgumentNullException(nameof(deviceRegistry));
        _solutionState = solutionState ?? throw new ArgumentNullException(nameof(solutionState));
    }

    public static ToolDefinition Definition => new(
        Name: "deploy_to_device",
        Description: "Deploy a project to a target device. Desktop deployment will fail in M2; Android/iOS come in M5/M6.",
        InputSchema: new ToolSchema(
            Type: "object",
            Properties: new Dictionary<string, ToolSchema>
            {
                ["project_path"] = new ToolSchema("string", Description: "Project path to deploy."),
                ["device_id"] = new ToolSchema("string", Description: "Target device ID."),
                ["configuration"] = new ToolSchema("string", Description: "Build configuration (default: 'Debug').")
            },
            Required: RequiredArgs));

    public async Task<ToolResult> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        try
        {
            var projectPath = ToolArgs.GetRequiredString(call.Arguments, "project_path");
            var deviceId = ToolArgs.GetRequiredString(call.Arguments, "device_id");
            var configuration = ToolArgs.GetOptionalString(call.Arguments, "configuration") ?? "Debug";

            if (_solutionState.Graph == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("No solution opened. Call open_solution first.") });
            }

            var project = _solutionState.Graph.Projects.FirstOrDefault(p => p.Path == projectPath);
            if (project == null)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Project not found: {projectPath}") });
            }

            // Get the bridge for this device kind
            IDeviceBridge bridge;
            try
            {
                // For now, assume local desktop device. In M5/M6 we'd query the device registry.
                bridge = _deviceRegistry.GetBridge(DeviceKind.DesktopWindows);
            }
            catch (KeyNotFoundException)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"No bridge available for device: {deviceId}") });
            }

            // The Desktop bridge doesn't support deployment in M2
            try
            {
                // Placeholder: deployment not yet implemented for desktop
                await Task.CompletedTask.ConfigureAwait(false);
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent("Desktop device deployment not supported in M2. Available in M5 (Android) and M6 (iOS).") });
            }
            catch (NotSupportedException ex)
            {
                return new ToolResult(
                    IsError: true,
                    Content: new ToolContent[] { new TextToolContent($"Deployment not supported: {ex.Message}") });
            }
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
                Content: new ToolContent[] { new TextToolContent($"Failed to deploy: {ex.Message}") });
        }
    }
}
