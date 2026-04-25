using System.Text.Json;

namespace XAMLViber.Mcp.Tools.Internal;

/// <summary>
/// Helper for extracting typed arguments from ToolCall.Arguments.
/// Handles both JsonElement and Dictionary&lt;string, object?&gt; inputs.
/// </summary>
internal static class ToolArgs
{
    public static string GetRequiredString(object? args, string key)
    {
        var value = GetValue(args, key) ?? throw new ArgumentException($"Required argument '{key}' is missing.", nameof(key));

        return ToString(value) ?? throw new ArgumentException(
            $"Required argument '{key}' must be a string, got {value.GetType().Name}.", nameof(key));
    }

    public static string? GetOptionalString(object? args, string key)
    {
        var value = GetValue(args, key);
        return value == null ? null : ToString(value);
    }

    public static int GetRequiredInt(object? args, string key)
    {
        return GetOptionalInt(args, key) ?? throw new ArgumentException(
            $"Required argument '{key}' is missing or not an integer.", nameof(key));
    }

    public static int? GetOptionalInt(object? args, string key)
    {
        var value = GetValue(args, key);
        if (value == null) return null;

        if (value is JsonElement je)
        {
            return je.ValueKind == JsonValueKind.Number ? (int?)je.GetInt32() : null;
        }

        if (value is int intVal)
        {
            return intVal;
        }

        if (value is long longVal)
        {
            return (int)longVal;
        }

        throw new ArgumentException(
            $"Argument '{key}' must be an integer, got {value.GetType().Name}.", nameof(key));
    }

    public static bool? GetOptionalBool(object? args, string key)
    {
        var value = GetValue(args, key);
        if (value == null)
        {
            return null;
        }

        if (value is JsonElement je)
        {
            if (je.ValueKind == JsonValueKind.True)
            {
                return true;
            }

            if (je.ValueKind == JsonValueKind.False)
            {
                return false;
            }

            return null;
        }

        if (value is bool boolVal)
        {
            return boolVal;
        }

        throw new ArgumentException(
            $"Argument '{key}' must be a boolean, got {value.GetType().Name}.", nameof(key));
    }

    private static object? GetValue(object? args, string key)
    {
        if (args == null)
        {
            return null;
        }

        if (args is JsonElement je)
        {
            return je.TryGetProperty(key, out var prop) ? (object?)prop : null;
        }

        if (args is Dictionary<string, object?> dict)
        {
            return dict.TryGetValue(key, out var val) ? val : null;
        }

        throw new ArgumentException(
            $"Arguments must be JsonElement or Dictionary<string, object?>, got {args.GetType().Name}.", nameof(args));
    }

    private static string? ToString(object? value)
    {
        if (value == null)
        {
            return null;
        }

        if (value is string str)
        {
            return str;
        }

        if (value is JsonElement je && je.ValueKind == JsonValueKind.String)
        {
            return je.GetString();
        }

        return null;
    }
}
