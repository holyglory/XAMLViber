using Moq;
using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Daemon.HotReload;
using XAMLViber.Protocol.Dto;

namespace XAMLViber.Daemon.Tests.HotReload;

public sealed class CodeReloaderTests
{
    [Fact]
    public async Task ApplyAsync_No_Baseline_Logs_Diagnostic_No_Apply()
    {
        // Arrange
        var reloader = new CodeReloader();
        var mockHotReload = new Mock<IHotReloadClient>();
        var mockSession = new Mock<ISession>();
        var device = new DeviceInfo("test-device", "Test Device", DeviceKind.DesktopWindows, "Windows", "10.0", false, true);

        mockSession.Setup(s => s.HotReload).Returns(mockHotReload.Object);
        mockSession.Setup(s => s.Info).Returns(new SessionInfo(
            "test-session",
            "TestProject",
            "net10.0",
            device,
            SessionState.Running,
            DateTimeOffset.UtcNow
        ));

        var projectPath = "/path/to/project.csproj";
        var changedFiles = new[] { "/path/to/file.cs" };

        // Act
        await reloader.ApplyAsync(projectPath, changedFiles, mockSession.Object);

        // Assert - ApplyMetadataUpdateAsync should NOT be called
        mockHotReload.Verify(
            h => h.ApplyMetadataUpdateAsync(It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task ApplyAsync_Empty_Changed_Files_Returns_Early()
    {
        // Arrange
        var reloader = new CodeReloader();
        var mockHotReload = new Mock<IHotReloadClient>();
        var mockSession = new Mock<ISession>();
        var device = new DeviceInfo("test-device", "Test Device", DeviceKind.DesktopWindows, "Windows", "10.0", false, true);

        mockSession.Setup(s => s.HotReload).Returns(mockHotReload.Object);
        mockSession.Setup(s => s.Info).Returns(new SessionInfo(
            "test-session",
            "TestProject",
            "net10.0",
            device,
            SessionState.Running,
            DateTimeOffset.UtcNow
        ));

        // Act
        await reloader.ApplyAsync("/path/to/project.csproj", Array.Empty<string>(), mockSession.Object);

        // Assert
        mockHotReload.Verify(
            h => h.ApplyMetadataUpdateAsync(It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
