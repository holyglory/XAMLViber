# src/runtime/

NuGet libraries that the developer adds to their WPF or MAUI app. Once referenced and initialized (`AddXAMLViberDebugServer()`), they:

1. Host an in-process MCP server bound to a loopback endpoint.
2. Write an auth token + endpoint URL to a well-known file so local clients can discover them.
3. Expose the visual tree, property surface, input simulator, screenshot provider, XAML source, diagnostics collector, and hot-reload receiver to that MCP server.

Each platform-specific assembly implements the interfaces in `XAMLViber.Abstractions` against its native primitives. Shared orchestration lives in `Runtime.Core`.

| Project | TFMs |
|---|---|
| `XAMLViber.Runtime.Core` | `net10.0;netstandard2.0` |
| `XAMLViber.Runtime.Wpf` | `net10.0-windows` |
| `XAMLViber.Runtime.Maui` | `net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0` |
| `XAMLViber.Runtime.Diagnostics` | `net10.0;netstandard2.0` |

## Threading

All platform implementations marshal to the UI thread via `IAppHost.RunOnUiThreadAsync`. MCP handlers run on the thread pool and do not hold the UI thread across awaits.

## Safety

The in-process server binds to loopback only by default. Tokens are minted per process lifetime. Remote binding requires an explicit opt-in in `XamlViberOptions`.
