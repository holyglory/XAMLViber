using System.Collections.Concurrent;
using XAMLViber.Protocol.Tools;

#pragma warning disable CA1510 // Use 'ArgumentNullException.ThrowIfNull' instead -- available only in net5.0+

namespace XAMLViber.Runtime;

public sealed class ToolRegistry
{
    private readonly ConcurrentDictionary<string, (ToolDefinition Def, Func<ToolCall, CancellationToken, Task<ToolResult>> Handler)> _tools = new();

    public void Register(ToolDefinition definition, Func<ToolCall, CancellationToken, Task<ToolResult>> handler)
    {
#if !NETSTANDARD2_0
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(handler);
#else
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (handler == null) throw new ArgumentNullException(nameof(handler));
#endif

        if (!_tools.TryAdd(definition.Name, (definition, handler)))
        {
            throw new InvalidOperationException($"Tool '{definition.Name}' is already registered.");
        }
    }

    public IReadOnlyList<ToolDefinition> List()
    {
        return _tools.Values.Select(x => x.Def).ToList();
    }

    public async Task<ToolResult> DispatchAsync(ToolCall call, CancellationToken cancellationToken)
    {
        if (!_tools.TryGetValue(call.Name, out var entry))
        {
            return new ToolResult(
                IsError: true,
                Content: new[] { new TextToolContent($"Unknown tool: {call.Name}") });
        }

        try
        {
            return await entry.Handler(call, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return new ToolResult(
                IsError: true,
                Content: new[] { new TextToolContent(ex.Message) });
        }
    }
}
