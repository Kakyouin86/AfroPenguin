# AfroPenguin: changelog 2026-12-24, shared tools, fonts, F2 panel, menus with keys and sounds, mouse pointer and music in memory

### Summary
```
Shared tools fixed, four new fonts, the F2 panel keeps its clicks and keys, the level music streams, Quit on the web goes back to the logo, the mouse pointer hides, no black screen while editing, menus with keys, gamepad and sounds, bigger pause and end screen (#TOOLS-FIX24 #BUILD-ALL12 #FONTS-EVEN1 #CHEAT-CLICK1 #CHEAT-INPUT1 #CHEAT-CLOSE2 #AUDIO-LOAD1 #WEB-EXIT1 #CURSOR-HIDE1 #EDIT-BLACK1 #SETTINGS-HIDE1 #AFRO-SCORE1 #EDITOR-PACKAGES1 #FONT-WARN1 #GIT-EOL1 #AFRO-MENUKEYS1 #SFX-RELEASE1 #AFRO-MENUSIZE1)
```

### Description

Everything done in this game in 2026, checked again, and what applies or not: [Curation-2026-12-24.md](Curation-2026-12-24.md).

**F2 panel.** While it is open the level goes on, but the game gets no mouse or keys.

- A click on the panel no longer reaches the menu behind it. Switching the input module off was not enough. (#CHEAT-CLICK1)
- The penguin, the pause, the logo and the "press any key" screens ask `BlocksGameInput`. (#CHEAT-INPUT1: `Jugador1.cs`, `GameManager.cs`, `CamaraPivote.cs`, `Golpe.cs`, `GolpeBlazer.cs`, `OsakaStudios.cs`, `ChangebtwScenes.cs`)
- The click or key that closes the panel does nothing in the game: it does not press what is under it, does not punch and does not skip a screen. (#CHEAT-CLOSE2)
- A score changed from the panel with the end screen up now shows there too; it kept the old number. Full health after the end says that the level is over. (#AFRO-SCORE1, `GameUI.cs`, `AfroPenguinCheatPanel.cs`)

**Music (#AUDIO-LOAD1).** The level song (5.5 MB) was unpacked whole in memory when the level opened. It now streams from the disk (Load Type). It sounds the same. The other sounds are short and stay as they were. (`Banjo Kazooie - Click Clock Woods (Winter).mp3.meta`)

**Quit on the web (#WEB-EXIT1).** A page cannot close itself, and Quit could leave it dead. It now goes back to the logo. On a computer it closes the game, as always. (`MenuUI.cs`)

**Menus with keys, gamepad and sounds (#AFRO-MENUKEYS1, #SFX-RELEASE1).** Leo: yes. The main menu, the pause and the end screen.

- One button is always lit: the one under the mouse or the one picked with W / S, the arrows or a gamepad. Enter, Space or the gamepad's first button presses it.
- Hover and click sounds: `UI Hover (On Hover 01) - 01.mp3` and `UI Confirm (Confirm 09) - 01.mp3`, in `Assets/Audio`. With the mouse the click is heard on release, together with the action. It is heard to its end when the scene changes, and Quit waits 0.4 seconds for it.
- Pause and end screen: the lit button is blue, as the main menu's buttons. Before, nothing changed under the mouse. In the main menu it is the same green as before.
- End screen: the keys work after 0.6 seconds. Space also jumps, and a jump at the last moment would press a button by mistake.
- Resume with Space does not make the penguin jump.
- **Fixed after the first commit (#MENU-KEYHELD1):** after Play or Resume with Enter or Space, Space no longer made the penguin jump, and the gamepad's first button did not punch. The key that pressed the button was never forgotten. Now it is watched every frame. The builds on itch.io never had it. (`MenuButtons.cs`)
- To change it: the `Menu Buttons` component of each screen (`Canvas` in `01 - Main Menu`; `PauseScreen` and `EndScreen` in `06 - Level 01`) has the first button, the wait and the two sounds. The colours are on each Button. The volume is in Settings > Menus > Menu Volume (0.7; 0 = silent).
- Files: `MenuButtons.cs` (new), `MenuUI.cs`, `Jugador1.cs`, `AfroPenguinSettings.cs` and the two scenes.

**Bigger pause and end screen (#AFRO-MENUSIZE1).** Leo: "es recontra chica esa pausa", "los menus agrandalos". The pause is 2.5 times as big and the end screen 2.2 times: box, buttons and letters together, by their Width, Height and Font Size (Scale stays at 1). The end screen is now in the centre; it was a little to the right and down. To change them: `PauseScreen` and `EndScreen`, in `06 - Level 01`.

**Spanish: Argentine (#ES-RIOPLATENSE1).** Leo: this game's story stays in Argentine Spanish, and so does the readme inside the Mac build. Only a missing word was added, in `02 - Intro 01`: "una pesada mochila **de** enemigos y vicios".

**Mouse pointer (#CURSOR-HIDE1).** In a build it hides when a key is used and comes back when the mouse moves or clicks. The pause, the end screen and F2 always show it. In the editor it always shows. Settings > Mouse > Mouse Pointer: Always Visible / Hidden With Keys / Hidden In Builds Only (default). (`MousePointer.cs`, new)

**Black screen while you edit (#EDIT-BLACK1).** `00 - Osaka Studios` was all black in the Scene and Game views, because of its fade picture. Now it is not drawn while you edit, and a click goes through it. In Play and in builds it is there as always; the scene did not change. Settings > Editor > Edit Mode Black Screens = Shown draws it again. (`Editor/EditModeBlackScreens.cs`, new)

**Settings hides what does nothing (#SETTINGS-HIDE1).** Cheat Panel Key while the panel is off, Fall Depth while a fall does nothing, the row of icons while the icons are hidden. The values stay. (`AfroPenguinSettingsEditor.cs`)

**Tools (#TOOLS-FIX24, #BUILD-ALL12).** Nine shared files brought up to date, the same as in every project. This game's copies had nothing of their own.

- **Build:** Cancel stops the whole run. A zip that could not be finished is deleted. If the preparation step fails half way, the project is put back. When it ends, Unity goes to Windows. (`BuildAllPlatformsTools.cs`)
- **Missing Reference checker:** says how many prefabs it could not open, and is green only when there were none.
- **Prefab Defaults checker:** a cancelled run no longer ends in the green "All match".
- **Find Asset References:** a cancelled search says so; Project Settings files are searched too.
- **Unused Asset Analyzer:** "safe to delete" is now "check before deleting"; it counts more places where an asset can be used.
- **Asset Renamer:** a clip dropped alone is renamed. It does not run in Play.
- **Sprite Settings checker:** pictures marked Not Used are listed.
- **Hierarchy colours:** a project without `Assets/Scenes` is searched in all of Assets.
- **Trailer Tools:** a comment only.

**Fonts (#FONTS-EVEN1).** Four new ones in `Assets/Fonts/Not Used`, with their shared GUIDs: Nintendo NES Font v2, display font Arcade, display font Big v2, display font Upright. The other 112 were already the same files.

**Kanit fonts (#FONT-WARN1).** The 18 Kanit files, none of them used, go from Character "Dynamic" to "ASCII default set": fewer yellow "scheduled for reimport" warnings when Unity switches to Web and back.

**Unity packages (#EDITOR-PACKAGES1).** Version Control 2.0.4 > 2.0.7 and JetBrains Rider 3.0.21 > 3.0.36, both only for the editor. TextMeshPro stays at 3.0.6 and keeps its arrow in the Package Manager. To undo: put back the two files of `Packages`.

**Git (#GIT-EOL1).** `.gitattributes`: git keeps the line endings of text files even.

### Checked

In a separate copy, Unity 2020.3.49f1. The project was then compared with it: the same files.

- It compiles with no errors and no warnings, as for a Windows and a Web build.
- **Play, 0 errors:** F2 blocks the menu while it is open and in the frame it closes, then the input comes back. The music streams, stops in the pause and goes on after it. A speed picked with F2 in the pause does not start the game. Win, fall out of the level, the Good and Super Bad endings by score, PreLoad to the level.
- **Menus, with simulated keys and mouse, 0 errors:** what is lit, up and down, the sounds, the click on release and across the scene change, Resume, the wait of the end screen, F2 over the menu.
- **The keys after a menu (#MENU-KEYHELD1), simulated:** Enter on Play and on Resume, then Space jumps and the gamepad punches; Space held from Resume does not jump until it is let go. Without the fix the same test fails.
- **Pause and end screen:** every text fits its button, seen at 16:9 and 4:3.
- **Story texts:** no letter missing and none over "click para cont.", at 16:9, 16:10 and 4:3.
- **Logo scene:** the black picture is not drawn while editing, Shown draws it again, and the scene stays unchanged.
- **Two suspicions measured and discarded:** the turning and the jump are the same at 30, 60 and 144 frames a second, and an enemy that walks into a penguin that stands still does hurt it.

**Not checked:** a real mouse, keyboard or gamepad (Resume with Space without a jump needs a real key), and a build (Quit on the web, the pointer).

### If something fails

- Music that cuts or starts late: the song's Load Type back to Decompress On Load.
- Pointer: Settings > Mouse Pointer = Always Visible.
- Anything else: `git checkout HEAD -- <file>` before the commit.

### Last review, the same night (#LAST-REVIEW1)

The whole change and all the game's scripts read again. No bug found in the level, the menus or the F2 panel. Only texts were wrong:

- **Pause Screen**, infotip of the `Game UI` component: it said Resume and Menu; the pause also has Restart. (`GameUI.cs`)
- Two code comments of the F2 panel: a level opened from Go to scene starts again with 0 points, and what the camera draws is the main menu, not the HUD. (`AfroPenguinCheatPanel.cs`)

**Checked** in a copy, Unity 2020.3.49f1: 0 errors on compiling; Play from the logo through the menu, the three intros and PreLoad to the level with simulated keys, 0 errors. Space jumps after Play, after Resume and after Restart.

**Not proven, needs a real keyboard:** see 1.

**To test (Leo)**

1. In the level hold D, press Esc, let go of D, click Resume. The penguin should not turn by itself. If it turns a little, tell the assistant: Unity does not refresh that key's value while the game is stopped.
2. Esc: Resume, Restart and Menu, each one does what it says.
