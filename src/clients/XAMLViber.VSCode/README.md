# XAMLViber.VSCode

VS Code extension written in TypeScript. Two jobs:

1. Speak MCP to the daemon for tool UIs (visual tree, element inspector, screenshot panel).
2. Speak DAP to the daemon's `DebugAdapter` subsystem so breakpoints, stack frames, and watches appear in the standard VS Code debugger.

Packaged as a VSIX via `vsce package`. Not a C# project — no csproj — lives here so the repo has one place for all client integrations.
