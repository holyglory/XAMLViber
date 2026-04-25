using Xunit;

namespace XAMLViber.Transport.Tests;

public sealed class AuthTokenTests
{
    [Fact]
    public void Generate_Returns_Different_Tokens()
    {
        // Act
        var token1 = AuthToken.Generate();
        var token2 = AuthToken.Generate();

        // Assert
        Assert.NotEmpty(token1.Value);
        Assert.NotEmpty(token2.Value);
        Assert.NotEqual(token1.Value, token2.Value);
    }

    [Fact]
    public void Generated_Token_Is_Url_Safe_Base64()
    {
        // Act
        var token = AuthToken.Generate();

        // Assert - should not contain +, /, or = characters (standard base64)
        Assert.DoesNotContain('+', token.Value);
        Assert.DoesNotContain('/', token.Value);
        Assert.DoesNotContain('=', token.Value);
        // Should contain url-safe characters
        Assert.True(token.Value.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_'));
    }

    [Fact]
    public void SaveToFile_And_LoadFromFile_RoundTrip()
    {
        // Arrange
        var originalToken = new AuthToken("test_token_value_12345");
        var tempFile = Path.GetTempFileName();

        try
        {
            // Act
            originalToken.SaveToFile(tempFile);
            var loadedToken = AuthToken.LoadFromFile(tempFile);

            // Assert
            Assert.Equal(originalToken.Value, loadedToken.Value);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void SaveToFile_Creates_Atomic_Write()
    {
        // Arrange
        var token = new AuthToken("atomic_write_test");
        var tempFile = Path.GetTempFileName();

        try
        {
            // Act
            token.SaveToFile(tempFile);

            // Assert - file should exist and not have .tmp suffix
            Assert.True(File.Exists(tempFile));
            Assert.False(File.Exists($"{tempFile}.tmp"));
            var content = File.ReadAllText(tempFile);
            Assert.Equal("atomic_write_test", content);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [Fact]
    public void LoadFromFile_Throws_FileNotFoundException_When_File_Missing()
    {
        // Arrange
        var nonExistentPath = Path.Combine(Path.GetTempPath(), "nonexistent_" + Guid.NewGuid().ToString());

        // Act & Assert
        Assert.Throws<FileNotFoundException>(() => AuthToken.LoadFromFile(nonExistentPath));
    }

    [Fact]
    public void LoadFromFile_Trims_Whitespace()
    {
        // Arrange
        var tempFile = Path.GetTempFileName();

        try
        {
            File.WriteAllText(tempFile, "  token_value_with_whitespace  \n");

            // Act
            var token = AuthToken.LoadFromFile(tempFile);

            // Assert
            Assert.Equal("token_value_with_whitespace", token.Value);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
