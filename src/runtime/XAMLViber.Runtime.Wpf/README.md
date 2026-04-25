# XAMLViber.Runtime.Wpf

WPF adapter for the runtime. Implements `XAMLViber.Abstractions` interfaces against `System.Windows.*`.

## Key files

- `WpfAppHost` — marshals to the WPF `Dispatcher`, resolves `Application.MainWindow`.
- `WpfVisualTreeInspector` — walks `VisualTreeHelper` / `LogicalTreeHelper`, serializes `DependencyObject`s with `DependencyPropertyDescriptor` to get value sources.
- `WpfInputSimulator` — raises routed events (`Mouse`, `Keyboard`) on targets. Where possible uses `UIAutomation` invoke patterns for correctness; falls back to direct event raising.
- `WpfScreenshotProvider` — `RenderTargetBitmap` per-element; `PrintWindow` for full window.
- `WpfXamlSource` — reads BAML-backed XAML via the project's embedded resources plus a file-system view for development builds.
- `WpfHotReloadAdapter` — integrates with WPF's Baml2006Reader to swap visual tree on XAML changes pushed from the daemon.

## Targeting

`net10.0-windows`. References `Runtime.Core` and `Abstractions`.
