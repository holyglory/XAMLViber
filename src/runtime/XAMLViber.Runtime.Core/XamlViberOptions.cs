namespace XAMLViber.Runtime;

public sealed class XamlViberOptions
{
    public Uri? BindEndpoint { get; set; }

    public bool AllowRemoteBinding { get; set; }

    public string? TokenFilePath { get; set; }

    public bool EnableHotReload { get; set; } = true;

    public bool EnableScreenshots { get; set; } = true;

    public bool EnableInputSimulation { get; set; } = true;

    public TimeSpan StartupTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Validates the options. Throws InvalidOperationException if invalid.
    /// </summary>
    public void Validate()
    {
        if (BindEndpoint != null)
        {
            var host = BindEndpoint.Host;
            var isLocalhost = host == "localhost" || host == "127.0.0.1" || host == "::1";

            if (!isLocalhost && !AllowRemoteBinding)
            {
                throw new InvalidOperationException(
                    $"Remote binding to {host} is not allowed. Set AllowRemoteBinding=true to enable.");
            }
        }
    }
}
