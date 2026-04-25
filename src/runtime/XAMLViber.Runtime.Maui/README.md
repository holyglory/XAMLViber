# XAMLViber.Runtime.Maui

MAUI adapter for the runtime. One csproj multi-targets all MAUI heads; platform-specific code lives under `Platforms/{Android,iOS,MacCatalyst,Windows}/`.

## Shared vs. platform

- `Shared/` — classes that work against `Microsoft.Maui.Controls` without touching native APIs (visual tree walking via `VisualTreeElementExtensions`, property reflection over `BindableProperty`, shared screenshot via `IScreenshot`).
- `Platforms/Android/` — `adb`-side diagnostics, Android-specific hot reload hooks, touch injection via `MotionEvent`.
- `Platforms/iOS/` — iOS-specific, uses `UIApplication.SharedApplication` for the key window; simulator I/O via `UITouch`.
- `Platforms/MacCatalyst/` — mirrors iOS where possible.
- `Platforms/Windows/` — reuses WPF-ish primitives where WinUI 3 surfaces them; otherwise implements against `Microsoft.UI.Xaml`.

## Key cross-platform files

- `MauiAppHost` — marshals to the main dispatcher via `IDispatcher`.
- `MauiVisualTreeInspector` — walks MAUI's `IVisualTreeElement` graph; falls through to platform handlers when needed.
- `MauiInputSimulator` — per-platform event synthesis.
- `MauiScreenshotProvider` — unified via `Microsoft.Maui.Media.IScreenshot` + per-element render fallback.
- `MauiXamlSource` — reads XAML from MAUI resources; writes go through the hot-reload pipeline.
- `MauiHotReloadAdapter` — integrates with MAUI's XAML Hot Reload plumbing.

## Targeting

```
net10.0-android;net10.0-ios;net10.0-maccatalyst;net10.0-windows10.0.19041.0
```
