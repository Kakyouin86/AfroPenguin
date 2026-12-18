# AfroPenguin: changelog 2026-12-17, revision: bugs, diagnostics, F2 cheat panel, settings, infotips, shared tools, intro, scenes, Not Used (#AFRO-*)

### Summary
```
Revision: end screen buttons open the right scenes again (#AFRO-ENDINGS1), fires and hits always end the game at 0 health, punches no longer destroy the level; diagnostics in the log; F2 cheat panel and settings; infotips; shared tools; intro like the other games; scenes numbered; unused assets to Not Used
```

### Description
```
ENDINGS (#AFRO-ENDINGS1, in the itch.io v2.0). The end screen loaded scenes by number, written before the logo became scene 0: Restart opened the Super Bad Ending, Menu the logo, View Ending the wrong ending. Now by name: Restart = Pre-Nivel 01, Menu = Menu, View Ending = Good (more than 100) / Super Bad (below 0) / Bad.
LEVEL RULES (#AFRO-GM1). GameManager no longer survives the level: no errors on Esc in the menus, every visit starts at 0 points.
PAUSE (#AFRO-PAUSE1, #AFRO-TIME1). Esc can no longer undo the end screen; no input while paused or with the cheat panel open; the menu no longer opens with the time stopped.
DEATH (#AFRO-DEATH1). Every hit goes through one place: health 0 is a game over at once (the campfires never ended the game; enemies did only sometimes).
HEALTH (#AFRO-HEALTH1). Hearts no longer take the health over 100.
SHOTS (#AFRO-SHOTS1). Punches destroyed anything, the floor and the goal too (level impossible to finish), with an error on every hit. Now Settings > Level > Shots Destroy (default: enemies and pickups, as v2.0 played); solid scenery stops the shot.
EXPLOSIONS (#AFRO-LEAK1). Removed when they are over (they stayed in the scene for good).
INTROS AND ENDINGS (#AFRO-ANYKEY1). One load only; the cheat key does not skip them.
SCENES (#AFRO-SCENES1). 00 - Osaka Studios ... 09 - Super Bad Ending, in play order; names read with or without the number.
INTRO (#OSAKA-INTRO2). The same intro as the other games: logo 1920x1080, fade to black on a skip, logo imported at 4096.
WEB (#AFRO-WEB1). The Itch Embed template, as in the other games: the game fills the itch frame.
DIAGNOSTICS (#AFRO-DIAG1). The shared [Diag] lines in the Console and the Player.log, plus the game's: hits, hearts, pickups, death, goal, win / game over with the score, shots, pause, menus, cheats.
CHEATS (#AFRO-CHEATS1). F2 in every build: win, game over, restart, god mode, full health, score +100 / -100 / 0, game speed, hide UI, go to scene.
SETTINGS (#AFRO-SETTINGS1). Cheat panel On / Off and key, Osaka Studios Skip, Shots Destroy; QA cheats in the Inspector.
INFOTIPS (#AFRO-TIPS1). Every field of the game's scripts has its infotip and every script its summary.
TOOLS (#AFRO-TOOLS1, #AFRO-SPRITE-PKG1). The shared checkers and tool windows and the Tools/ audit scripts, the same files as in the other games; Unity's built-in 2D Sprite package, which they need.
FONTS (#AFRO-FONT1). Arcade Classic, Barkentina 1 and Mana had this game's own GUIDs: now the shared ones.
BLAZER (#AFRO-BLAZER-MESH1). A dead mesh reference on its particles cleared (never drawn).
NOT USED (#AFRO-NOTUSED1). 37 files the build does not use moved to Not Used folders or renamed "(Not Used)"; 2 unused scripts to Scripts/Not Used; Logo 01 to Marketing/Logos. Nothing deleted.
Git: local tags v2.0-itch (the itch.io version) and pre-revision-2026-12-17.
```

### What to test, how to undo

`Revision-AfroPenguin-2026-12-17.md`, sections 8 (to test) and 1 (the "If it fails" column).

### Added 2026-12-18 (not in the text above)
- **#SCREEN-SHAPE1** (another session, 2026-12-18 about 00:20): `Assets/Scripts/GameScreenShape.cs` (the same file, byte for byte, in every small game) keeps the picture 16:9 on any screen, black bars instead of cut sides. Settings > **Screen**: Keep 16x9 Picture / **Exact 16x9** (default: the menus and backgrounds are 16:9 pictures) / Fill Screen (as before). Read through `SharedToolsProjectRuntime.ScreenShape`. Also in `ProjectSettings`: default window 1920 x 1080 (was 1024 x 768) and Force Single Instance on. Compiled and checked later on 2026-12-18 (Play test and before/after screenshots): see `Changelog-2026-12-18.md` and `Revision-Screen-Shape-2026-12-18.md`. If it fails: Settings > Screen = Fill Screen.
- **#XNAME-CLEAN3** The docs no longer name other games ("the other games", "the pillar games").
