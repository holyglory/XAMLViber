namespace XAMLViber.Devices.Android;

public sealed class AndroidEmulatorManager
{
    public AndroidEmulatorManager(string? emulatorExecutablePath = null) => throw new NotImplementedException();

    public Task<IReadOnlyList<string>> ListAvdsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task<string> StartAsync(string avdName, CancellationToken cancellationToken = default) => throw new NotImplementedException();

    public Task StopAsync(string deviceSerial, CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
