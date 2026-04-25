# XAMLViber.VSExtension — Build Notes

## Platform Restrictions

This VSIX project uses the **Microsoft.VisualStudio.Sdk** package (v17.12+), which is a Windows-only SDK and cannot be built on Linux or macOS.

### Linux Build Behavior

When building on Linux, the `ops/build.sh` script correctly detects the VS SDK dependency and **skips** this project as platform-restricted. This is normal and expected; the project is listed in the "Skipped" bucket.

```
SKIP: src/clients/XAMLViber.VSExtension/XAMLViber.VSExtension.csproj (platform-restricted)
```

### Building on Windows

To build the VSIX on Windows:

```powershell
dotnet build src/clients/XAMLViber.VSExtension/XAMLViber.VSExtension.csproj
```

This produces the `.vsix` package ready for installation in Visual Studio 2026.

## Implementation Notes

- **Language:** C# (.NET 10.0)
- **Architecture:** Out-of-proc extension (VisualStudio.Extensibility SDK)
- **Dependencies:**
  - `XAMLViber.Protocol` — shared message types
  - `XAMLViber.Transport` — WebSocket client for daemon communication
  - `XAMLViber.Runtime.Core` — TokenFile discovery and auth
  - `XAMLViber.Abstractions` — shared interfaces

## Files

- `ExtensionEntrypoint.cs` — Extension initialization, daemon discovery, command registration
- `DaemonConnection.cs` — WebSocket transport wrapper for MCP client
- `VisualTreeToolWindow.cs` — WPF tool window displaying the XAML visual tree

All implementations are minimal but complete: they initialize, connect, and delegate actual work to the daemon via the MCP facade.
