namespace XAMLViber.Mcp.Facade;

public sealed class FacadeOptions
{
    public Uri? BindEndpoint { get; set; }

    public string? TokenFilePath { get; set; }

    public bool RequireAuth { get; set; } = true;

    public TimeSpan ToolCallTimeout { get; set; } = TimeSpan.FromMinutes(5);
}
