# AfroPenguin: changelog 2026-12-18d, scene names, Osaka logo, Project Settings (#AFRO-SCENES3, #AFRO-LOGO1, #AFRO-PROJECT1)

### Summary
```
Scenes with English names as the other games (#AFRO-SCENES3), the Osaka Studios logo keeps its shape (#AFRO-LOGO1), web size 960 x 540 and incremental GC (#AFRO-PROJECT1)
```

### Description
```
SCENES (#AFRO-SCENES3). 01 - Menu = 01 - Main Menu, 05 - Pre-Nivel 01 = 05 - PreLoad, 06 - Nivel 01 = 06 - Level 01 (as Stranded and the other games). Renamed with their .meta (same GUIDs); Build Settings, the names typed in the scenes (Osaka Studios > Next Scene, Intro 03 > Scene Name, PreLoad > Scene Name To Load, the three endings > Scene Name) and AfroPenguinScenes (Menu, PreLevel, Level) follow.
OSAKA LOGO (#AFRO-LOGO1). The logo (4000 x 2400, 5:3) was drawn into a 1920 x 1080 rect (16:9): 6.7% wider than it is. Preserve Aspect on: 1800 x 1080, centred, same height.
PROJECT SETTINGS (#AFRO-PROJECT1). Web default size 960 x 540 (was 960 x 600, 16:10; the game is 16:9 and the itch page frame is 960 x 540). Incremental GC on, as Stranded and the pillars (desktop builds: shorter garbage-collection hitches).
```

### Decisions (Leo, 2026-12-18)
- **View Ending after a Game Over: stays.** It opens an ending (0 points = Bad, over 100 = Good), as v1.0.
- **The cheat panel (F2) ships in every build**, as in every game.
- The punches stay off (Changelog-2026-12-18c).

### Checked, no change
- The main menu shows the version (v3.0, from Player Settings > Version) and the social icons (itch.io first, OsakaStudios.Itch.Io).
- Product AfroPenguin, company Osaka Studios, identifier com.OsakaStudios.AfroPenguin, version 3.0, icon AfroPenguin - Logo 02, web template Itch Embed.

### If something fails
- A scene does not load: the names without numbers are "Main Menu", "PreLoad" and "Level 01" (AfroPenguinScenes finds a scene with or without its number). Unity must be closed when the scene files are renamed; open the project and check File > Build Settings lists the ten scenes.
- Compiled with Unity 2020.3.49f1's compiler, 0 errors. **Not played yet.**
