# XAMLViber.Mcp.Tools

Concrete MCP tool implementations. One class per tool, grouped into category folders. Every tool is a plain class that:

1. Declares its `ToolDefinition` as a static property.
2. Has an `ExecuteAsync(...)` method matching the declared input schema.

Tools reference `XAMLViber.Abstractions` and the daemon-side subsystems they drive; platform code stays out.
