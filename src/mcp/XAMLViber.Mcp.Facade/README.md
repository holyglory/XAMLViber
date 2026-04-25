# XAMLViber.Mcp.Facade

Terminal MCP server exposed to agents. Forwards tool calls either:

- **Locally** to daemon subsystems (build, solution, hot reload, device enumeration).
- **Remotely** to a per-session runtime's MCP server (inspection, input, screenshot).

Handles authentication, tool discovery, event fan-out, and cancellation propagation.
