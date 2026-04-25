# tests/

One test project per production component. All tests target `net10.0` unless they require a platform-specific host (WPF tests need `net10.0-windows`; MAUI tests may run under the MAUI test host).

Test projects follow the naming rule `<ProjectUnderTest>.Tests`. Convention: xUnit for unit tests; integration tests live in the same project under an `Integration/` folder and are tagged with `[Trait("Category", "Integration")]` so they can be excluded from fast runs.
