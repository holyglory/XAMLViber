namespace XAMLViber.Transport;

using System.Buffers.Binary;

/// <summary>
/// Length-prefixed framing for transports that do not carry message boundaries natively (e.g. named pipes).
/// </summary>
public static class MessageFraming
{
    private const int HeaderSize = 4; // uint size

    /// <summary>
    /// Frames a payload with a 4-byte little-endian length prefix.
    /// </summary>
    public static ReadOnlyMemory<byte> Frame(ReadOnlySpan<byte> payload)
    {
        var framed = new byte[HeaderSize + payload.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(framed.AsSpan(0, HeaderSize), (uint)payload.Length);
        payload.CopyTo(framed.AsSpan(HeaderSize));
        return framed;
    }

    /// <summary>
    /// Attempts to read a single framed message from the buffer.
    /// Returns true if a complete frame is available; false if buffer is incomplete.
    /// On success, `payload` contains the frame payload and `consumed` is the total bytes read (header + payload).
    /// </summary>
    public static bool TryReadFrame(byte[] buffer, out ReadOnlyMemory<byte> payload, out int consumed)
    {
        payload = default;
        consumed = 0;

        if (buffer.Length < HeaderSize)
        {
            return false;
        }

        var length = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(0, HeaderSize));
        var totalNeeded = HeaderSize + (int)length;

        if (buffer.Length < totalNeeded)
        {
            return false;
        }

        var payloadArray = new byte[(int)length];
        System.Array.Copy(buffer, HeaderSize, payloadArray, 0, (int)length);
        payload = payloadArray;
        consumed = totalNeeded;
        return true;
    }

    /// <summary>
    /// Attempts to read a single framed message from the buffer.
    /// Returns true if a complete frame is available; false if buffer is incomplete.
    /// On success, `payload` contains the frame payload and `consumed` is the total bytes read (header + payload).
    /// </summary>
    public static bool TryReadFrame(ReadOnlySpan<byte> buffer, out ReadOnlyMemory<byte> payload, out int consumed)
    {
        return TryReadFrame(buffer.ToArray(), out payload, out consumed);
    }
}

