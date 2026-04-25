using System.Text.Json;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Cli.Commands;

/// <summary>
/// Shared helper for CLI command handlers.
/// </summary>
public static class CommandHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static async Task<int> ExecuteToolAsync(
        string toolName,
        Dictionary<string, object?> args,
        string? outputFilePath = null,
        string? endpoint = null,
        string? token = null,
        string? tokenFile = null,
        bool isDaemonCommand = false)
    {
        try
        {
            Uri resolvedEndpoint;
            string resolvedToken;

            if (isDaemonCommand)
            {
                (resolvedEndpoint, resolvedToken) = ConnectionResolver.ResolveDaemon(endpoint);
            }
            else
            {
                (resolvedEndpoint, resolvedToken) = ConnectionResolver.ResolveM1(endpoint, token, tokenFile, null);
            }

            await using var daemonClient = new DaemonClient();
            await daemonClient.ConnectAsync(resolvedEndpoint, resolvedToken);
            await using var mcpClient = await daemonClient.OpenMcpAsync();

            var result = await mcpClient.CallToolAsync(new ToolCall(toolName, args));
            return await WriteResultAsync(result, outputFilePath);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> WriteResultAsync(ToolResult result, string? outputFilePath = null)
    {
        if (result.IsError)
        {
            foreach (var content in result.Content)
            {
                if (content is TextToolContent text)
                    await Console.Error.WriteLineAsync(text.Text);
            }
            return 1;
        }

        foreach (var content in result.Content)
        {
            switch (content)
            {
                case TextToolContent text:
                    Console.WriteLine(text.Text);
                    break;
                case JsonToolContent json:
                    var jsonString = JsonSerializer.Serialize(json.Value, JsonOptions);
                    Console.WriteLine(jsonString);
                    break;
                case ImageToolContent img:
                    var bytes = Convert.FromBase64String(img.Base64Data);
                    if (!string.IsNullOrEmpty(outputFilePath))
                    {
                        await File.WriteAllBytesAsync(outputFilePath, bytes);
                        Console.WriteLine($"Saved {bytes.Length} bytes to {outputFilePath}");
                    }
                    else
                    {
                        await Console.OpenStandardOutput().WriteAsync(bytes);
                    }
                    break;
            }
        }
        return 0;
    }
}
