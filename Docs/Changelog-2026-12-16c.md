# AfroPenguin: changelog 2026-12-16 (c), Unity 2020.3.49f1 (#UNITY-2020-49)

### Summary
```
Unity 2020.3.27f1 > 2020.3.49f1, the version with the security fix (#UNITY-2020-49)
```

### Description
```
Unity Hub marks 2020.3.27f1 with a red triangle. Unity published a security fix for games made with it (CVE-2025-59489, October 2025); in the 2020.3 line it is in 2020.3.49f1.
PACKAGES, moved by Unity itself: Version Control 1.15.18 > 2.0.4 and Rider 2.0.7 > 3.0.21 (editor only).
The TextMesh Pro example fonts are saved again by this version.
The light bake of the fire demo scene (Not Used) is from a scene this Unity cannot match: one yellow. It is kept in "Old Lighting (Not Used)~", a folder Unity does not read, and the demo scene no longer points to it.
No script and no scene of the game changed.
```

- **Why not a newer line:** same 2020.3 line, so the smallest step that has the fix.
- **Checked, in a copy of the project opened from scratch:** every scene opened: no red, no yellow, no missing script, every text with its font. Windows, Mac, Linux and Web built: 0 errors, 0 warnings, zips whole (172 / 182 / 188 / 153 MB). The Windows build started and ran 40 seconds without a window and without errors of the game. **OK (Leo, 2026-12-16).**
- **The published builds keep the problem** until they are made again with this version and uploaded to itch.io.
- **To undo:** `git checkout -- .` before the commit; after it, revert the commit and open with 2020.3.27f1.

### To test (Leo)
1. Open with 2020.3.49f1 (the first time takes longer). Console: no red, no yellow.
2. Play from "Osaka Studios" to Nivel 01.
3. Tools > Build: for Windows; open it and play.
