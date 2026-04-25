using System.Text.Json;

namespace XAMLViber.Cli;

/// <summary>
/// Lightweight reader for token files written by the runtime.
/// Reads the same JSON shape { endpoint, token } without depending on Runtime.Core.
/// </summary>
public static class TokenFileReader
{
    public static (Uri Endpoint, string Token) Read(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Token file not found: {filePath}");

        var json = File.ReadAllText(filePath);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var endpointStr = root.GetProperty("endpoint").GetString()
            ?? throw new InvalidOperationException("Token file missing 'endpoint' property");

        var token = root.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Token file missing 'token' property");

        if (!Uri.TryCreate(endpointStr, UriKind.Absolute, out var endpoint))
            throw new InvalidOperationException($"Invalid endpoint URI in token file: {endpointStr}");

        return (endpoint, token);
    }
}
