# Platforms/

One subfolder per MAUI head. MSBuild automatically includes the matching folder based on the TFM:

- `Android/` for `net10.0-android`
- `iOS/` for `net10.0-ios`
- `MacCatalyst/` for `net10.0-maccatalyst`
- `Windows/` for `net10.0-windows10.0.19041.0`

Files here implement partial methods declared in `Shared/` — the primary one being native touch/keyboard injection and per-platform screenshot paths.
