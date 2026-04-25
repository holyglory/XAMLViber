# samples/

Sample apps used for manual testing and for end-to-end validation of the toolchain.

| Sample | Purpose |
|---|---|
| `SampleApp.Wpf` | Minimal WPF app with representative controls, bindings, and a deliberately broken binding for diagnostics demos. |
| `SampleApp.Maui` | Minimal MAUI app covering all four heads (Android/iOS/Mac Catalyst/Windows). |
| `SampleApp.Maui.Blazor` | MAUI + BlazorWebView hybrid. Validates that the runtime library coexists with a hybrid host. |

Agents should be able to drive any of these samples through the MCP surface alone — no IDE open — as the primary acceptance test for the toolchain.
