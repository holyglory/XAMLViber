namespace XAMLViber.Protocol.Dto;

public sealed record ElementProperty(
    string Name,
    string TypeName,
    string? Value,
    PropertyValueSource Source,
    bool CanWrite);

public enum PropertyValueSource
{
    Unknown,
    Default,
    Inherited,
    LocalValue,
    Style,
    TemplateBinding,
    Binding,
    Animation,
    Coerce,
}
