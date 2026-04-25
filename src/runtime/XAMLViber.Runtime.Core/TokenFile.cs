using System.Text.Json;

#pragma warning disable CA1510 // Use 'ArgumentNullException.ThrowIfNull' instead -- available only in net5.0+
#pragma warning disable CA1416 // Validate platform compatibility -- SetUnixFileMode guarded with #if

namespace XAMLViber.Runtime;

/// <summary>
/// Writes the per-process endpoint + auth token to a well-known file so local clients
/// can discover the running app without an explicit handshake.
/// </summary>
public static class TokenFile
{
    public static string GetDefaultPath()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#if NETSTANDARD2_0
        return Path.Combine(appDataPath, "XAMLViber", $"session-{System.Diagnostics.Process.GetCurrentProcess().Id}.json");
#else
        return Path.Combine(appDataPath, "XAMLViber", $"session-{Environment.ProcessId}.json");
#endif
    }

    public static void Write(string path, Uri endpoint, string token)
    {
#if !NETSTANDARD2_0
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(token);
#else
        if (path == null) throw new ArgumentNullException(nameof(path));
        if (endpoint == null) throw new ArgumentNullException(nameof(endpoint));
        if (token == null) throw new ArgumentNullException(nameof(token));
#endif

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tmpPath = $"{path}.tmp";
        var data = new { endpoint = endpoint.ToString(), token };
        var json = JsonSerializer.Serialize(data);

        File.WriteAllText(tmpPath, json);

#if NETSTANDARD2_0
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        File.Move(tmpPath, path);
#else
        File.Move(tmpPath, path, overwrite: true);
#endif

        // Set Unix file permissions to 0600 if on Unix
        if (Environment.OSVersion.Platform == PlatformID.Unix)
        {
#if !NETSTANDARD2_0 && NET5_0_OR_GREATER
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
#endif
        }
    }

    public static (Uri Endpoint, string Token) Read(string path)
    {
#if !NETSTANDARD2_0
        ArgumentNullException.ThrowIfNull(path);
#else
        if (path == null) throw new ArgumentNullException(nameof(path));
#endif
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Token file not found: {path}");
        }

        var json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var endpointStr = root.GetProperty("endpoint").GetString();
        var token = root.GetProperty("token").GetString();

        if (string.IsNullOrEmpty(endpointStr) || string.IsNullOrEmpty(token))
        {
            throw new FormatException("Token file is missing required fields.");
        }

        var endpoint = new Uri(endpointStr!);
        return (endpoint, token!);
    }
}
