# AfroPenguin: revision 2026-12-17 (bugs, diagnostics, cheats, settings, tools, scenes)

Leo, 2026-12-17: update the old games. "Revisar bugs, escapes, posibles problemas de codeo. Infotips en los codigos. Migrar todas las tools que apliquen. DIAGNOSTICOS!!! guardar todo en los log. Despues revisar los Not Used y missing y animaciones rotas", "f2, settings, cheats! Eso tambien", the intro like the other games' and scenes renamed like the other games. Then: the three pillar games are the reference, and the small games are updated from them. This is the third of the three old games; everything shared was taken from the second, whose shared files are the same as the pillar's in the same Unity.

**Before touching anything:** two local git tags (not pushed): `v2.0-itch` = the version on itch.io (`9b28f13`), `pre-revision-2026-12-17` = the repo just before this revision (`f6cd25d`). To see or take back any file as it was: `git show pre-revision-2026-12-17:<path>` (with the old name for a renamed scene, e.g. `"Assets/Scenes/Nivel 01.unity"`).

## 1. Bugs found and fixed

| # | What was wrong | Done | If it fails |
|---|---|---|---|
| #AFRO-ENDINGS1 | **The end screen's buttons opened the wrong scenes (in the itch.io v2.0).** `GameUI` loaded scenes by their number in Build Settings (7, 0, 4, 5, 6), written before the Osaka Studios logo became scene 0. Since then every number pointed one scene too early: **Restart** opened the *Super Bad Ending*, **Menu** opened the logo again, **View Ending** with more than 100 points opened *Intro 03*, and the other two endings were swapped (below 0 = *Bad*, 0 to 100 = *Good*). Confirmed against the build order of the commit before the logo (`5e56d0e`). | The buttons name the scene (`AfroPenguinScenes`): Restart = Pre-Nivel 01, Menu = Menu, View Ending = **Good** (more than 100) / **Super Bad** (below 0) / **Bad** (0 to 100), as in v1. One load per button. Play test: score 200 → Good Ending, -100 → Super Bad Ending, 0 → Bad Ending, Restart → Pre-Nivel 01, Menu → Menu. | `git show pre-revision-2026-12-17:Assets/Scripts/GameUI.cs` |
| #AFRO-GM1 | **The level's rules lived on after the level.** `GameManager` was `DontDestroyOnLoad`: back in the menu, the intros or an ending, Esc still "paused" (time stopped, then an error every press: no music and no pause screen there), and a new game started with the old score. | One `GameManager` per level, made in the level, gone with it; every visit starts at 0 points. The goal always wins (the game has one level; v2.0 asked whether the level was the last scene of Build Settings, true only while it stayed last). Play test: no `GameManager` in the menu or the endings; a new visit has score 0. | `git show pre-revision-2026-12-17:Assets/Scripts/GameManager.cs` |
| #AFRO-PAUSE1 | **The end screen could be undone.** Esc on the You Win / Game Over screen toggled the pause: twice and the time ran again behind the end screen (the penguin could walk). Restart / View Ending used the same toggle. The penguin jumped, punched and the camera turned while paused or with the cheat panel open (a click on the panel punched). Esc that closed the cheat panel also paused. | Esc does nothing after the win or the game over, nor while the cheat panel is open. Resume is an explicit "resume". No input (walk, jump, punches, mouse camera) while paused, after the end, or with the panel open. Play test: Esc after a game over leaves it paused = false, timeScale 0. | `git show pre-revision-2026-12-17:Assets/Scripts/GameManager.cs` (and `Jugador1.cs`, `Golpe.cs`, `GolpeBlazer.cs`, `CamaraPivote.cs`) |
| #AFRO-TIME1 | The end screen's **Menu** loaded the menu with the time still stopped (timeScale 0). | Every button sets the time running before it loads; the menu, the pre-level screen and `GameManager` set it too. Play test: timeScale 1 after every button. | `git show pre-revision-2026-12-17:Assets/Scripts/GameUI.cs` |
| #AFRO-DEATH1 | **Health could reach 0 with no game over.** The game over was checked only when the penguin touched an enemy AND its health was already 0: Unity runs the two objects' trigger code in any order, so the hit that took the health to 0 often did not end the game. The **campfires** never did: the health went below 0 and the penguin went on. | Every damage goes through `Jugador1.TakeDamage` (enemies, AFIP inspector, fires); health 0 = game over at once, whatever hurt it. Play test: fires hit until death → health 0, "Game Over", timeScale 0. | `git show pre-revision-2026-12-17:Assets/Scripts/Jugador1.cs` (and the three `Damage*.cs`) |
| #AFRO-HEALTH1 | **Hearts took the health over 100** (98 + 5 = 103), and then a heart never counted it as full again. The heart sound and the healing were decided in two scripts that ran in any order. | Health stays between 0 and Max Health; one place (`Jugador1.PickHeart`) heals, plays the sound and says whether the heart goes away. Play test: 60 + heart = 65, heal 1000 = 100, a heart at full health stays. | `git show pre-revision-2026-12-17:Assets/Scripts/DarVida.cs` |
| #AFRO-SHOTS1 | **(2026-12-18 review: wrong reading. In v2.0 the shots never hit anything, no Rigidbody anywhere, so this code never ran; the "99 / 171" below counts what the rule would say, not real hits. Shots made able to hit by #AFRO-SHOTS2 (18b), but the punch components are off in the level since v1.0, so nothing is spawned in play: #AFRO-PUNCH-OFF1, Changelog-2026-12-18c.)** **The punches destroyed the level.** A shot destroyed ANYTHING it touched but the penguin: platforms, floor pieces, the roof and **the goal** (shooting the goal made the level impossible to finish). It asked for a tag "Escena" that does not exist: an error in the Console on every hit. The punch shot has no explosion and asked to create one anyway: another error on every punch that hit. | New setting **Level > Shots Destroy** (enum): **Enemies And Pickups** (default: enemies, fires, coins, notes, hearts, cigarettes, beer, as v2.0 played), **Enemies Only**, **Everything As V2** (v2.0, the scenery and the goal too). Solid scenery stops the shot (nothing destroyed); the penguin, the goal and other triggers let it through. No undefined tag; no explosion asked for when there is none. Play test (default): 99 things a shot destroys, 171 that stop it, the goal lets it through. | Settings > Shots Destroy = Everything As V2. |
| #AFRO-LEAK1 | **Every explosion stayed in the scene for good** (none of its particle systems ends itself): the blazer, which shoots fast, piled them up. | The explosion is removed when its particles are over. Play test: the blazer explosion (5 particle systems) gone after 5.0 s. | `git show pre-revision-2026-12-17:Assets/Scripts/GolpeCompoBlazer.cs` |
| #AFRO-ANYKEY1 | The intros and endings ("press any key"): a click pressed the button AND counted as a key, so the next scene was asked for twice, and every further key asked again while it loaded. The cheat key changed the scene too. | The same script as the other small games': one load only; the cheat key and presses on the open panel do not count. | `git show pre-revision-2026-12-17:Assets/Scripts/ChangebtwScenes.cs` |
| #AFRO-SCENES1 | Scene names without their build number. `LoadAfterTime` (Pre-Nivel 01) asked for the level again every frame until it opened. The menu's Play could load twice. | Scenes renamed in play order, as in the other games: `00 - Osaka Studios`, `01 - Menu`, `02 - Intro 01`, `03 - Intro 02`, `04 - Intro 03`, `05 - Pre-Nivel 01`, `06 - Nivel 01`, `07 - Good Ending`, `08 - Bad Ending`, `09 - Super Bad Ending` (the endings were before the pre-level screen; now the build follows the game). Same GUIDs, `.meta` moved with them; Build Settings follow. `AfroPenguinScenes` reads every name with or without its number, so the names typed in the scenes ("Intro 02", "Nivel 01", "Menu") did not change. One load only in `LoadAfterTime` and `MenuUI`. | Rename back (with the `.meta`) and fix Build Settings. |
| #OSAKA-INTRO2 | The intro was not like the other games' (logo bigger than the screen on a canvas that cut the sides; a skip cut to the menu at once). | `00 - Osaka Studios` is now the same scene as in the other games: logo 1920x1080, canvas Expand, a skip fades to black in half a second, the "Yooo" fades with the picture. Next Scene = `01 - Menu`. The logo picture is imported at 4096 (it was blurry at 2048). Skip choice in the settings (#OSAKA-SKIP3, default as before). | `git show pre-revision-2026-12-17:"Assets/Scenes/Osaka Studios.unity"` |
| #AFRO-WEB1 | The web build used Unity's **Default** template: a fixed box with Unity's bar under it, which comes out cut on itch.io. | `Assets/WebGLTemplates/Itch Embed` (the same files as in the other games: the game fills the itch frame, no Unity bar) and Player Settings > WebGL > WebGL Template = **Itch Embed**. The next web build uses it. | Player Settings > WebGL > Resolution and Presentation > WebGL Template = Default. |
| #AFRO-BLAZER-MESH1 | The blazer shot's "Rayo" particles pointed at a mesh that was never in the repo (found by the Missing Reference Checker). They draw flat (Billboard), so the mesh was never used. | Reference cleared (`{fileID: 0}`): nothing changes on screen. | `git show` the prefab line back. |
| #AFRO-MUSIC1 | `MusicControl` assumed its three songs were always set (an error if one was empty). | Null-safe; the read-outs say which song plays. | — |
| #AFRO-QUIT1 | Menu > Quit did nothing in the Editor. | Stops Play in the Editor (as in the other games). In the web build it still does nothing (the browser does not let a page close itself). (2026-12-24 #WEB-EXIT1: it now goes back to the logo.) | — |
| #AFRO-SPRITE-PKG1 | The shared Editor tools need Unity's built-in **2D Sprite** package (Sprite Editor), which every other project has. | `Packages/manifest.json`: `"com.unity.2d.sprite": "1.0.0"` (built into Unity, nothing to download; one line). Unity adds it to `packages-lock.json` the first time it opens. | Remove the line. |

