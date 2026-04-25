using Xunit;

namespace XAMLViber.Cli.Tests;

public class ResolveConnectionTests
{
    [Fact]
    public void ResolveM1_WithExplicitEndpointAndToken_ReturnsProvided()
    {
        // Arrange
        var endpoint = "http://localhost:5000";
        var token = "test-token";

        // Act
        var (resolvedEndpoint, resolvedToken) = ConnectionResolver.ResolveM1(endpoint, token, null, null);

        // Assert
        Assert.Equal(endpoint, resolvedEndpoint.ToString());
        Assert.Equal(token, resolvedToken);
    }

    [Fact]
    public void ResolveM1_WithInvalidEndpoint_ThrowsInvalidOperation()
    {
        // Arrange
        var endpoint = "not-a-valid-uri";
        var token = "test-token";

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            ConnectionResolver.ResolveM1(endpoint, token, null, null));
    }

    [Fact]
    public void ResolveM1_WithTokenFilePath_ReadsFile()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), $"xvib-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);
        var tokenFile = Path.Combine(tempDir, "token.json");

        var testEndpoint = "http://localhost:6000";
        var testToken = "file-token";
        var json = $@"{{""endpoint"":""{testEndpoint}"",""token"":""{testToken}""}}";
        File.WriteAllText(tokenFile, json);

        try
        {
            // Act
            var (resolvedEndpoint, resolvedToken) = ConnectionResolver.ResolveM1(null, null, tokenFile, null);

            // Assert
            Assert.Equal(testEndpoint, resolvedEndpoint.ToString());
            Assert.Equal(testToken, resolvedToken);
        }
        finally
        {
            File.Delete(tokenFile);
            Directory.Delete(tempDir);
        }
    }

    [Fact]
    public void ResolveM1_WithNonExistentTokenFile_ThrowsFileNotFound()
    {
        // Arrange
        var tokenFile = Path.Combine(Path.GetTempPath(), $"nonexistent-{Guid.NewGuid()}.json");

        // Act & Assert
        Assert.Throws<FileNotFoundException>(() =>
            ConnectionResolver.ResolveM1(null, null, tokenFile, null));
    }

    [Fact]
    public void ResolveM1_WithNoParameters_ThrowsInvalidOperation()
    {
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            ConnectionResolver.ResolveM1(null, null, null, null));
    }

    [Fact]
    public void ResolveDaemon_WithExplicitEndpoint_Fails()
    {
        // Arrange
        var endpoint = "http://localhost:5000";

        // Act & Assert
        // Should fail because endpoint without token is invalid for daemon
        Assert.Throws<InvalidOperationException>(() =>
            ConnectionResolver.ResolveDaemon(endpoint));
    }

    [Fact]
    public void ResolveDaemon_WithoutFacadeToken_ThrowsInvalidOperation()
    {
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            ConnectionResolver.ResolveDaemon(null));
    }
}
