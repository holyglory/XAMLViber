namespace XAMLViber.Daemon.DebugAdapter;

/// <summary>
/// Registry of available debug engines. Engines are registered via factories at DI setup time.
/// For v0.1, netcoredbg is registered by default, and vsdbg is registered only when
/// a VsDbgEngineOptions with BinaryPath is explicitly provided.
/// </summary>
public sealed class DebugEngineRegistry
{
    private readonly Dictionary<string, Func<IDebugEngineOptions, IDebugEngine>> _factories = new(StringComparer.OrdinalIgnoreCase);

    public void Register(string name, Func<IDebugEngineOptions, IDebugEngine> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Engine name cannot be empty.", nameof(name));

        _factories[name] = factory;
    }

    public IDebugEngine Create(string name, IDebugEngineOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Engine name cannot be empty.", nameof(name));

        if (!_factories.TryGetValue(name, out var factory))
            throw new KeyNotFoundException($"Debug engine '{name}' is not registered. Available engines: {string.Join(", ", AvailableEngines)}");

        return factory(options);
    }

    public IReadOnlyList<string> AvailableEngines => _factories.Keys.ToList();
}

/// <summary>
/// Base class for engine-specific options passed to Create().
/// Concrete subclasses: NetCoreDbgEngineOptions, VsDbgEngineOptions.
/// </summary>
public abstract record IDebugEngineOptions;
