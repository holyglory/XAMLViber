namespace XAMLViber.Daemon;

public sealed class DaemonOptions
{
    public Uri? BindEndpoint { get; set; }

    public string? NamedPipeName { get; set; }

    public string? TokenFilePath { get; set; }

    public bool EnableDebugAdapter { get; set; } = true;

    public string? NetCoreDbgPath { get; set; }

    public TimeSpan SessionIdleTimeout { get; set; } = TimeSpan.FromMinutes(60);
}
