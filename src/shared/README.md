# src/shared/

Dependency-free foundation. Nothing else in the tree is allowed to live here, and nothing here may reference anything else in the tree.

| Project | Purpose |
|---|---|
| `XAMLViber.Protocol` | Wire types: MCP messages, tool definitions, DTOs (visual tree nodes, element properties, diagnostics, session info). |
| `XAMLViber.Abstractions` | Interfaces that cross the process boundary between the runtime library and the daemon: visual tree inspector, input simulator, XAML source, device bridge, session. |
| `XAMLViber.Transport` | Transport primitives: WebSocket and named-pipe implementations, framing, auth token handshake. Independent of MCP semantics. |

Targeting: `net10.0;netstandard2.0` multi-target. The `netstandard2.0` branch exists so these assemblies can be consumed by WPF apps still running on older .NET Framework targets (the runtime library ships to those apps unchanged).
