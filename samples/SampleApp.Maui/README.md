# SampleApp.Maui

Minimal MAUI application targeting all four heads (Android, iOS, Mac Catalyst, Windows). Demonstrates the full runtime wiring:

```csharp
builder.UseMauiApp<App>()
       .UseXAMLViber();   // extension from XAMLViber.Runtime.Maui
```
