# Commands/

One class per command, grouped into folders that mirror `src/mcp/XAMLViber.Mcp.Tools/`. Every command wires `System.CommandLine` argument parsing to a single call into `DaemonClient.OpenMcpAsync().CallToolAsync(...)`.
