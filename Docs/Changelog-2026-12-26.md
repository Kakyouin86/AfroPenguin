# AfroPenguin: changelog 2026-12-26, last full pass

### Summary
```
The penguin walks with the gamepad stick (#AFRO-STICK1); the web page has the game's icon, wakes the sound in Safari and tells a phone that the game is for a computer (#WEB-ICON1, #WEB-SOUND1, #WEB-PHONE1); sharper pictures in the menu and the endings (#AFRO-PICTURES1); dead calls out of three buttons (#AFRO-DEADCALL1); the penguin no longer turns by itself after a pause (#AFRO-TURN1); barrels and boxes at 2048, a web download 36% smaller (#AFRO-BARRELS1); a square icon for the program (#AFRO-ICON1); on the web the game pauses by itself when its page is hidden (#AUTO-PAUSE1); a click anywhere outside the F2 panel closes it (#CHEAT-CLOSE3); a stick or key held since before no longer chooses in the menus nor jumps (#MENU-STICKHELD1, #AFRO-HELD1)
```

### Description

The version stays 3.01.

**1. Walking with a gamepad (#AFRO-STICK1).** The stick turned the penguin but did not make it walk: `Jugador1.cs` asked `Input.GetButton("Vertical")`, and Unity never counts a stick as a button. Now it also asks how far the stick is pushed. The keys do the same as before.

- Checked: a web build of a copy, Chrome, a pretend gamepad. Stick up: the button says False, the axis says 1.00, and the penguin walks from 9 to 31 on the Z axis. W walks as always.
- Not tested: a real gamepad.

**2. The icon of the web page (#WEB-ICON1).** The browser's tab showed Unity's icon. Now `favicon.ico` (16, 32 and 48) and `apple-touch-icon.png` (180 x 180, the home screen of an iPhone or iPad) show the penguin, cut from the picture of the main menu (`Stuff/Background.png`). Unity's icon is in `Assets/Not Used`.

- Checked: the web build serves the new ones; Unity's is not in it.
- Not tested: a real iPhone or iPad.

**3. The sound in Safari (#WEB-SOUND1).** Safari lets a page sound only from inside a click or a key, and Unity 2020 asks from a timer. The page now wakes the sound inside every click, tap or key.

- Checked in Chrome with its sound block on: asleep before the first click, awake after it.
- Not tested: Safari on a Mac.

**4. Phones and tablets (#WEB-PHONE1).** The page showed "WebGL builds are not supported on mobile devices." for five seconds, in English, and downloaded the 160 MB anyway. The game has no buttons for fingers. Now the page says, in Spanish and English, that the game is for a computer, and downloads nothing. "Cargarlo igual / Load it anyway" loads it. An iPad, which says it is a Mac, gets it too. A computer sees no change.

- Checked in Chrome acting as a phone (812 x 375, 667 x 375, 375 x 667) and as an iPad (1024 x 768): the text fits, no game file is asked for before the button, four after it. As a computer (960 x 540): no notice, the game loads by itself.
- Not tested: a real phone.

**5. Pictures of the menu and the endings (#AFRO-PICTURES1).** Unity shrank and compressed them (the menu's was 1200 x 675 and became 1024 x 512). Now they are used as they are: `Background`, `Good Ending`, `Bad Ending`, `Super Bad Ending`, `Corazones`, `Inspector AFIP`, `Nuevos Impuestos` (Non-Power of 2 = None, Compression = None). `Mini-Heart` lost its compression too, like the other pictures of the health bar.

- Cost: 2 to 6 MB of memory, one picture at a time (menu 3.1, Good Ending 5.7, Bad Ending 3.5, Super Bad Ending 2.3).
- Checked: the menu, Intro 03 and the three endings, before and after, at 1920 x 1080: sharper, same place and size. The menu and the endings also in the web build.
- `Mini-Heart` was not compared before and after.

**6. Buttons of the three endings (#AFRO-DEADCALL1).** Each had a call to a scene file with no function chosen: it did nothing. Taken out of `07`, `08` and `09`, only those lines. The screen goes on with any key or click, as before (`ChangebtwScenes.cs`).

- Checked in the web build: a click on "click para cont." goes from each of the three to the main menu, with no errors.

**7. Turning by itself after a pause (#AFRO-TURN1).** Hold D, pause, let go of D, resume: the penguin went on turning a little. Unity eases the turn of the keys down to 0, but that easing stands still while the time is stopped, so the old turn was still there after the pause. Now, after a pause or the F2 panel, what is left of the turn does not count until it is back at 0 or a turn key or the stick is held. (`Jugador1.cs`)

- Checked in a web build of a copy, the same build with the fix off and on (about 14 frames per second):

| D let go in the pause, then | Before | Now |
|---|---|---|
| Resume with Esc | 18.7 degrees | 0 |
| Resume with Enter | 12.6 | 0 |
| Resume with the mouse | 12.3 | 0 |
| F2 opened and closed in the pause, then Esc | 15.3 | 0 |

- The rest turns as before, also right after the pause: D held all along, D changed for A in the pause, D pressed again after it, the gamepad stick held, and playing with no pause. In every frame the turn is the turning speed by the key's value (0.15 degrees off at most, rounding).
- Without the fix it did not happen with the gamepad stick, nor with F2 alone, open for half a second: the time goes on and the turn eases to 0 behind it.
- The mouse camera (`CamaraPivote.cs`): its object is off in the level, so it turns nothing.
- Not tested: a Windows build, and a real gamepad.

**8. Barrels and boxes at 2048 (#AFRO-BARRELS1).** Leo said yes. The eight pictures of `Medfan_BarrelsAndBoxes/Maps` have Max Size 2048 instead of 4096. Only that number changed: the same compression, and the picture files are not touched.

| | Before | Now |
|---|---|---|
| Memory of the eight, Windows and web | 128 MB | 32 MB |
| All the pictures of Level 01, on a computer | about 259 MB | about 163 MB |
| The same on a phone, unpacked (by the numbers) | 1194 MB | about 682 MB |
| Data file of the web build | 160.6 MB | 102.6 MB |

- Checked: Unity loads each one at 2048 x 2048, on Windows and on the web. Where a player sees a barrel and a box biggest (the camera at 9 and 10 units; it is always behind the penguin), the two pictures look the same.
- Checked: the final web build, from the logo to Level 01, with no errors.

**9. A square icon for the program (#AFRO-ICON1).** Leo said yes. The icon was the logo, 315 x 250, squeezed into a square, and at small sizes the penguin was lost. Now it is `Assets/AfroPenguin - Logo 03.png`: the penguin of the web page's icon, cut from the picture of the main menu. The cut is 360 x 360, its real size, not blown up. It is the Default Icon in Player Settings, which every platform uses.

- `AfroPenguin - Logo 02.png` was only the icon: it is now `Assets/Not Used/AfroPenguin - Logo 02 (Not Used).png`. The copy in `Marketing/Logos` stays, and Logo 03 is there too.
- Checked: a Windows build of a copy; its .exe has the new icon at 256, 48, 32 and 16. At 180 x 180 it is the same picture as `apple-touch-icon.png`, dot for dot; `favicon.ico` is the same penguin, a little closer.
- Not tested: the icon on a Mac and on Linux. A Mac shows icons up to 1024, so there it can look soft.

**10. The pause by itself when the page is hidden (#AUTO-PAUSE1).** Leo said yes on 2026-12-26. In every browser: another tab or app, a call, a locked screen. When the player comes back, the pause is open, as if Esc had been pressed. Before, the level went on as soon as the page was seen again.

- How: the page notes that it was hidden (`Assets/Plugins/WebGL/GamePageHidden.jslib`). `GameManager.cs` asks at the very start of every frame, in every scene, and pauses the same way as Esc. Only while the level is being played: not in the logo, the menu, the intros, the endings or the end screen. With the F2 panel open it pauses too, and the pause waits behind the panel. There is no countdown.
- Setting: Pause > Pause When Hidden, On (default) or Off. The Windows, Mac and Linux builds do not use it.
- Nothing moves on coming back. What the first frame moved, in the same moment of play:

| Level 01 | Before | Now |
|---|---|---|
| Penguin walking | 4.9 units | 0 |
| Penguin turning | 100 degrees | 0 |
| Penguin falling | 13.9 units | 0 |
| The enemy that moved most | 8.3 units | 0 |

  With the setting Off, the enemies and a fall move as before.

- Keys: one that was held when the page was hidden does nothing until it is let go. The browser may never say that it was let go: in a test the penguin walked on by itself after Resume. (`Jugador1.cs`)
- A pause in the very frame of a scene change could leave the next scene with the time stopped. Now the time runs again when the level closes.
- Checked: a web build of a copy, Chrome as a computer (960 x 540), really going to another tab and back. In play, in the air, twice in a row, right after Resume, already paused, in the logo, the menu, an intro, PreLoad and an ending and then the level, on the end screen, with the F2 panel open, only a loss of focus (no pause), the setting Off (no pause). The song stops in the pause and goes on from there, and a sound put to sleep wakes with the click on Resume. The frame of a scene change was tried with a made-up message: it cannot be hit by hand.
- While the page is hidden there is no sound: see 14.
- Not tested: a phone (it pauses there too), a locked screen, a call, Safari, and the game inside itch.io's page.

**11. A click outside closes the F2 panel anywhere (#CHEAT-CLOSE3).** It closed the panel only on the left part of the screen: at 960 x 540, a click further right than about 588 did nothing. Unity hides the clicks beyond the edge of the panel's area, and the click was looked for inside it. Now it is looked for after it. (`AfroPenguinCheatPanel.cs`)

- Checked: before, five clicks on the right part, the panel stayed open; now a click there closes it, and also in the corners, under the boxes and in the gap between them (960 x 540). The far right, the bottom right corner and the top, also at 1920 x 1080 and with a finger at 812 x 375. A click on a box, a title or a button does not.

**12. A stick or key held since before does not choose (#MENU-STICKHELD1).** Walk back with S or the stick, press Esc: Menu was lit instead of Resume, and Enter left the level. Unity's menus also move with a stick or key that is only held. Now the keys and the gamepad choose nothing on a screen until the stick or key has been let go once. The mouse works at once. The same on the end screen and when the F2 panel closes over a menu. (`MenuButtons.cs`)

- Checked: S, W and the stick up, down and to the side, held while the pause opens: Resume stays lit. Let go and pushed again: it moves. Before: S or the stick down, then Enter, went to the main menu.

**13. A jump held since before is not a new one (#AFRO-HELD1).** With Space held while the F2 panel or the pause closed, the penguin jumped. The gamepad's B, which pauses and also punches, could throw a punch on resuming (read in the code, not seen). Now they count when pressed again. (`Jugador1.cs`)

- Checked: Space and the gamepad's Y held while the panel closes: before, a jump; now none, and the next press jumps. With the punch (A and B): none on closing or resuming, and the next press punches.
- Walking and turning did not change: a key or stick really held when the pause or the panel closes acts at once.

**14. Silence while the page is hidden (#WEB-SOUND3).** With another tab in front, the browser version now goes silent. Leo said yes on 2026-12-26. The page itself stops and wakes the sound output. (`Assets/WebGLTemplates/Itch Embed/index.html`)

- Checked: In Chrome, with another tab really in front, in Level 01: the song stopped at 10.5 s, and after Resume it went on from there. After four quick changes of tab it still sounds. Not tested: Safari.

**15. No name twice (#NAMES-ORDER1).** Leo: a file must not exist twice, once marked (Not Used) and once not. One stored copy had the name of the file in use: it is now `FireSphere1 - 01 (Not Used).mat` (Hovl Studio, Procedural fire). Same file, same id; the game does not use it.

### Looked at and left

- **Memory of Level 01.** On a computer its pictures took about 259 MB before point 8. The 1210 MB measured on a pretend phone are the same pictures: a phone cannot use the computer's compression, so they are unpacked (1194 MB by the numbers).
- **Rocks and snow** (`SnowStoneTexture4`, `mountain_Snow_000_Aldedo`): at 2048, their files are 4096. At 4096 no difference is seen in six views.
- **Sounds:** all are loaded with their scene; none is unpacked for the first time while playing.

### To test (Leo)

1. Level 01 with a gamepad: push the left stick up and down. The penguin walks; to the sides, it turns.
2. Main menu and the three endings (F2 > Go to scene): the pictures are sharp and in their place. In an ending, click: it goes on as before.
3. The web build on a computer: the tab shows the penguin, and the game sounds after the first click. In Safari too, if there is a Mac at hand.
4. The web build on a phone: the notice in both languages, and nothing downloads until the button is pressed.
5. Level 01: hold D, press Esc, let go of D, press Esc again. The penguin stays still. Before, it turned a little by itself. With D still held, it goes on turning.
6. Level 01, at the start: turn around the barrels and boxes by the plane. They look as always.
7. A new Windows build: the .exe, the window and the taskbar show the penguin on the snow. If Windows still shows the old one, copy the .exe to another folder: Windows remembers icons.

8. The web build, Level 01, walking with W: go to another tab and come back. The pause is open, the penguin is where it was, and the song is stopped. Resume: the penguin stands still until a key is pressed, and the song goes on.
9. The same page: click outside the game. It does not pause.
10. Level 01: F2, then click at the far right of the screen. The panel closes and the penguin does nothing.
11. Level 01: hold S, press Esc, let go of S. Resume is lit, not Menu. S again: it goes to Restart. With a gamepad: the stick down and B.
12. Level 01: F2, hold Space, F2. The penguin does not jump. Let go and press Space: it jumps.

### To undo

- The pause by itself: Tools > AfroPenguin Settings > Pause > Pause When Hidden = Off.
- The held stick or key: in `MenuButtons.cs`, take out the lines with `moveWaits` and `sendNavigationEvents`. The held jump: in `Jugador1.cs`, those with `pressLeftover`.

- The stick: in `Jugador1.cs`, leave only `Input.GetButton("Vertical")` in that line.
- The turn after a pause: in `Jugador1.cs`, take out the `if (turnLeftover)` block.
- The page: restore `Assets/WebGLTemplates/Itch Embed` from git; Unity's icon is in `Assets/Not Used`.
- Barrels and boxes: Max Size = 4096 on the eight pictures.
- The icon: Project Settings > Player > Default Icon = `AfroPenguin - Logo 02 (Not Used)`.
- A picture: Non-Power of 2 = To Nearest, Compression = Normal Quality.
