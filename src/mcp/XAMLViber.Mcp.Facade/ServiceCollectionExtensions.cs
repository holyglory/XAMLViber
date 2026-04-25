using Microsoft.Extensions.DependencyInjection;

namespace XAMLViber.Mcp.Facade;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXAMLViberMcpFacade(this IServiceCollection services, Action<FacadeOptions>? configure = null)
    {
        services.Configure(configure ?? (_ => { }));
        services.AddSingleton<ToolForwarder>();
        services.AddSingleton<SessionRouter>();
        services.AddSingleton<McpFacadeServer>();
        return services;
    }
}