**Performance:** the explosions that stayed in the scene (#AFRO-LEAK1, the only thing that grew while playing); `LoadAfterTime` asking for the level every frame; the error lines on every punch (#AFRO-SHOTS1); `GameManager` asking `FindObjectOfType` for the music only when the pause, the win or the game over happen (as before). Nothing else runs every frame but the penguin, the camera, the coins / enemies moving and the health bar.

**Ways out of the level ("escapes"):** measured in Unity on a copy: the terrain is 600 x 600 and four invisible walls 600 high close it on every side (the `Invisible Wall` object of Nivel 01, solid, active). From the penguin's start, the goal, four enemies and six pickups, rays in 16 directions all hit something before the edge, and every point has ground under it. Not tested by walking into every corner.

**Checked and not changed** (they work; changing them would change the game):

- The mouse camera multiplies the mouse by the frame time, so the turning feels slower at a high frame rate. Changing it would change the feel; left as it is.
- The Spanish names of the fields (`Velocidad`, `Daño`, `Energía` …) stay: renaming them would lose the values set in the scenes. Their infotips are in English.
- `MusicControl`'s odd braces (harmless) were cleaned when the file was rewritten.

## 2. Diagnostics (#AFRO-DIAG1)

The shared diagnostics (`Assets/Scripts/Diagnostics/GameDiagnostics.cs` + `GameDiagnosticsSettings.cs`, the same files as in the other games): they create themselves in Play, nothing to put in a scene. Everything goes to the Console and the log as `[Diag]` lines: start (game version, Unity, Editor / build, platform, screen, quality), scenes loaded, timeScale changes, focus lost / back, screen changes, slow frames, every error with its context (repeated ones counted), and a summary when Play stops or the game closes.

The game's own lines (`GameDiagnostics.Event`):

- `[Level] Nivel 01 started`, `[Level] Goal reached`, `[Level] Win: score N`, `[Level] Game over: score N`.
- `[Player] Hit by '<object>': -N, health N` (or "ignored, God mode"), `[Player] Heart +N, health N`, `[Player] Died (<why>)`.
- `[Score] <pickup> +N: score N` for every coin, note, cigarette and beer.
- `[Shot] Destroyed '<object>'`.
- `[Pause] Paused / Resumed`, `[Menu] Play / Quit / Restart / Menu / View Ending (score N) > <scene>`, `[Menu] <screen> > <next>` on the intros and endings, `[Logo] Skipped`.
- `[Cheats] …` for every cheat.

Tools > Diagnostics turns it on / off (on by default); Tools > Diagnostics Settings chooses what is written. Where the log is: README, "Diagnostics".

## 3. Cheat panel F2 + settings (#AFRO-CHEATS1, #AFRO-SETTINGS1)

`AfroPenguinCheatPanel.cs`: the same panel, look and behaviour as the other games' (top left, dark, yellow titles, green ON switches, hover explanation, scene list on the right, F2 / Esc / click outside closes it, every build, release too). It spawns itself. The game's cheats:

| Section | Buttons |
|---|---|
| Level | Win (as the goal), Game over, Restart (Pre-Nivel 01, then the level with 0 points) |
| Penguin | God mode (on / off: enemies, fires and the AFIP inspector take no health), Full health |
| Score | +100, -100, Score 0 (the ending depends on the score: more than 100 = Good, below 0 = Super Bad, else Bad) |
| Speed | x0.25 to x6 (Time.timeScale; the pause still stops the game) |
| Screen | Hide UI (score, health bar, every menu) |
| Go to scene | every scene of the build |

v2.0 had no cheats of its own.

`AfroPenguinSettings` (Tools > AfroPenguin Settings) got, all as enums with infotips: **Cheat panel** (On / Off), **Cheat Panel Key** (F2), **Osaka Studios Skip**, **Level > Shots Destroy** (#AFRO-SHOTS1). Its Inspector (`AfroPenguinSettingsEditor.cs`, new) has **QA cheats (Play only)** under the fields: the panel's buttons, the same code. "Restore Defaults" on top. The asset was not edited: the new options take their defaults.

If it fails: Settings > Cheat panel = Off removes the panel at once.

## 4. Infotips (#AFRO-TIPS1)

Every public field of the game's scripts has a `[Tooltip]` and every class a summary at the top: Jugador1, GameManager, GameUI, MenuUI, ChangebtwScenes, LoadAfterTime, CamaraPivote, CoinController, EnemyController, DamageEnemigosAFIP, DamageEnemigosComunes, DamageFuego, DarVida, Golpe, GolpeBlazer, GolpeComportamiento, GolpeCompoBlazer, HealthBar, LightControl, MusicControl, Rotation, OsakaStudios, the settings, the panel, AfroPenguinScenes. Fields no code reads say so ("Not used by the code"). The shared files already had theirs.

## 5. Shared tools (#AFRO-TOOLS1)

Copied as they are in the other small games (whose shared files are byte-identical to the pillar's in the same Unity), same GUIDs, all compile in Unity 2020.3:

- Editor: Animation Checker, Animation Event Checker, Missing Reference Checker, Missing Script Checker, Missing Scripts Cleaner, Scene / Prefab Defaults Checker, Scene Integrity Checker, Sprite Pivot Checker, Sprite Settings Checker, Play Mode Run Settings (Tools > Checkers), Asset Renamer, Create Animated Effect Object, Find Asset References, Sorting Layer Checker, Sprite Sheet Slicer, Trailer Tools (+ settings), Unused Asset Analyzer, Hierarchy Color (drawer, data, picker), Inspector Live Repaint, Settings Reset Defaults Header, Shared Tools Styles, Editor Destroyed Selection Guard, Game Diagnostics Menu.
- Runtime: Game Diagnostics (+ settings), Scene Defaults Checker Runtime, Defaults Checker Ignore Attribute, Hierarchy Color Marker / Style, Destroy This Game Object.
- `Tools/` (outside Unity): `audit_scene_data.py`, `audit_dead_guids.py`, `audit_animators.py`, `audit_anim_bindings.py`.
- What belongs to this game: `Assets/Scripts/Editor/SharedToolsProject.cs` (prefs prefix `AfroPenguin.`, skip list: TextMesh Pro, "Package Manager Assets", "(Not Used)", packages; the build and social parts as they were) and `Assets/Scripts/SharedToolsProjectRuntime.cs`.
- Compared after the copy: the 38 shared files are byte-identical to the other small games'; the six that differ only carry the game's name (`DestroyThisGameObject` header, `SharedToolsProject*`, `ChangebtwScenes`, `OsakaStudios`, `MenuSocialLinksVisibility`).

**Fonts (#AFRO-FONT1).** Compared with the other games: the three fonts this game uses (Arcade Classic, Barkentina 1, Mana) had this game's own GUIDs. Now the shared ones, in the `.ttf/.otf.meta` and in the text asset of each (`Assets/TextMesh Pro/Resources/Fonts & Materials`); the `.meta` files are now identical to the other games'. The 112 fonts are the same set as everywhere.

**Marketing.** `AfroPenguin - Logo 01.png` moved to `Marketing/Logos` (nothing in the game used it). `AfroPenguin - Logo 02.png` is the game's icon (Player Settings): it stays in `Assets`, with a copy in `Marketing/Logos`. No video and no devlog of this game exist.

## 6. Not Used and missing (#AFRO-NOTUSED1)

Nothing deleted. What Unity says the build does not use (the dependencies of the 10 build scenes and `Resources`), only in the game's own folders (the bought packs, fonts and TextMesh Pro untouched):

- Top of `Assets`: Osaka Studios logos 01 and 16 renamed with " (Not Used)".
- Into a `Not Used` folder next to where they were (same names): 13 sounds of `Audio` (eight songs of the old playlist and five effects), 6 enemy materials and `BoomFX`, `Flechas`, `Invisible Wall` (the level has its own walls), `Mountain` prefabs, `Rocks Texture.png` and `Fade Out Animation.anim` of `Stuff`, 2 ground materials of `Suelo`, the two "Profesor" UV pictures of `Personaje`, the two physic materials, and the Snow Mountain demo (its scene, lighting, prefab and material).
- Scripts: `CameraFollow.cs` and `PlayerController.cs` to `Assets/Scripts/Not Used` (no scene or prefab uses them).
- Checked after the move: every file the build uses is still in place.

**Missing / broken, found by the shared audits and checkers:**

- Ours: the blazer's dead mesh (#AFRO-BLAZER-MESH1), fixed. 0 missing scripts in the build scenes and prefabs.
- Animations: 2 controllers, 0 broken bindings. The only broken animation event (`OnFadeComplete`) is in `Fade Out Animation.anim`, which nothing uses (now in Not Used).
- In the bought packs (not touched): Hovl Studio fire materials and Magic VFX Ice materials keep a texture slot pointing at a file that is not there; those slots are not read by their shaders (leftovers), so nothing shows. The TextMesh Pro examples have their usual missing scripts.

## 7. Checks

**Compile.** Unity 2020.3.49f1's own compiler (Roslyn, C# 8, the project's references and defines): runtime and Editor scripts, 0 errors, 0 warnings.

**Unity, a copy of the project** (`Assets`, `Packages`, `ProjectSettings`, `Library` copied apart, opened in batch mode; the repo was never opened):

| | Build scenes (10) |
|---|---|
| Scene Integrity Checker | 10 clean: no truncation, no duplicate ids, no dangling references |
| Missing Script Checker | 0 in every scene and prefab |
| Missing Reference Checker | only the blazer's mesh (fixed) |

**Play test** (Unity's Play Mode test runner on the copy; the test file stayed in the copy), 0 errors in the whole run:

- Intro → `01 - Menu` (the cheat panel exists from the intro on; no `GameManager`). Play twice → one load, `02 - Intro 01`.
- `05 - Pre-Nivel 01` → `06 - Nivel 01` after its delay. Level: health 100, score 0, timeScale 1, `GameManager` not kept between scenes.
- Damage 40 → 60; heart → 65; heal 1000 → 100; a heart at full health stays. God mode: a hit leaves 100.
- +100 twice: "Score: 200", ending Good; 50 → Bad; -1 → Super Bad.
- Pause: timeScale 0 and the pause screen; resume: 1, screen gone.
- Shots (default): 99 destroyable, 171 stop the shot, the goal lets it through. Blazer explosion gone after 5.0 s.
- Fires (14 in the level) hit until death: health 0, "Game Over", timeScale 0; Esc afterwards changes nothing.
- View Ending with 200 → `07 - Good Ending`, timeScale 1, `GameManager` gone. Level again: score 0. Win: "You Win". Restart → `05 - Pre-Nivel 01`. -100 → `09 - Super Bad Ending`. 0 → `08 - Bad Ending`. Pause > Menu → `01 - Menu`, timeScale 1.

**Not checked:** the cheat panel with the eyes (IMGUI does not draw in batch mode), a build, walking into every corner. Section 8.

## 8. To test (Leo)

- [ ] Open the project in Unity 2020.3.49f1: no red in the Console. (Unity re-imports the moved files and adds the 2D Sprite package the first time: wait for it.)
- [ ] Play from `00 - Osaka Studios`: the logo (sharper) fades in, waits, fades out, the menu. Play again and skip it: short fade to black, the "Yooo" fades with it.
- [ ] Menu > Play: the three intros (any key), Pre-Nivel 01, the level.
- [ ] Punch the floor, a platform and the goal: nothing disappears (before, they did). Punch an enemy and a coin: they go.
- [ ] Walk into a campfire until the health is gone: Game Over (before, the penguin went on).
- [ ] Game Over / You Win: Esc does nothing; **View Ending** opens the right ending (score more than 100 = Good, below 0 = Super Bad, else Bad); **Restart** opens Pre-Nivel 01 (before: the Super Bad Ending); **Menu** opens the menu (before: the logo).
- [ ] Esc in the menu, the intros and the endings: nothing happens (before: errors).
- [ ] F2: the panel; try each button (Win, Game over, God mode, +100 / -100 to see each ending).
- [ ] Tools > AfroPenguin Settings: **Shots Destroy**, and in Play the QA cheats rows.
- [ ] The Console shows `[Diag]` lines (start, scenes, hits, pickups, win / game over, cheats) and a SUMMARY when Play stops.
- [ ] A Windows build: play a bit, close, open the Player.log (README): the same `[Diag]` lines. A web build: the game fills the itch frame.
