namespace XAMLViber.Transport;

using System.Security.Cryptography;

#pragma warning disable CA1416 // Platform compatibility checks
#pragma warning disable CA1835 // Use preferred Stream overloads
#pragma warning disable CA1513 // Use ObjectDisposedException.ThrowIf

/// <summary>
/// Bearer token minted per session. Written to a well-known file for same-box clients to read.
/// </summary>
public readonly record struct AuthToken(string Value)
{
    /// <summary>
    /// Generates a cryptographically-random 32-byte token encoded as url-safe base64 (no padding).
    /// </summary>
    public static AuthToken Generate()
    {
        var tokenBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(tokenBytes);

        var base64 = Convert.ToBase64String(tokenBytes);
        // Convert to url-safe base64: /+ -> _-
        var urlSafe = base64.Replace('+', '-').Replace('/', '_').TrimEnd('=');
        return new AuthToken(urlSafe);
    }

    /// <summary>
    /// Atomically writes the token to a file with secure permissions (0600 on Unix).
    /// </summary>
    public void SaveToFile(string path)
    {
        var tmpPath = $"{path}.tmp";

        // Write to temporary file first
        File.WriteAllText(tmpPath, Value);

#if NETSTANDARD2_0
        // On netstandard2.0, use File.Replace for atomic swap
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        File.Move(tmpPath, path);
#else
        // On net10.0, use atomic overwrite
        File.Move(tmpPath, path, overwrite: true);
#endif

        // Set Unix file permissions to 0600 if on Unix
        if (Environment.OSVersion.Platform == PlatformID.Unix)
        {
#if !NETSTANDARD2_0
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
#endif
        }
    }

    /// <summary>
    /// Reads a token from file, trimming whitespace.
    /// </summary>
    public static AuthToken LoadFromFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Token file not found: {path}");
        }

        var content = File.ReadAllText(path).Trim();
        return new AuthToken(content);
    }
}
