using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XAMLViber.Abstractions;

namespace XAMLViber.Runtime.Diagnostics;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXAMLViberDiagnostics(this IServiceCollection services)
    {
        services.AddSingleton<DiagnosticsCollector>();
        services.AddSingleton<IDiagnosticsCollector>(sp => sp.GetRequiredService<DiagnosticsCollector>());
        services.AddSingleton<ExceptionListener>();
        services.AddSingleton<BindingErrorListener>();
        services.AddSingleton<LoggerSink>();
        services.AddSingleton<ILoggerProvider>(sp => sp.GetRequiredService<LoggerSink>());
        return services;
    }
}
