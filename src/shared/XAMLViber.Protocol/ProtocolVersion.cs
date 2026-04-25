namespace XAMLViber.Protocol;

/// <summary>
/// Protocol version negotiated on connection. Major bumps indicate breaking changes.
/// </summary>
public readonly record struct ProtocolVersion(int Major, int Minor)
{
    public static readonly ProtocolVersion Current = new(0, 1);

    public override string ToString() => $"{Major}.{Minor}";
}
