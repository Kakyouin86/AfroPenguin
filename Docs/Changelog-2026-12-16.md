# AfroPenguin: changelog 2026-12-16

## Next commit: GitHub Desktop

**Summary**

```
Project at the root of the repo; console clean (#CONSOLE-CLEAN1); shared fonts (#FONTS-SYNC2); marketing; build tool (#BUILD-ALL11)
```

**Description**

```
PROJECT: from AfroPenguin/ to the root of the repo. Same files. Visual Studio Editor package 2.0.17 > 2.0.23.

CONSOLE (#CONSOLE-CLEAN1): 11 red and 1 yellow on the first opening > 0.
- Explosion prefabs and demo scenes: missing scripts taken out, moved to Not Used (same GUIDs).
- Barrels demo: its 12 lost barrels are back.
- Light bakes of an older Unity: kept in Not Used, in a folder Unity does not read.
- TextMesh Pro demos: old component taken out.
Nothing deleted. No scene of the game changed.

FONTS (#FONTS-SYNC2): the 107 fonts of the shared set, the same files as in every project. In use: Barkentina 1 (menu), Arcade Classic and Mana (texts of the game). The other 104 are in Assets/Fonts/Not Used, with "(Not Used)" in the name.
MARKETING: new Marketing folder: itch.io page, cover (with and without the studio logo) and the help text for Mac.
BUILD TOOL (#BUILD-ALL11): Tools > Build: Windows, Mac, Linux and Web, one by one or all in a row, each with its zip. The Mac build carries the help text for "the app is damaged". The same file as in every project; this game's values in SharedToolsProject.cs. Editor only: nothing of it goes in the game.

Docs/Revision-Console-Cleanup-2026-12-16.md
```

## Fonts (#FONTS-SYNC2)

- The project had **no font file at all**, only the text atlases made from them, so no atlas could be edited or grow. The files of the three fonts in use came back with the GUID each atlas already asked for: `Barkentina 1 Font.otf`, `Arcade Classic Font.TTF`, `Mana Font.ttf`. The atlases were not touched.
- `TextMesh Pro/Fonts/LiberationSans.ttf` and its licence came back too (same GUID): TextMesh Pro's default font.
- **Still missing:** the file of *New Super Mario Font U*. `Super Mario Bros 1 Font` (2 texts) was made from it and it is not on this computer. The texts look right, because the letters are in the atlas; only adding new letters would need the file.
- Every font is the newest one there is: the set comes from the newest projects, compared by content. Licences in `Assets/Fonts/Licenses`. Playlist is (c) 2016 Artimasa and some others have no licence file: check a font before using it in a build. "(Not Used)" fonts go in no build.
- **Checked:** a copy opened from scratch with the fonts in it, every scene opened: no red, no yellow, and every text of the game has its font. The project is the same as that copy, with no GUID lost or repeated, and the scenes of the build are the same as in the last commit.
- **To undo:** see the Revision doc ("If something fails"); the new files are in `Assets/Fonts` and `Assets/TextMesh Pro/Fonts`.

## Marketing

`Marketing/` is this game's own copy of the material of its itch.io page: itch.io page, cover (with and without the studio logo) and the help text for Mac. When the page changes, change it here first.

## Build tool (#BUILD-ALL11)

- **Tools > Build**, the last section of the menu: All Platforms, or one of Windows, Mac, Linux, Web. A window asks for name, version, platforms, zip and output folder. Here: "AfroPenguin", version 2.0, the enabled scenes of Build Settings, output in `Builds/` (git ignores it).
- **Mac:** "Mac Users - How To Solve Unity Export Errors (Grant Permissions).txt" goes next to the .app, also inside the zip.
- **Files:** `Assets/Scripts/Editor/BuildAllPlatformsTools.cs` is shared, the same file in every project: never edit it here only. `SharedToolsProject.cs`, next to it, has this game's values.
- **Checked:** the four builds made in a copy of the project: 0 errors, 0 warnings, zips read back whole (171 / 181 / 188 / 153 MB), Mac text in its zip. The builds changed no file of the project. The builds were not played.
- **Yellow warnings** "scheduled for reimport during the Refresh loop" for fonts, when Unity switches to or from Web, are a Unity 2020 bug: harmless.
- **To undo:** delete `Assets/Scripts/Editor` and its `.meta`.

## To test (Leo)

1. Open AfroPenguin alone. Console: no red, no yellow.
2. Play from "Osaka Studios" to Nivel 01: everything looks and sounds as always.

The texts of the menu and of the game look as always.

Tools > Build: for Windows: the window shows "AfroPenguin" and 2.0; the build opens and plays.
