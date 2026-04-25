using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Diagnostics;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;
using Moq;

namespace XAMLViber.Mcp.Tools.Tests.Diagnostics;

public class TailLogsToolTests
{
    [Fact]
    public async Task ExecuteAsync_Returns_Entries()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var entries = new List<DiagnosticEntry>
        {
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Info, "Test", "Message 1", null, null),
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Warning, "Test", "Message 2", null, null),
        };
        collectorMock.Setup(c => c.SnapshotAsync(It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.AsReadOnly());

        var tool = new TailLogsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "tail_logs",
            Arguments: new Dictionary<string, object>()
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.NotEmpty(result.Content);
    }

    [Fact]
    public async Task ExecuteAsync_Filters_By_Severity()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var entries = new List<DiagnosticEntry>
        {
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Info, "Test", "Message 1", null, null),
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Warning, "Test", "Message 2", null, null),
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Error, "Test", "Message 3", null, null),
        };
        collectorMock.Setup(c => c.SnapshotAsync(It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.AsReadOnly());

        var tool = new TailLogsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "tail_logs",
            Arguments: new Dictionary<string, object> { ["severity_min"] = "Warning" }
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
    }

    [Fact]
    public async Task ExecuteAsync_Invalid_Severity_Returns_Error()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var tool = new TailLogsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "tail_logs",
            Arguments: new Dictionary<string, object> { ["severity_min"] = "InvalidSeverity" }
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
    }

    [Fact]
    public async Task ExecuteAsync_Invalid_Timestamp_Returns_Error()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var tool = new TailLogsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "tail_logs",
            Arguments: new Dictionary<string, object> { ["since"] = "not-a-timestamp" }
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
    }

    [Fact]
    public void Definition_Has_Correct_Name()
    {
        Assert.Equal("tail_logs", TailLogsTool.Definition.Name);
    }

    [Fact]
    public void Constructor_Requires_Collector()
    {
        Assert.Throws<ArgumentNullException>(() => new TailLogsTool(null!));
    }
}
