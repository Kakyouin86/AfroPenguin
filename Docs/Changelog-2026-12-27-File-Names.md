# Changelog 2026-12-27: one file, one name (#ONE-NAME1)

The same file now has the same name in every place where Leo keeps it. 1 file renamed here, each with its `.meta`: same contents, same GUID, so every scene and prefab keeps it.

| Before | Now |
|---|---|
| `Assets/Audio/Not Used/Pause.wav` | `Coin - 11.wav` |

- **Checked:** contents and GUID of each file before and after; no GUID of the last commit is missing; no scene, prefab or script asks for an old name. Opened in Unity on a copy: it imports with 0 errors and every GUID stays.
- **To undo:** rename back, file and `.meta` together.
