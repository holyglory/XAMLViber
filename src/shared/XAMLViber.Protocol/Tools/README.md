# Tools/

MCP tool shape: `ToolDefinition` (name + description + input/output schema), `ToolCall`, `ToolResult`, and the content envelope variants (`TextToolContent`, `ImageToolContent`, `JsonToolContent`). Concrete tool implementations live in `src/mcp/XAMLViber.Mcp.Tools/`; this folder only defines the shape they conform to.
