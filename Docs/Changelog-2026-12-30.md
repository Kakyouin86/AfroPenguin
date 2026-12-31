# Changelog 2026-12-30: the phone work read again, line by line

The version is the same. Nothing was published. Asked by Leo: "revisa todo lo que hicimos en mobile... sin bugs, ni escapes, todo bien documentado".

## What was read (#REVIEW-PHONE1)

Every line of the finger buttons, the stick, the lighter picture for phones, the vibration, the pause, the page of the web build and its browser files, and every note about them. No crash, no button that stays pressed and no screen without a way out for a player with only fingers was found. What was found is below.

## Two fingers are not a punch

- **Before:** the second punch is on the right mouse button, and with two fingers down (stick and jump, the normal way to play) the second one can come as that button: the punch animation over the walk or the jump. The left button already had its guard (#TOUCH1).
- **Now:** with fingers, the right mouse button is not a punch either.
- **Where:** `Jugador1.cs`.
- **Checked:** by reading and by compiling. Whether this Unity gives the second finger as the right button on the web could not be seen here: this closes it if it does.

## A browser that refuses the sound still loads the game

- **Before:** on a phone the page makes the sound output before anything else. If the browser refused it, the page stopped there: black, no TAP TO PLAY, no game.
- **Now:** the refusal is caught and the game loads (without sound, as that browser wants).
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`.
- **Checked:** the script of the page has no syntax error. A browser that refuses was not at hand.

## The list of fingers of the page does not grow

- **Before:** each tap stayed in the page's list until the game asked for the fingers. Where nobody asks (a scene that reads none, Touch Controls off) the list grew with every tap, and an old tap could be told later as a new one.
- **Now:** past 24 waiting, the ones already lifted are dropped.
- **Where:** `Assets/Plugins/WebGL/GameFingers.jslib`.

## A countdown after the pause (#RESUME-CD1)

- **Before:** closing the pause put the level in motion in the same instant. There was no setting for a wait.
- **Now:** Settings > Pause > **Resume Countdown** (0 to 5 seconds, with decimals). The default is 0: no countdown, exactly as before. Above 0, closing the pause (Resume, Esc, the gamepad, the finger button) hides the menu and shows a big number in the middle of the screen that counts down with one decimal. The level stays frozen, the music waits, and on a phone the finger buttons are already on the screen, in their place, so the player sees where to press. At zero the level goes on. Pause during the count opens the menu again; so does a hidden page. Restart, Menu and a scene change are not counted.
- **Where:** `AfroPenguinSettings.cs` and its asset, `GameManager.cs`, `GameUI.cs` (the number, made when needed with the font of the pause menu), `AfroPenguinTouchControls.cs`.
- **Checked:** by reading only, not compiled, not played. Whether the font of the pause menu has the dot and every digit was not seen.

## A phone that says it is a computer is still a phone (#DESKTOP-SITE1)

Leo, 2026-12-30: Chrome on Android with "Desktop site" ticked. "Arreglá si hay que arreglar", the same in every game.

- **Before:** with "Desktop site" ticked, Chrome on Android says it is a computer (an iPad says so always). The page had two answers: the tap to play and the full screen button asked the touch screen and came; the phone picture, the loading bar and the sound care asked the browser's name and did not. The game (`Application.isMobilePlatform`) only heard the browser's name: no buttons on the screen until a finger touched the game, and everything else for phones (pause when the page hides, the phone pace, the texts for fingers) stayed off, on an iPad only half on.
- **Now:** one answer, asked once in the page (`fingerDevice`): the browser says phone or tablet, or it is an iPad, or it has a touch screen and its main pointer is a finger (`pointer: coarse`). Every part of the page reads it, and before the game starts it is handed to Unity, so `Application.isMobilePlatform` says the same in every script: such a phone or tablet plays as the same one without the tick. A computer with mouse and keys sees no change, a laptop with a touch screen and a mouse is still a computer. The rules for the iPhone alone (no full screen button, the silent mode line) are as they were.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html` (`fingerDevice`, `window.gameFingerDevice`), `Assets/Plugins/WebGL/GamePageHidden.jslib` (`GamePageWasHidden__postset`, `phone`). No C# changed.
- **Checked:** by reading (the page's script parses; Unity's own `SystemInfo.js` and loader of this version read to see where `isMobilePlatform` comes from). Not built, not on a phone: to try on Android with "Desktop site" ticked and on an iPad.

## The page says it plays on a phone (#MOBILE-FRIENDLY1)

- **Asked by Leo (2026-12-30):** every game is mobile friendly now, and the heavy ones ask for Wi-Fi. The page text and the devlog already said "on your phone"; only the Wi-Fi line was missing.
- **Now:** "En el celular, usá Wi-Fi: la descarga es de unos 100 MB." / "On a phone, use Wi-Fi: the download is about 100 MB.", after the iPhone line, in `Marketing/Itch.io Page/Description (next build).html` and in `Marketing/Itch.io Devlogs/AfroPenguin - Devlog 02 (2026-12-25, ES-EN).md`. The devlog's note on top says "Mobile friendly": yes.
- **Measured:** the files of the web build, 103 MB. The web page already announces 100 MB on a phone (#WEB-HEAVY1). The texts that record what is on the page today were not touched.

## Known, left as it is (for Leo to decide)

1. **TAP TO PLAY and its lines (desktop first, about 100 MB, Wi-Fi) show only if the sound is asleep** a quarter of a second after the page opens. A phone whose browser already lets the page sound downloads without the notice. The README and #WEB-HEAVY1 say the player is always told.
2. **A Windows computer with a touch screen:** after one touch the finger buttons stay over the level, and the left click no longer punches, until the game is opened again. Left Ctrl still does.
3. **After a gamepad, the first tap on the pause button can be lost;** the second one opens it.
4. **Lighter On Phones** takes the lights per pixel to 0 and never gives them back in that session, and it turns off whole campfires (not only glows) farther than 65 units; they come back under 60. The note says "more than 60".
5. Notes behind the code: the README says the Touch settings have size and how much they are seen (they are Touch Controls, Lighter On Phones and Glow Distance), and does not list Vibration. `Changelog-2026-12-25.md` says to undo by deleting `Assets/Plugins/WebGL`: that folder now holds what the web build needs. `Changelog-2026-12-26.md` point 4 (the notice "for a computer", "Load it anyway") was replaced on 12-28.
6. `GameVibrationPhoneCan` and `GameVibrationStop` of the browser file are used by nothing.

## The touch stick no longer flips when another finger comes down (#STICK-JUMP1)

Found in a phone play test (with a log of every finger): holding the stick to the right while tapping a button with the other thumb, the player sometimes walked the other way.

- **Why:** when the other finger comes down or lifts, the phone's browser can give the stick's finger, for one frame, the other finger's place (far to the side). The ring followed it there; when the finger was read back in its place, the ring was dragged back past it, so the stick pushed the opposite way until the thumb moved one more ring width.
- **Now:** a reading more than 2.5 ring radii from the last one is skipped, unless the finger stays there 3 frames (a real fast slide is still taken).
- **Where:** `Assets/Scripts/GameTouchStick.cs` (`Follow`), the same file in every game with the touch stick.
- **Checked:** by reading; to be seen on the phone.

## The hurt animation lasts 1.2 seconds, then the penguin goes on (#HURT-THEN-MOVE1)

Leo: "se activa la animacion de dolor, cuando me pegan pero le cuesta salir si sigo caminando. solo si para", then "caminar, saltar etc. Que dure un segundito y pico el dolor pero que transicione".
- **Cause:** in `Personaje/Animador.controller` the `Armature v2|Hit` state had no transition to Walk. Its only way back was to Idle (AnimaParam 0), or to Jump, Attack and Spin. Walking sets AnimaParam 1 every frame, so the penguin stayed hurt until it stopped.
- **Now:**
  - The Hit state has a transition to Walk (AnimaParam 1).
  - `Jugador1` has a new `hurtSeconds` field, 1.2 s by default. For that long after an enemy touches the penguin, nothing but the hurt (or death) is sent to the Animator.
  - After that, the penguin goes to whatever it is doing: walking, jumping, idle or punching.
  - The Hit clip is 3 frames in a loop, so the hurt now plays for that time, whatever its length.

## A heart gives 40 health (#HEART-40)

Leo: "el corazón da MUY poca vida". Each of the 7 hearts of `06 - Level 01` gave 5 of the penguin's 100, while an enemy takes 40 and a fire 20. Leo chose +40: one heart gives back one enemy hit.
- **Changed:** the scene's 7 `DarVida` (Energía 5 → 40) and the script's default (`DarVida.cs`).
- **Unchanged:** the top of 100. A heart does nothing while health is full (#AFRO-HEALTH1).
- **The heart's text too:** Leo, "acordaste en afropenguin actualizar el TEXTO del corazon tambien": in `04 - Intro 03`, the story screen that shows each pickup, the heart's line changed from "+5 Vida" to "+40 Vida". It is the only place the amount is written (the intros are in Spanish only).

## The itch page says today as its last update (#ITCH-LASTUPDATE-1230)

Leo: "Hoy vamos a actualizar todos los itch asi que documenta hoy como last update en todos". In `Marketing/Itch.io Page/Description (next build).html`, the text to paste on itch: "Última actualización: 30 de diciembre de 2026." and "Last update: December 30, 2026." (both languages). The copy/paste page for the upload was made again with it.

## Build window: the version always comes from Project Settings (#BUILD-VER1)

Leo: "no esta reflejando la NUEVA VERSION que vamos a buildear. Deberia tomar siempre la de Project Settings."

- **Before:** Tools ▸ Build opened with the last version typed in that window (kept in EditorPrefs); Project Settings ▸ Version was used only the first time. After the .01 bump of 2026-12-25 the window still offered the old number, so the zips came out with the old version in their names.
- **Now:** the window (and the batch build without `-buildVersion`) always starts from Project Settings ▸ Version, and the typed version is no longer remembered. Name, folder, platforms and zip are still remembered as before.
- File: `BuildAllPlatformsTools.cs` (the same file in every game).

## itch.io: v3.01 up, devlog 02 posted (#ITCH-UP-301)

Leo: "Podes ir subiendo AfroPenguin comun. Acordate el devlog." / "si, mobile friendly todos."

- **Files:** the four `Builds/AfroPenguin v3.01 (...)` zips uploaded with their own names (web uploader); the four v3.0 rows deleted. Order Windows, Mac, Linux, Web; the Web zip is the one played in the browser.
- **Odd thing seen:** itch put "Hide this file" on the four new rows by itself; unticked before saving. Check this on every upload.
- **Mobile friendly:** ticked (Leo, 2026-12-30: every game).
- **Description:** `Marketing/Itch.io Page/Description (next build).html` pasted; the live one still said "¡No anda en celulares!" / "Not mobile friendly!". Last update: 30 de diciembre de 2026 / December 30, 2026.
- **Screenshots:** itch still showed the seven old ones (today's `Not Used` 10 to 16, among them 16, the pickups card that says "+5 Vida": the heart gives 40 since #HEART-40). They were replaced by `Itch.io Screenshots` 01 to 09, checked byte by byte and in order on the public page.
- **Devlog 02:** https://osakastudios.itch.io/afropenguin/devlog/1941606/afropenguin-v301-el-pingino-ahora-camina-con-los-dedos-the-penguin-now-walks-with-your-fingers (Update; tags penguin, platformer, update).


## Archive copies outside the repo: names with version and date (#ARCHIVE-NAMES1)

Leo: "Todos con fecha. Mantengamos UN formato para repo y ejecutable". The copies kept in `C:\Leo\Coding\Projects & Assets\Project Files & Misc\AfroPenguin` now follow one format: `AfroPenguin - Build [Label] vX (Platform, YYYY-MM-DD).zip` and `AfroPenguin - Project [Label] vX (GitHub, YYYY-MM-DD).zip`. A project zip carries the date of the last commit inside it; a version is read from the zip itself (ProjectSettings or the game settings), never guessed. Old copies replaced by a newer one went to the Recycle Bin.

| Now | Before 2026-12-30 |
|---|---|
| `AfroPenguin - Build v3.01 (Windows, 2026-12-30).zip` | new: the same zip as on itch.io |
| `AfroPenguin - Project v3.01 (GitHub, 2026-12-30).zip` | new: `git archive` of the pushed repo, folder `AfroPenguin v3.01 (GitHub)` inside |
| (Recycle Bin) | `AfroPenguin - Build v3.0 (Windows, 2026-12-19).zip` and `AfroPenguin - Project v3.0 (GitHub).zip` |
| `AfroPenguin - Project Goes 2D v1.0 RC 01 (2021-10-30).zip / RC 02` | unchanged on purpose (Leo: a beta of what came later) |

## Screenshot names: `<Game> - Screenshot - NN` (#SHOT-NAMES1, 2026-12-31)

- **What:** Leo's rule for every repository: the screenshots are named `<Game> - Screenshot - 01`, `- 02`, `- 03`... (a dash before the number, as every other numbered file). The old names were `<Game> - Screenshot 01` or `<Game> - Itch Screenshot - 01`. 19 files renamed with `git mv` in `Marketing/Itch.io Screenshots` and its `Not Used` folder; the pictures did not change.
- **Order:** 01 to 09 are the ones on itch.io, in the order of the page; the Not Used ones go on from 10 with no gaps and keep their `(Detail) (Not Used)` ending.
- **References:** every script and current note that named a screenshot was changed to the new name; dated changelogs keep the names of their day.
- **How to undo:** `git revert` of this commit (renames only).

## The line under the title on itch.io, saved in the repository (#PROFILE-ORDER1, 2026-12-31)

- **What:** `Marketing/Itch.io Page/Itch Short Description.txt`: the short description (the line under the title on the studio profile and in itch's search), the genre, the release status, the page and the itch id, copied from Edit project. It was saved nowhere before. The same file is in the studio's folder (`Osaka Studios (All Games)/Marketing/Itch.io Pages/<game>/`).
- **Fixed on itch.io (Edit project ▸ Short description or tagline):** "3D Adventure game based on my original character AfroPenguin." → "A 3D adventure game based on my original character AfroPenguin." (the English was wrong). Checked on the public page and on the profile after saving; the game frame is still 960 x 540.
- **How to undo:** delete the file; paste the old line back in Edit project.

## The commit history cleaned and the GitHub "About" saved (#HISTORY-CLEAN1, #GITHUB-ABOUT1, 2026-12-31)

- **What (Leo, 2026-12-31):** old commit messages ended with an extra trailer line, so GitHub listed a second contributor on this repository. That line was taken out of every commit message (`git filter-branch --msg-filter`, branches and tags) and the history was pushed again with force. Files, authors and dates did not change; only the commit numbers did.
- **Commit numbers:** `Docs/Commit-Hash-Map-2026-12-31.txt` has the old number, the new number and the title of all 93 commits. Notes written before today quote the old numbers: look them up there.
- **GitHub About:** `Marketing/GitHub About.txt` keeps the text under the repository name on GitHub, which was saved nowhere before. On 2026-12-31: not changed; checked against GitHub on 2026-12-31. The studio's folder has every repository in `Osaka Studios (All Games)/Marketing/GitHub/GitHub Repos - 01.md`.
- **GitHub About, read again later on 2026-12-31:** the website (https://osakastudios.itch.io/afropenguin) and the topics are on GitHub, and `Marketing/GitHub About.txt` has them now. The description did not change.
- **How to undo:** the history before today was kept in a `git bundle` of the repository (made before the rewrite); the old commits are also kept in the local `refs/original/`.

## Notes reworded: no tool names (#NOTES-CLEAN1, 2026-12-31)

- **What (Leo, 2026-12-31):** the notes name the people who make the game, not the programs used to write them. Every text file of the repository was searched and reworded where needed; work-folder paths were made neutral.
- **Commit messages (second pass, 2026-12-31):** the messages of today's commits were reworded the same way, and old trailer lines that only repeated the author or named an editor were taken out. Files, authors and dates did not change; `Docs/Commit-Hash-Map-2026-12-31.txt` has the new numbers. Pushed again with force.
- **How to undo:** `git revert` of this commit (text only).
## No "next build" text left: the itch.io page text is the live one (#ITCH-OLD-OUT1, 2026-12-31)

- **What (Leo, 2026-12-31):** nothing "old" may stay next to the new builds. The page text that went live with the new builds was still called `(next build)`.
- **Now:** in `Marketing/Itch.io Page`, the text live on itch.io has the plain name (`Description (itch).html`, or `Racer X - Itch Description.html`) and is byte-for-byte the one on itch. The texts before it moved to `Not Used`, with the next ladder number and " (Not Used)" (`- 01 (Older Text)`, `- 02 (Live Until 2026-12-30)`). Devlog notes that named the `(next build)` file now name the live one.
- **Checked on itch.io, the same day:** only the three new zips, the nine pictures 01-09 in order, the new devlog first, the "Last update" date, Mobile friendly on, 960 x 540.
- **How to undo:** `git revert` of this commit (renames only).
- **Also found and fixed on itch.io:** the fullscreen button under the game was off on this page; turned on (Edit project, Embed options), like on every other page of the studio.

## Devlog notes put right (#ITCH-FIX1, 2026-12-31)

- **What (Leo, 2026-12-31: "Sí, corregilos"):** itch.io answers 404 to a devlog link without the title at the end. The devlog links of these notes are complete now.
- **The note of the last devlog** still read as a list of things to do before posting: it says it is done.
- **How to undo:** `git revert` of this commit (text only; nothing of the game changed).

## Archive copy outside the repo brought up to date (#ARCHIVE-UPDATE1, 2026-12-31)

- **What (Leo, 2026-12-31: "Ultimo build, ultimo Github"):** in `Project Files & Misc/AfroPenguin`, `AfroPenguin - Project v3.01 (GitHub, 2026-12-31).zip` is this repository as it is on GitHub with this note (`git archive` of the last commit). The project zip before it went to the Recycle Bin.
- **Build:** the Windows zip there is byte for byte the one of `Builds/`, the same that is on itch.io.
- **Texts and pictures there:** the page text, the devlogs, the nine screenshots, the covers and the YouTube text are the ones of `Marketing/` today. What they replaced went to the Recycle Bin; what had no other copy went to a `Not Used` folder.
- **How to undo:** restore the old files from the Recycle Bin. Nothing of the game changed.
