# XAMLViber.Runtime.Core

Platform-agnostic orchestration for the in-process debug server. Hosts the MCP server, owns the tool registry, wires together platform-specific implementations of `XAMLViber.Abstractions`, and manages session lifetime.

## Public surface

- `XamlViberRuntime` — the main entry point. Construct with options + platform adapters, call `StartAsync`.
- `XamlViberOptions` — binding endpoint, auth mode, enable/disable flags.
- `ServiceCollectionExtensions.AddXAMLViberDebugServer()` — one-liner for apps using `Microsoft.Extensions.DependencyInjection`.

## Contract with platform adapters

Platform packages (`Runtime.Wpf`, `Runtime.Maui`) register implementations of `IVisualTreeInspector`, `IInputSimulator`, `IXamlSource`, `IAppHost`, `IScreenshotProvider`, `IHotReloadClient` via DI. Core resolves them and binds them to MCP tools.

## Targeting

`net10.0;netstandard2.0`.
