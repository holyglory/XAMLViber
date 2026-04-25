namespace XAMLViber.Runtime.Maui;

/// <summary>
/// One-liner integration for MAUI apps: <c>builder.UseXAMLViber()</c> in MauiProgram.
/// </summary>
public static class MauiAppBuilderExtensions
{
    // The actual MauiAppBuilder extension method is declared on the MAUI side; this file exists
    // so agents can locate the entry point by name without needing MAUI refs in the stub.
    public const string EntryMethod = "UseXAMLViber";
}
