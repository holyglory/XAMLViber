using XAMLViber.Transport.Mcp;

namespace XAMLViber.Cli;

/// <summary>
/// Establishes a connection to a running app's MCP server (M1: direct connection).
/// Resolves endpoint and token via command-line options or TokenFile.
/// </summary>
public sealed class DaemonClient : IAsyncDisposable
{
    private Uri? _endpoint;
    private string? _token;
    private McpClient? _mcpClient;

    /// <summary>
    /// Resolves connection parameters from global options or TokenFile discovery.
    /// </summary>
    public static (Uri Endpoint, string Token) ResolveConnection(string? endpointStr, string? tokenStr, string? tokenFilePath)
    {
        // Precedence:
        // 1. --endpoint + --token (if both provided)
        // 2. --token-file <path> (read from JSON)
        // 3. Default: TokenFile.GetDefaultPath() and pick the most recent session-*.json

        if (!string.IsNullOrEmpty(endpointStr) && !string.IsNullOrEmpty(tokenStr))
        {
            // Case 1: explicit endpoint + token
            if (!Uri.TryCreate(endpointStr, UriKind.Absolute, out var endpoint))
            {
                throw new InvalidOperationException($"Invalid endpoint URI: {endpointStr}");
            }
            return (endpoint, tokenStr);
        }

        if (!string.IsNullOrEmpty(tokenFilePath))
        {
            // Case 2: explicit token file path
            if (!File.Exists(tokenFilePath))
            {
                throw new FileNotFoundException($"Token file not found: {tokenFilePath}");
            }
            return TokenFileReader.Read(tokenFilePath);
        }

        // Case 3: default discovery
        var defaultDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "XAMLViber"
        );

        if (!Directory.Exists(defaultDir))
        {
            throw new InvalidOperationException(
                "No XAMLViber session found. Pass --endpoint and --token, " +
                "or --token-file <path>, or start the target app first."
            );
        }

        var sessionFiles = Directory.GetFiles(defaultDir, "session-*.json")
            .OrderByDescending(f => new FileInfo(f).LastWriteTimeUtc)
            .ToList();

        if (sessionFiles.Count == 0)
        {
            throw new InvalidOperationException(
                "No XAMLViber session found. Pass --endpoint and --token, " +
                "or --token-file <path>, or start the target app first."
            );
        }

        if (sessionFiles.Count > 1)
        {
            throw new InvalidOperationException(
                $"Multiple XAMLViber sessions found. " +
                $"Use --token-file to specify which one, or --endpoint/--token to override."
            );
        }

        return TokenFileReader.Read(sessionFiles[0]);
    }

    public async Task ConnectAsync(Uri endpoint, string token, CancellationToken cancellationToken = default)
    {
        _endpoint = endpoint;
        _token = token;
        await Task.CompletedTask.ConfigureAwait(false);
    }

    public async Task<McpClient> OpenMcpAsync(CancellationToken cancellationToken = default)
    {
        if (_endpoint == null || _token == null)
        {
            throw new InvalidOperationException("Not connected. Call ConnectAsync first.");
        }

        var client = new McpClient(_endpoint, _token);
        await client.ConnectAsync(_endpoint, cancellationToken).ConfigureAwait(false);
        _mcpClient = client;
        return client;
    }

    public async ValueTask DisposeAsync()
    {
        if (_mcpClient != null)
        {
            await _mcpClient.DisposeAsync().ConfigureAwait(false);
        }
    }
}
