using Xunit;

namespace XAMLViber.Transport.Tests;

public sealed class MessageFramingTests
{
    [Fact]
    public void Frame_Then_Read_Round_Trips()
    {
        // Arrange
        var payload = new byte[] { 1, 2, 3, 4, 5 };

        // Act
        var framed = MessageFraming.Frame(payload);
        var success = MessageFraming.TryReadFrame(framed.ToArray(), out var readPayload, out var consumed);

        // Assert
        Assert.True(success);
        Assert.Equal(payload, readPayload.ToArray());
        Assert.Equal(framed.Length, consumed);
    }

    [Fact]
    public void Partial_Buffer_Returns_False()
    {
        // Arrange
        var payload = new byte[] { 1, 2, 3 };
        var framed = MessageFraming.Frame(payload);
        var partialBuffer = framed.Slice(0, Math.Max(1, framed.Length / 2)).ToArray();

        // Act
        var success = MessageFraming.TryReadFrame(partialBuffer, out _, out _);

        // Assert
        Assert.False(success);
    }

    [Fact]
    public void Empty_Payload()
    {
        // Arrange
        var payload = Array.Empty<byte>();

        // Act
        var framed = MessageFraming.Frame(payload);
        var success = MessageFraming.TryReadFrame(framed.ToArray(), out var readPayload, out var consumed);

        // Assert
        Assert.True(success);
        Assert.Empty(readPayload.ToArray());
        Assert.Equal(4, consumed); // Just the header
    }

    [Fact]
    public void Large_Payload()
    {
        // Arrange
        var payload = new byte[1024 * 64];
        for (var i = 0; i < payload.Length; i++)
        {
            payload[i] = (byte)(i % 256);
        }

        // Act
        var framed = MessageFraming.Frame(payload);
        var success = MessageFraming.TryReadFrame(framed.ToArray(), out var readPayload, out var consumed);

        // Assert
        Assert.True(success);
        Assert.Equal(payload, readPayload.ToArray());
        Assert.Equal(framed.Length, consumed);
    }

    [Fact]
    public void Multiple_Frames_In_Buffer()
    {
        // Arrange
        var payload1 = new byte[] { 1, 2, 3 };
        var payload2 = new byte[] { 4, 5 };

        var framed1 = MessageFraming.Frame(payload1);
        var framed2 = MessageFraming.Frame(payload2);

        var combined = new byte[framed1.Length + framed2.Length];
        framed1.Span.CopyTo(combined);
        framed2.Span.CopyTo(combined.AsSpan(framed1.Length));

        // Act
        var success1 = MessageFraming.TryReadFrame(combined, out var readPayload1, out var consumed1);
        var remaining = combined.AsSpan(consumed1);
        var success2 = MessageFraming.TryReadFrame(remaining.ToArray(), out var readPayload2, out var consumed2);

        // Assert
        Assert.True(success1);
        Assert.Equal(payload1, readPayload1.ToArray());
        Assert.True(success2);
        Assert.Equal(payload2, readPayload2.ToArray());
    }
}
