using System.Text.Json;
using System.Text.Json.Serialization;
using XAMLViber.Protocol;

namespace XAMLViber.Runtime.Internal;

/// <summary>
/// Polymorphic serialization of MCP messages. Detects request vs response vs notification
/// based on the presence of "method" (request/notification) vs "id" (response).
/// </summary>
internal static class McpMessageSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
    };

    public static McpMessage Deserialize(ReadOnlyMemory<byte> bytes)
    {
        using var doc = JsonDocument.Parse(bytes);
        var root = doc.RootElement;

        // Check for "method" (request/notification) or "id" (response)
        var hasMethod = root.TryGetProperty("method", out var methodProp);
        var hasId = root.TryGetProperty("id", out var idProp);

        if (hasMethod)
        {
            // It's a request or notification
            var method = methodProp.GetString()!;
            var id = root.TryGetProperty("id", out var reqId) ? reqId.GetString() : null;

            if (id != null)
            {
                // It's a request
                var paramsJson = root.TryGetProperty("params", out var paramsProp)
                    ? paramsProp.GetRawText()
                    : null;
                var @params = paramsJson != null ? JsonSerializer.Deserialize<object>(paramsJson, Options) : null;

                return new McpRequest
                {
                    Id = id,
                    Method = method,
                    Params = @params,
                };
            }
            else
            {
                // It's a notification (not used in v0.1, but handle it)
                var paramsJson = root.TryGetProperty("params", out var paramsProp2)
                    ? paramsProp2.GetRawText()
                    : null;
                var @params2 = paramsJson != null ? JsonSerializer.Deserialize<object>(paramsJson, Options) : null;

                return new McpNotification
                {
                    Method = method,
                    Params = @params2,
                };
            }
        }
        else if (hasId)
        {
            // It's a response
            var id = idProp.GetString()!;
            var hasResult = root.TryGetProperty("result", out var resultProp);
            var hasError = root.TryGetProperty("error", out var errorProp);

            McpError? error = null;
            if (hasError)
            {
                var errorObj = JsonSerializer.Deserialize<McpError>(errorProp.GetRawText(), Options);
                error = errorObj;
            }

            var result = hasResult ? JsonSerializer.Deserialize<object>(resultProp.GetRawText(), Options) : null;

            return new McpResponse
            {
                Id = id,
                Result = result,
                Error = error,
            };
        }

        throw new InvalidOperationException("Invalid MCP message: must have 'method' or 'id'");
    }

    public static byte[] Serialize(McpMessage message)
    {
        return JsonSerializer.SerializeToUtf8Bytes(message, message.GetType(), Options);
    }
}
