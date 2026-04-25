# src/clients/

**Optional** IDE integrations. Every client is a thin view over the daemon + MCP. Nothing in this folder is required for the toolchain to function. If a client offers a capability that the MCP surface does not, that is a bug in the MCP surface, not a feature of the client.

| Client | TFM / Host | Status |
|---|---|---|
| `XAMLViber.VSExtension` | VS 2026, `net10.0`, VisualStudio.Extensibility SDK (out-of-proc) | first-class target |
| `XAMLViber.VSCode` | VS Code, TypeScript on top of DAP + MCP | first-class target |
| `XAMLViber.Rider` | JetBrains Rider plugin | later |

All clients discover the daemon via its well-known token file and connect over the standard transport.
