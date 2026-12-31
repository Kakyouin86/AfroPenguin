# AfroPenguin: documentation

**Spanish of this game: Argentine (voseo)**, the Mac readme of the build too. Confirmed by Leo, 2026-12-25 (#ES-REGISTER1): do not make it neutral.

Unity 2020.3.49f1. The project is at the root of the repo.

| Document | What it is |
|---|---|
| [Changelog-2026-12-16.md](Changelog-2026-12-16.md) | Project at the root, fonts, marketing, build tool; what to test and how to undo |
| [Changelog-2026-12-16b.md](Changelog-2026-12-16b.md) | Five more fonts, "(Not Used)" (#FONTS-SYNC3) |
| [Changelog-2026-12-16c.md](Changelog-2026-12-16c.md) | Unity 2020.3.27f1 > 2020.3.49f1, the security fix (#UNITY-2020-49) |
| [Changelog-2026-12-16d.md](Changelog-2026-12-16d.md) | Icons to Leo's pages; credits with Osaka Studios; identifier and names (#SOCIAL1, #CREDITS-LEO2, #APP-ID1) |
| [Changelog-2026-12-16e.md](Changelog-2026-12-16e.md) | Icons of the menu chosen in the settings, version 3.0 on the screen: which ones, their order and their links; live outside Play too (#SOCIAL-ROW1, #SOCIAL-LIVE1, #VERSION-LABEL1) |
| [Revision-Console-Cleanup-2026-12-16.md](Revision-Console-Cleanup-2026-12-16.md) | The console cleanup (#CONSOLE-CLEAN1), file by file |
| [Changelog-2026-12-17.md](Changelog-2026-12-17.md) | Revision: end screen buttons open the right scenes again, every hit can end the game, punches no longer destroy the level, diagnostics in the log, F2 cheat panel, settings, infotips, shared tools, intro, numbered scenes, Not Used (#AFRO-*) |
| [Revision-AfroPenguin-2026-12-17.md](Revision-AfroPenguin-2026-12-17.md) | The revision in detail: every finding, what was done, how it was checked and what to do if it fails |
| [Changelog-2026-12-18.md](Changelog-2026-12-18.md) | Screen shape: the same 16:9 picture on every screen, black bars where it does not fit, canvases on Expand (#SCREEN-SHAPE1) |
| [Changelog-2026-12-18b.md](Changelog-2026-12-18b.md) | Review of the revision: shots that can hit (only once the punches are turned on, see 18c), falling out of the level is a game over, cheat jump from the pause, Play's default scene (#AFRO-SHOTS2, #AFRO-FALL1, #AFRO-CHEATS2, #AFRO-SCENES2) |
| [Changelog-2026-12-18c.md](Changelog-2026-12-18c.md) | Second review, the whole game: the punches are off in the level (since v1.0), shots ready for when they are on; duplicate mountains off; terrain drawn instanced (#AFRO-PUNCH-OFF1, #AFRO-PERF1) |
| [Changelog-2026-12-18d.md](Changelog-2026-12-18d.md) | Scenes renamed in English (Main Menu, PreLoad, Level 01), the Osaka logo keeps its shape, web size 960 x 540; Leo's decisions (#AFRO-SCENES3, #AFRO-LOGO1, #AFRO-PROJECT1) |
| [Changelog-2026-12-18e.md](Changelog-2026-12-18e.md) | Missing references and animations checked: nothing broken in the build; 12 unused font assets out of Resources (about 3 MB less in every build); TMP line-breaking files back; audit_animators fix (#AFRO-FONTS1, #AFRO-TMP1, #TOOLS-ANIM1) |
| [Changelog-2026-12-18f.md](Changelog-2026-12-18f.md) | Story texts of Intro 01 and the three endings off the screen edges (#AFRO-TEXT-MARGIN1) |
| [Changelog-2026-12-18-Screenshots.md](Changelog-2026-12-18-Screenshots.md) | itch.io screenshots in 16:9, 1920 x 1080: menu, level, two intro cards, the Good Ending (#AFRO-SHOTS1) |
| [Changelog-2026-12-18-Parity.md](Changelog-2026-12-18-Parity.md) | Web Gzip + fallback and memory 32 like every game; README Marketing section (#WEB-GZIP1, #WEB-MEM1, #MARKETING-README1) |
| [Changelog-2026-12-18-User-Settings.md](Changelog-2026-12-18-User-Settings.md) | Unity's UserSettings folder (this computer's editor preferences) ignored by git, as in every other game (#GIT-USERSETTINGS1). |
| [Changelog-2026-12-18-Itch.md](Changelog-2026-12-18-Itch.md) | itch.io: v3.0 up (v2.0 hidden), frame 960 x 540, 16:9 screenshots, Last update December 18, devlog 01 (#ITCH-UP5) |
| [Changelog-2026-12-18-Itch-b.md](Changelog-2026-12-18-Itch-b.md) | Main menu without the W.I.P. badge (#AFRO-WIP1); Screenshot 02 under 3 MB; old v2.0 files deleted from itch, 2021 screenshots deleted (#ITCH-UP6) |
| [Changelog-2026-12-18-Itch-c.md](Changelog-2026-12-18-Itch-c.md) | itch.io: 7 gameplay screenshots, no menu and no ending; files renumbered to the page order (#ITCH-SHOTS7) |
| [Changelog-2026-12-18-Arcade-Tall-Font.md](Changelog-2026-12-18-Arcade-Tall-Font.md) | Arcade Tall 6x11: an original tall, outlined arcade bitmap font (TextMeshPro) in the Fonts folder, plus its generator `Tools/arcade_tall_font.py`; nothing uses it yet; the Bitmap Colored shader it needs added (#ARCADE-TALL-FONT1) |
| [Changelog-2026-12-19-Itch.md](Changelog-2026-12-19-Itch.md) | itch.io: tonight's builds uploaded in place, no devlog (#ITCH-UP9) |
| [Changelog-2026-12-24.md](Changelog-2026-12-24.md) | Shared tools up to date, four new fonts, the F2 panel keeps its clicks and keys, the level music streams, Quit on the web goes back to the logo, the mouse pointer hides in builds, no black screen while editing, menus with keys, gamepad and sounds, bigger pause and end screen (#TOOLS-FIX24, #BUILD-ALL12, #FONTS-EVEN1, #CHEAT-CLICK1, #CHEAT-INPUT1, #CHEAT-CLOSE2, #AUDIO-LOAD1, #WEB-EXIT1, #CURSOR-HIDE1, #EDIT-BLACK1, #SETTINGS-HIDE1, #AFRO-SCORE1, #EDITOR-PACKAGES1, #FONT-WARN1, #GIT-EOL1, #AFRO-MENUKEYS1, #SFX-RELEASE1, #AFRO-MENUSIZE1) |
| [Changelog-2026-12-25.md](Changelog-2026-12-25.md) | The gamepad and the phone vibrate; the glow of the campfires fades on the ground; the health bar inside its frame and the score with a black outline; nine pictures for the page; version 3.01 (#VIBRATE1, #AFRO-FIRE-SOFT1, #AFRO-HUD1, #SHOTS-NEW1, #VERSION-01) |
| [Changelog-2026-12-27-File-Names.md](Changelog-2026-12-27-File-Names.md) | One file, one name: the files renamed so that the same file is called the same everywhere (#ONE-NAME1) |
| [Changelog-2026-12-27.md](Changelog-2026-12-27.md) | No diagnostics in the browser of a phone (#DIAG-PHONE1) |
| [Changelog-2026-12-26.md](Changelog-2026-12-26.md) | Last full pass: the penguin walks with the gamepad stick; the web page with the game's icon, the sound in Safari and a notice on phones; sharper pictures in the menu and the endings; no turning by itself after a pause; barrels and boxes at 2048, a smaller web download; a square icon for the program; the pause by itself when the web page is hidden; a click anywhere outside closes the F2 panel; a stick or key held since before does not choose or jump (#AFRO-STICK1, #WEB-ICON1, #WEB-SOUND1, #WEB-PHONE1, #AFRO-PICTURES1, #AFRO-DEADCALL1, #AFRO-TURN1, #AFRO-BARRELS1, #AFRO-ICON1, #AUTO-PAUSE1, #CHEAT-CLOSE3, #MENU-STICKHELD1, #AFRO-HELD1); silence while the web page is hidden (#WEB-SOUND3) |
| [Changelog-2026-12-28.md](Changelog-2026-12-28.md) | A faster first Play after a change (#PLAY-FAST1); The game on a phone, with fingers: a stick or arrows, jump and pause (#TOUCH1, #TOUCH-SWAP1); a loading bar that only goes forward (#WEB-BAR1, #WEB-BAR2, #WEB-FOR-PHONES1); the F2 panel without capitals (#F2-CAPS1); no hover sound with fingers (#FINGER-HOVER1); a press that is seen, a blink while the sound of a button that changes the scene is heard (#MENU-PRESS1, #MENU-BLINK1), every button blinks (#MENU-BLINK2), and a sound when the pause opens and closes (#PAUSE-SOUND1), another sound when a button is pressed (#MENU-CONFIRM1); a big download is announced on phones (#WEB-HEAVY1); a tap made while loading does not skip the logo (#OSAKA-EARLYTAP1), the notes of the first screen of one size (#WEB-TEXTSIZE1); on a phone one tap skips the logo, from its first moment (#OSAKA-ONETAP1, #OSAKA-FINGER1); the short sounds are whole on an iPhone (#WEB-SHORTSFX1); an iPhone in silent mode no longer mutes the game (#WEB-RINGER1); the level is lighter on a phone (#PHONE-SPEED1); the page for phones, with its languages (#WEB-FULL1, #WEB-LANG1); the public texts up to date (#DEVLOG-UPDATE1); the infotips up to date (#INFOTIPS2); everything looked at once more, phone fixes only on phones (#REVIEW-ALL1, #STUTTER-CAP2, #GUI-OPEN1); only this game in its notes (#ONLY-THIS-GAME1) |
| [Changelog-2026-12-30.md](Changelog-2026-12-30.md) | The phone work read again, line by line: two fingers are not a punch, a browser that refuses the sound still loads the game, and what is known and left (#REVIEW-PHONE1); afternoon: the touch stick no longer flips when another finger comes down (#STICK-JUMP1); evening: the hurt animation lasts 1.2 s and then walking, jumping and the rest take over (#HURT-THEN-MOVE1), a heart gives 40 health, and the intro says "+40 Vida" (#HEART-40); the archive copies in Project Files & Misc named with version and date (#ARCHIVE-NAMES1); 2026-12-31: screenshots named `<Game> - Screenshot - NN` in every repository (#SHOT-NAMES1); the itch short description saved in `Itch Short Description.txt` (#PROFILE-ORDER1) and its English fixed; an extra trailer line taken out of every commit message, old and new commit numbers in `Commit-Hash-Map-2026-12-31.txt` (#HISTORY-CLEAN1); the GitHub About saved in `Marketing/GitHub About.txt` (#GITHUB-ABOUT1); notes reworded with no tool names (#NOTES-CLEAN1); the "(next build)" page text renamed to the live name and the older texts to Not Used; the itch.io page checked against the new builds (#ITCH-OLD-OUT1) and its fullscreen button turned on; the devlog links complete and the devlog notes up to date (#ITCH-FIX1); the archive copy outside the repo brought up to date (#ARCHIVE-UPDATE1) |
| [Curation-2026-12-24.md](Curation-2026-12-24.md) | Everything done in 2026, checked one by one; what was added, what was left as it is, what Leo decided |
| [Revision-Screen-Shape-2026-12-18.md](Revision-Screen-Shape-2026-12-18.md) | The screen shape in detail, with before/after screenshots (`Screenshots/Screen-Shape-2026-12-18`) |
| [Rescaled-Assets-2026-12-26.md](Rescaled-Assets-2026-12-26.md) | Every picture drawn re-scaled (a scale that is not 1), one by one: its scale, its final PPU and where it is |
| [Transform-Scale-Audit-2026-12-18.md](Transform-Scale-Audit-2026-12-18.md) | Which objects have a scale that is not 1, and how to fix them |

## Scenes

Numbered in play order, as in the other games: `00 - Osaka Studios`, `01 - Main Menu`, `02 - Intro 01` to `04 - Intro 03`, `05 - PreLoad`, `06 - Level 01`, `07 - Good Ending`, `08 - Bad Ending`, `09 - Super Bad Ending`. The names typed in scenes (Next Scene, Scene To Load, Scene Name) use the name WITHOUT the number ("Level 01"): `AfroPenguinScenes` finds the scene either way. No code loads a scene by its number.

## Settings

**Tools > AfroPenguin Settings** (`Assets/Resources/AfroPenguinSettings.asset`). Every option has an infotip: rest the mouse on its name. "Restore Defaults" at the top puts the values of the code back.

- **Screen > Screen Shape:** how the picture fits a screen that is not 16:9: Exact 16x9 (default: the 16:9 picture, black bars where it does not fit), Keep 16x9 Picture (bars only on narrower screens), Fill Screen (no bars, the sides are cut). Live in Play.
- **Cheat panel:** On / Off and its key (F2). On in every build, release too; Off for a build without cheats.
- **Osaka Studios logo:** how it can be skipped (key, button or click / key or button only / no skip).
- **Level > Shots Destroy:** what a punch destroys once the punches are on (off in the level since v1.0): Enemies Only (default), Enemies And Pickups, or Everything As V2 (the scenery and the goal too, as the v2.0 code asked; in v2.0 the punches never hit anything, #AFRO-SHOTS2).
- **Level > Fall Out Of Level / Fall Depth:** falling under the level is a game over (default) or nothing (as v2.0); how far under the terrain it counts (20) (#AFRO-FALL1).
- **Menus > Menu Volume:** the hover and click sounds of the main menu, the pause and the end screen, and the two of the pause (0.7; 0 = silent). The sounds and the first lit button are on the `Menu Buttons` component of each screen.
- **Touch:** the buttons for fingers, on a phone or tablet only: On / Off, their size and how much they are seen.
- **Pause > Pause Open Sound / Pause Close Sound:** what is heard when the pause opens and closes with its key. Empty = silent.
- **Pause > Pause When Hidden:** On (default) = in a browser the level pauses by itself when its page is hidden (another tab or app, a call, a locked screen); a click outside the game does not pause it. Off = it goes on as soon as the page is seen again.
- **Mouse > Mouse Pointer:** Hidden In Builds Only (default: it hides when a key is used, comes back with the mouse), Hidden With Keys (in the editor too), Always Visible. The pause, the end screen and F2 always show it.
- **Social icons:** Shown or Hidden; which ones, their order and links.
- **Editor > Edit Mode Black Screens:** Hidden (default) = the black fade picture of the logo scene is not drawn while you edit. Play and builds do not change.
- An option that does nothing right now is not shown (Fall Depth when a fall does nothing); its value stays.
- Under the settings, **QA cheats (Play only)**: the same buttons as the F2 panel.

## Cheat panel (F2)

F2 in Play (Editor or any build) opens it; F2, Esc or a click outside closes it. While it is open the level goes on but the game gets no mouse or keys: the penguin waits. Level (win, game over, restart), Penguin (god mode, full health), Score (+100, -100, 0: to see each ending), game speed x0.25 to x6, hide UI, go to scene. Rest the mouse on a button to see what it does.

## Diagnostics (the log)

Everything that helps to find a bug is written as `[Diag]` lines: start (version, platform, screen), scenes, every hit (what hurt the penguin, health left), hearts, pickups (score), death, goal, win / game over with the score, shots, pause, menu buttons, every cheat, focus lost / back, timeScale changes, slow frames, every error with its context and, when Play stops or the game closes, a summary.

- **Tools > Diagnostics** turns it on / off (on by default); **Tools > Diagnostics Settings** chooses what is written.
- In the Editor: the Console and `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
- In a build, the Player.log: Windows `%USERPROFILE%\AppData\LocalLow\Osaka Studios\AfroPenguin\Player.log`, Mac `~/Library/Logs/Osaka Studios/AfroPenguin/Player.log`, Linux `~/.config/unity3d/Osaka Studios/AfroPenguin/Player.log`. The web build writes to the browser's console (F12).

## Tools

The shared tools, the same files as in the other games (the pillar games are the reference; never edit them here: what belongs to this game is in `SharedToolsProject.cs` and `SharedToolsProjectRuntime.cs`):

- **Tools > Checkers:** Animation, Animation Event, Missing Reference, Missing Script, Prefab / Scene Defaults, Scene Integrity, Sprite Pivot, Sprite Settings. Each one can run by itself when Play starts (the check mark) or now ("Run ... Now").
- **Tools > Asset Renamer, Create Animated Effect Object, Find Asset References, Missing Scripts Cleaner, Sorting Layer Checker, Sprite Sheet Slicer, Trailer Tools, Unused Asset Analyzer.**
- **GameObject > Hierarchy Color:** colours for the Hierarchy.
- **`Tools/` (outside Unity, read-only checks):** `python -I Tools/audit_scene_data.py .` (missing assets, scripts, sprites, layers), `audit_dead_guids.py` (references to files that do not exist), `audit_animators.py` and `audit_anim_bindings.py` (animations). Their findings in the bought packs (`Package Manager Assets`) and the TextMesh Pro examples are not ours.

## Make a build

**Tools > Build: All Platforms**, or one platform at a time. Check name and version in the window, then Build. The folders and the zips for itch.io come out in `Builds/` (git ignores it).

- The Mac build carries "Mac Users - How To Solve Unity Export Errors (Grant Permissions).txt" next to the .app and in the zip. Nothing to copy by hand.
- `Assets/Scripts/Editor/BuildAllPlatformsTools.cs` is the same file in every project. A change to it goes to all of them. What belongs to this game (default name, output folder, scenes) is in `SharedToolsProject.cs`, next to it.

## The web page

`Assets/WebGLTemplates/Itch Embed` is the page around the web build (`index.html`, and the icons in `TemplateData`).

- **On a computer** the game loads by itself and fills the frame.
- **On a phone or a tablet** the page waits for a tap (TAP TO PLAY, in the language of the phone) and says that the game was designed for desktop first. The game has a stick, or arrows, and buttons for fingers (#TOUCH1).
- **Icons:** `favicon.ico` (the browser's tab) and `apple-touch-icon.png` (the home screen of an iPhone or iPad).

## Marketing

The itch.io page: https://osakastudios.itch.io/afropenguin. `Marketing/` holds this game's material and is the source of truth (a backup of every page lives in the studio's marketing backup):

- `Itch.io Covers`: the 630 x 500 cover itch.io shows, its 1260 x 1000 master and the original art
- `Itch.io Page`: the page texts (`Description (itch).html` = what is live since the new builds; the texts before it are in `Not Used`, #ITCH-OLD-OUT1), header, background, theme and section headers
- `Itch.io Screenshots`: the page screenshots, 16:9, 01 to 09 (the ones they replaced are in `Not Used`)
- `Itch.io Devlogs`: the devlogs, posted or not (each one says it at the top)
- `Logos`: the game's logos; Logo 03 is the icon of the program
- `Mac Fix (Unsigned Apps).txt`: what to answer a player whose Mac says the app is damaged

When the page changes on itch.io, change it here too (and the backup).

## Fonts

- 116 fonts, the same files in every project. This game uses Barkentina 1, Arcade Classic and Mana, in `Assets/Fonts`. The rest are in `Assets/Fonts/Not Used`.
- A font or text atlas nothing uses ends in "(Not Used)". When the game starts to use one, take the suffix off and move it, always with its `.meta`.
- The file of *New Super Mario Font U* is missing (source of the atlas `Super Mario Bros 1 Font`). Its texts look right; it is only needed to add letters.
- A new font goes to every project, as "(Not Used)" where it is not used.
- Licences: `Assets/Fonts/Licenses`. Not every font has one: check before using a new one in a build.

## Assets nothing uses

They are never deleted: they go to a `Not Used` folder next to where they were, with "(Not Used)" in the name and their `.meta`.
