# Performance Baseline (Pending)

This document will contain performance benchmarks for XAMLViber once verified on cross-platform host systems. Real numbers will be populated in M9 once MAUI sample apps can be validated on Windows, Android, and iOS.

## Metrics to establish

| Operation | Min (ms) | Median (ms) | P95 (ms) | Notes |
|-----------|----------|------------|----------|-------|
| Visual tree serialize (100 nodes) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | WPF + MAUI heads |
| Tool round-trip (click) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | Measure daemon latency |
| Hot reload apply (XAML) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | Code + XAML variants |
| CPU trace (10s) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | TBD (M9 Windows verification) | EventPipe overhead |

## Measurement methodology

- **Host:** Windows 10+ / macOS 12+ / Linux (Ubuntu 22.04)
- **Target:** SampleApp.Wpf (Windows), SampleApp.Maui on emulator/simulator
- **Tool:** BenchmarkDotNet for synthetic benchmarks; custom scripts for E2E
- **Runs:** 10 iterations, warm-up 2 iterations
- **Constraints:** Real app state (full XAML tree, realistic controls)

## Known constraints

- CPU trace measurements are preliminary; EventPipe overhead on different platforms will be characterized in M10 profiling runs.
- Visual tree serialization speed depends on Roslyn for C# parsing and XamlReader for XAML; caching strategies TBD.
- Cross-device communication (Android/iOS) adds network latency that must be factored separately.

---

*Last updated: M9 (pending sample verification on host platforms)*
