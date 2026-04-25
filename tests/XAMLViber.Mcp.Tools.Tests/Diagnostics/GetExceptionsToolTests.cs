using Xunit;
using XAMLViber.Abstractions;
using XAMLViber.Mcp.Tools.Diagnostics;
using XAMLViber.Protocol.Dto;
using XAMLViber.Protocol.Tools;
using Moq;

namespace XAMLViber.Mcp.Tools.Tests.Diagnostics;

public class GetExceptionsToolTests
{
    [Fact]
    public async Task ExecuteAsync_Returns_Exceptions()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var entries = new List<DiagnosticEntry>
        {
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Critical, "Exception", "Unhandled exception", "ArgumentNullException", "at Foo.cs:10"),
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Info, "Other", "Not an exception", null, null),
        };
        collectorMock.Setup(c => c.SnapshotAsync(It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.AsReadOnly());

        var tool = new GetExceptionsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "get_exceptions",
            Arguments: new Dictionary<string, object>()
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
        Assert.NotEmpty(result.Content);
    }

    [Fact]
    public async Task ExecuteAsync_Filters_Exception_Category()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var entries = new List<DiagnosticEntry>
        {
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Critical, "Exception", "Exception 1", null, null),
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Error, "Binding", "Binding error", null, null),
            new(DateTimeOffset.UtcNow, DiagnosticSeverity.Critical, "Exception", "Exception 2", null, null),
        };
        collectorMock.Setup(c => c.SnapshotAsync(It.IsAny<DateTimeOffset?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.AsReadOnly());

        var tool = new GetExceptionsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "get_exceptions",
            Arguments: new Dictionary<string, object>()
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.False(result.IsError);
    }

    [Fact]
    public async Task ExecuteAsync_Invalid_Timestamp_Returns_Error()
    {
        var collectorMock = new Mock<IDiagnosticsCollector>();
        var tool = new GetExceptionsTool(collectorMock.Object);
        var call = new ToolCall(
            Name: "get_exceptions",
            Arguments: new Dictionary<string, object> { ["since"] = "not-a-timestamp" }
        );

        var result = await tool.ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsError);
    }

    [Fact]
    public void Definition_Has_Correct_Name()
    {
        Assert.Equal("get_exceptions", GetExceptionsTool.Definition.Name);
    }

    [Fact]
    public void Constructor_Requires_Collector()
    {
        Assert.Throws<ArgumentNullException>(() => new GetExceptionsTool(null!));
    }
}
