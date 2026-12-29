# Changelog 2026-12-27: no diagnostics on a phone

The version is the same. Nothing was published.

## Diagnostics off in the browser of a phone (#DIAG-PHONE1)

- **Now:** the [Diag] lines are no longer written in the browser of a phone, where nobody can read them and each one costs time. The Editor, the PC, the Mac and the web page on a computer keep them all. Errors are written everywhere.
- **Where:** `GameDiagnosticsSettings.cs` (the same file in every project). That day this game was still for computers; since 2026-12-28 it has buttons for fingers.
- **Checked:** the file is the one that was compiled and played in the web builds of the phone games. This game was not built again for it.
- **To undo:** take out the `OffOnPhones()` line in `Current`.
