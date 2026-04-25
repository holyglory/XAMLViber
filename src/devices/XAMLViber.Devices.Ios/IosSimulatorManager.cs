namespace XAMLViber.Devices.Ios;

public sealed class IosSimulatorManager
{
    public Task<IReadOnlyList<SimulatorDevice>> ListAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<string> BootAsync(string udid, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task ShutdownAsync(string udid, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task InstallAsync(string udid, string appBundlePath, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}

public sealed record SimulatorDevice(string Udid, string Name, string Runtime, string State);
