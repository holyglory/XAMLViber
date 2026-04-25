using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Daemon;
using XAMLViber.Mcp.Tools.Lifecycle;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;

namespace XAMLViber.Mcp.Tools.Tests.Lifecycle;

public sealed class ListDevicesToolTests
{
    [Fact]
    public async Task ListDevices_WithAvailableBridges_ReturnsList()
    {
        var mockBridge = new FakeMockDeviceBridge();
        var deviceRegistry = new DeviceRegistry(new[] { mockBridge });
        var tool = new ListDevicesTool(deviceRegistry);

        var call = new ToolCall("list_devices", new Dictionary<string, object?>());
        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Single(result.Content);
        Assert.IsType<JsonToolContent>(result.Content[0]);
    }
}

public sealed class FakeMockDeviceBridge : IDeviceBridge
{
    public DeviceKind SupportedKind => DeviceKind.DesktopWindows;

    public Task<IReadOnlyList<DeviceInfo>> ListDevicesAsync(CancellationToken cancellationToken = default)
    {
        var devices = new List<DeviceInfo>
        {
            new DeviceInfo(
                Id: "local",
                DisplayName: "Local Desktop",
                Kind: DeviceKind.DesktopWindows,
                Platform: "Windows",
                OsVersion: "10.0",
                IsEmulator: false,
                IsConnected: true)
        };
        return Task.FromResult<IReadOnlyList<DeviceInfo>>(devices.AsReadOnly());
    }

    public Task<DeviceInfo> StartEmulatorAsync(string profile, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task DeployAsync(string deviceId, DeployRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<int> ForwardPortAsync(string deviceId, int devicePort, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<string> InstallAsync(string deviceId, string packagePath, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
