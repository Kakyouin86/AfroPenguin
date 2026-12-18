# AfroPenguin: screen shape 2026-12-18 (16:9 picture, black bars, canvases on Expand) (#SCREEN-SHAPE1)

Leo, 2026-12-18: "las DIMENSIONES DE LA PANTALLA!!! ... esto de mantener la verticalidad". The rule of the other games (a fixed 16:9 picture with black bars, every canvas on Expand): what the player sees never changes with the screen's shape, and nothing is cut.

## What was wrong

- The level's HUD canvas (1920x1080) matched the height: on 4:3 / 16:10 its sides were cut, and the 3D view lost the sides (`Nivel 01 - 4x3 - before.png`).
- **The text screens (the three intros and the three endings) ran off the bottom on 4:3 and 16:10**: their canvases were laid out at 800x600, so a narrower screen wrapped the text into more lines than fit (it already happened in v2.0). Note (2026-12-18 review): the Intro 01 and Good Ending "before" screenshots are byte-identical to their "after" ones (they were taken with the fix already in), so they do not show this; only the Menu and Nivel 01 pairs show a before and an after.
- On 21:9 the menu's background did not reach the right side: the camera's default blue showed (`Menu - 21x9 - before.png`).
- The default window was 1024x768 (4:3).

## Done

- Screen Shape, default **Exact 16x9** (the menu background is a 16:9 picture).
- `06 - Nivel 01`: the HUD canvas on Expand.
- The 800x600 canvases (`01 - Menu`, the three intros, the three endings): reference **1066.6667 x 600**, the 16:9 shape of the other games' 1920x1080 (1920x1080 / 1.8). At 16:9 and wider the screen is identical to before (same scale); on a narrower screen the layout keeps its 16:9 width and gets taller, so the text fits. They were already Expand.
- Player Settings: default window 1920x1080, as the other games.

## How it works (#SCREEN-SHAPE1)

`Assets/Scripts/GameScreenShape.cs` (new, runtime; the same file in the three small games): it creates itself in Play, nothing to put in a scene. Once a frame it checks whether the screen size, the setting or the cameras changed; only then it sets the viewport (`Camera.rect`) of every camera that draws to the screen, and a hidden camera under them paints the bars black. It never touches a camera that renders to a texture or one whose viewport was set to something else in the scene. Every change is a `[Diag] EVENT [Screen]` line ("Shape Exact16x9 on 1920x1200: 16:9 picture 1920x1080 with black bars").

The setting: **Settings > Screen > Screen Shape** (enum, live in Play):

| Value | Narrower than 16:9 (16:10, 4:3, the 960x600 web frame) | Wider (21:9) |
|---|---|---|
| Keep 16x9 Picture | the 16:9 picture, black bars above and below | the whole screen, a little more at the sides |
| **Exact 16x9** (default in this game) | the 16:9 picture, black bars above and below | the 16:9 picture, black bars at the sides |
| Fill Screen | as before this change: the sides are cut | the whole screen |

The game's link to it: one line in `SharedToolsProjectRuntime.cs` (`ScreenShape`), which reads the game's settings.

**Canvases (#UI-EXPAND1):** every CanvasScaler of the game is now **Expand** (the rule of the other games). At 16:9 nothing changes; on a narrower screen the canvas gets taller instead of cutting the sides, and on a wider one wider instead of cutting top and bottom. Things anchored to the top or bottom edge sit at the real screen edge, so on a narrower screen an overlay HUD can sit over the top bar (the same accepted side effect as in the other games).

**Player Settings:** Force Single Instance on (as the other games: a second copy of the game does not open).

## Checks

- Compile (Unity 2020.3.49f1's compiler): runtime and Editor, 0 errors, 0 warnings.
- Screenshots, on a copy of the project (Unity in batch mode, the scenes rendered at 960x540, 960x600, 800x600 and 1260x540 as a screen draws them: each camera inside its viewport, the canvases at the scale the CanvasScaler gives that screen), before and after: `Docs/Screenshots/Screen-Shape-2026-12-18/`.
- Menu: `Menu - <shape> - before.png` / `after.png` (shapes: 16x9, 16x10, 4x3, 21x9)
- Intro 01: `Intro 01 - <shape> - before.png` / `after.png` (shapes: 16x9, 16x10, 4x3, 21x9)
- Nivel 01: `Nivel 01 - <shape> - before.png` / `after.png` (shapes: 16x9, 16x10, 4x3, 21x9)
- Good Ending: `Good Ending - <shape> - before.png` / `after.png` (shapes: 16x9, 16x10, 4x3, 21x9)
- Play test on the copy, every build scene: the component creates itself, every camera gets the 16:9 viewport with the bars camera under it, the `[Screen]` diagnostics line is written, 0 errors.
- Not checked: a real screen and a build (the batch Editor runs at 640x480; the screenshots imitate the screen). Fade screens were hidden in the screenshots (they start black and fade in Play).

## If it fails

- Settings > Screen Shape = **Fill Screen** brings back the old framing at once (no bars).
- Files changed: `GameScreenShape.cs` (new), `AfroPenguinSettings.cs` (the Screen field), `SharedToolsProjectRuntime.cs` (one line), 8 scenes (one line each), `ProjectSettings.asset`. `git show pre-revision-2026-12-17:<path>` for the old version of each.

## To test (Leo)

- [ ] Play in the Editor with the Game view at 16:9: as before, no bars.
- [ ] Game view at 16:10 (1920x1200) and 4:3: the same picture with black bars above and below; nothing cut.
- [ ] Game view at 21:9: black bars at the sides.
- [ ] Settings > Screen Shape, change it in Play: the bars change at once.
- [ ] A build on your 16:10 laptop, full screen: bars above and below, the whole picture.
