# iOS/

Included only when targeting `net10.0-ios`. Uses `UIApplication.SharedApplication.KeyWindow` for the main window, synthesizes touches via `UITouch` (simulator only — physical devices reject synthetic touches outside of UI tests).
