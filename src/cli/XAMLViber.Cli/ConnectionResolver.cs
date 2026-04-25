namespace XAMLViber.Cli;

/// <summary>
/// Resolves MCP connections for M1 direct-connect and M2 daemon-facade modes.
/// </summary>
public static class ConnectionResolver
{
    /// <summary>
    /// Resolve for M1 commands (screenshot, click, type, tree, element).
    /// Uses direct connection to runtime (not daemon facade).
    /// </summary>
    public static (Uri Endpoint, string Token) ResolveRuntime()
    {
        return DiscoverSession();
    }

    /// <summary>
    /// Resolve for M1 commands (screenshot, click, type, tree, element).
    /// Precedence: facade (if daemon available) > explicit endpoint/token > discovery.
    /// </summary>
    public static (Uri Endpoint, string Token) ResolveM1(
        string? explicitEndpoint,
        string? explicitToken,
        string? tokenFilePath,
        string? daemonEndpoint)
    {
        // Case 1: explicit endpoint + token supplied
        if (!string.IsNullOrEmpty(explicitEndpoint) && !string.IsNullOrEmpty(explicitToken))
        {
            if (!Uri.TryCreate(explicitEndpoint, UriKind.Absolute, out var endpoint))
                throw new InvalidOperationException($"Invalid endpoint URI: {explicitEndpoint}");
            return (endpoint, explicitToken);
        }

        // Case 2: try to use daemon facade if available
        var daemonTokenPath = TryFindFacadeTokenFile();
        if (daemonTokenPath != null && string.IsNullOrEmpty(tokenFilePath))
        {
            try
            {
                return TokenFileReader.Read(daemonTokenPath);
            }
            catch
            {
                // Fall through to direct connection
            }
        }

        // Case 3: explicit token file path
        if (!string.IsNullOrEmpty(tokenFilePath))
        {
            if (!File.Exists(tokenFilePath))
                throw new FileNotFoundException($"Token file not found: {tokenFilePath}");
            return TokenFileReader.Read(tokenFilePath);
        }

        // Case 4: default discovery (session-*.json)
        return DiscoverSession();
    }

    /// <summary>
    /// Resolve for M2 daemon commands (open, run, stop, attach, devices, projects, graph, diagnostics).
    /// Requires daemon to be running.
    /// </summary>
    public static (Uri Endpoint, string Token) ResolveDaemon(string? daemonEndpointOverride)
    {
        // Case 1: explicit daemon endpoint supplied
        if (!string.IsNullOrEmpty(daemonEndpointOverride))
        {
            // Parse as a connection string if it looks like "endpoint|token"
            var parts = daemonEndpointOverride.Split('|');
            if (parts.Length == 2 && Uri.TryCreate(parts[0], UriKind.Absolute, out var endpoint))
            {
                return (endpoint, parts[1]);
            }
            if (Uri.TryCreate(daemonEndpointOverride, UriKind.Absolute, out var singleEndpoint))
            {
                throw new InvalidOperationException(
                    "Daemon endpoint provided without token. Use 'endpoint|token' format or run 'xvib daemon start'.");
            }
        }

        // Case 2: discover facade-*.json token file
        var facadeTokenPath = TryFindFacadeTokenFile();
        if (facadeTokenPath != null)
        {
            try
            {
                return TokenFileReader.Read(facadeTokenPath);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to read daemon token file {facadeTokenPath}: {ex.Message}");
            }
        }

        // Case 3: no daemon running
        throw new InvalidOperationException(
            "Daemon not running. Start it with: xvib daemon start");
    }

    /// <summary>
    /// Find the most recent facade-*.json token file (daemon-written).
    /// </summary>
    private static string? TryFindFacadeTokenFile()
    {
        var defaultDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "XAMLViber"
        );

        if (!Directory.Exists(defaultDir))
            return null;

        var facadeFiles = Directory.GetFiles(defaultDir, "facade-*.json")
            .OrderByDescending(f => new FileInfo(f).LastWriteTimeUtc)
            .ToList();

        return facadeFiles.FirstOrDefault();
    }

    /// <summary>
    /// Discover a session token file (session-*.json).
    /// </summary>
    private static (Uri Endpoint, string Token) DiscoverSession()
    {
        var defaultDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "XAMLViber"
        );

        if (!Directory.Exists(defaultDir))
        {
            throw new InvalidOperationException(
                "No XAMLViber session found. Pass --endpoint and --token, " +
                "or --token-file <path>, or start the target app first.");
        }

        var sessionFiles = Directory.GetFiles(defaultDir, "session-*.json")
            .OrderByDescending(f => new FileInfo(f).LastWriteTimeUtc)
            .ToList();

        if (sessionFiles.Count == 0)
        {
            throw new InvalidOperationException(
                "No XAMLViber session found. Pass --endpoint and --token, " +
                "or --token-file <path>, or start the target app first.");
        }

        if (sessionFiles.Count > 1)
        {
            throw new InvalidOperationException(
                $"Multiple XAMLViber sessions found ({sessionFiles.Count}). " +
                $"Use --token-file to specify which one, or --endpoint/--token to override.");
        }

        return TokenFileReader.Read(sessionFiles[0]);
    }
}
