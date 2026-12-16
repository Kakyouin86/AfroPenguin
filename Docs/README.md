# AfroPenguin: documentation

Unity 2020.3.49f1. The project is at the root of the repo.

| Document | What it is |
|---|---|
| [Changelog-2026-12-16.md](Changelog-2026-12-16.md) | Project at the root, fonts, marketing, build tool; what to test and how to undo |
| [Changelog-2026-12-16b.md](Changelog-2026-12-16b.md) | Five more fonts, "(Not Used)" (#FONTS-SYNC3) |
| [Changelog-2026-12-16c.md](Changelog-2026-12-16c.md) | Unity 2020.3.27f1 > 2020.3.49f1, the security fix (#UNITY-2020-49) |
| [Changelog-2026-12-16d.md](Changelog-2026-12-16d.md) | Icons to Leo's pages; credits with Osaka Studios; identifier and names (#SOCIAL1, #CREDITS-LEO2, #APP-ID1) |
| [Changelog-2026-12-16e.md](Changelog-2026-12-16e.md) | Icons of the menu chosen in the settings, version 3.0 on the screen: which ones, their order and their links; live outside Play too (#SOCIAL-ROW1, #SOCIAL-LIVE1, #VERSION-LABEL1) |
| [Revision-Console-Cleanup-2026-12-16.md](Revision-Console-Cleanup-2026-12-16.md) | The console cleanup (#CONSOLE-CLEAN1), file by file |

## Make a build

**Tools > Build: All Platforms**, or one platform at a time. Check name and version in the window, then Build. The folders and the zips for itch.io come out in `Builds/` (git ignores it).

- The Mac build carries "Mac Users - How To Solve Unity Export Errors (Grant Permissions).txt" next to the .app and in the zip. Nothing to copy by hand.
- `Assets/Scripts/Editor/BuildAllPlatformsTools.cs` is the same file in every project. A change to it goes to all of them. What belongs to this game (default name, output folder, scenes) is in `SharedToolsProject.cs`, next to it.

## Marketing

`Marketing/` holds this game's material: `Itch.io Page` (texts), `Itch.io Covers` and `Mac Fix (Unsigned Apps).txt` (what to answer a player whose Mac says the app is damaged). When the page changes, change it here too.

## Fonts

- 112 fonts, the same files in every project. This game uses Barkentina 1, Arcade Classic and Mana, in `Assets/Fonts`. The rest are in `Assets/Fonts/Not Used`.
- A font or text atlas nothing uses ends in "(Not Used)". When the game starts to use one, take the suffix off and move it, always with its `.meta`.
- The file of *New Super Mario Font U* is missing (source of the atlas `Super Mario Bros 1 Font`). Its texts look right; it is only needed to add letters.
- A new font goes to every project, as "(Not Used)" where it is not used.
- Licences: `Assets/Fonts/Licenses`. Not every font has one: check before using a new one in a build.

## Assets nothing uses

They are never deleted: they go to a `Not Used` folder next to where they were, with "(Not Used)" in the name and their `.meta`.
