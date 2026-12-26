# AfroPenguin: changelog 2026-12-25, vibration and version 3.01

### Summary
```
The gamepad and the phone vibrate when the penguin is hurt, dies or reaches the goal; version 3.01 (#VIBRATE1, #VERSION-01)
```

### Description

**Vibration (#VIBRATE1).** Leo: "todos deberian vibrar joystick en pc y obviamente celular". Hurt (0.7, 0.2 s), dead (1, 0.45 s), goal (0.5, 0.3 s). Only what is being played with: the gamepad used last, or the phone if a finger is on it; with the keyboard nothing. On Windows, Xbox gamepads and compatible; in a browser, Chrome and Edge. The game has no buttons for fingers yet, so on a phone it is felt only when it gets them. An iPhone does not let any web page vibrate it: only Android phones do. (`AfroPenguinVibration.cs`, `Jugador1.cs`, `GameVibration.jslib`)

**Settings > Vibration.** Vibration (Off, Gamepad Only, Phone Only, Gamepad And Phone = default) and Vibration Strength (0 to 1), which hides with Off. **Nothing was added to the game's menus.**

**Version (#VERSION-01).** 3.0 is **3.01** now, in Project Settings > Player > Version and in the text of the main menu. Leo: "A TODOS los juegos les ponemos xx.01 en su version. Project settings y main menu. Porque todos salen con novedades." The builds on itch.io still say 3.0 until the next upload.

**The glow of the campfires (#AFRO-FIRE-SOFT1).** Leo: "Lo suavizo. Si". The violet and orange glow ended in a straight line where it met the ground. Now it fades there. It is an option the material already had (`FireSphere1.mat`: Use Depth on, Depth Power 3); `Jugador1.cs` asks the camera for the picture it needs. If a computer cannot give that picture, the fires look as before. The old material is in `Materials/Not Used`.

**The corner of the ground far away, against the sky:** Leo chose to leave it.

**The health bar and the score (#AFRO-HUD1, 2026-12-26).** Leo: "la barra esta FUERA del contenedor y Score me parece que deberia tener tambien un outline".

- **The bar:** the light blue showed over the top and the left of its black frame, because the fill was bigger than the drawing of the frame. In `06 - Level 01`, `HealthBar` has a new child, `Fill Area`, as big as the inside of the frame, and `Fill` is in it.
- **The score:** white with a black outline, so it can be read over the snow. The letters are the same: `Arcade Classic Font (Outline)` is a copy of the font with room for the outline. The first one is not touched; the end screens and the story still use it.
- To change the outline: the material inside `Arcade Classic Font (Outline)`, Outline > Color and Thickness.

**itch.io pictures (#SHOTS-NEW1, 2026-12-26).** Nine, 1920 x 1080, from a small Windows build of a copy made only for the photos: the bar and the score as they are now, no glow cut in a straight line. Each one shows another place. Leo said yes to the nine. `Marketing/Itch.io Screenshots`, 01 to 09. The old ones are in `Not Used`, numbered 01, 02, 03... with no gaps (never "08 - 02"), here and in the all-games backup. They go up to itch.io with the 3.01 build.

### Checked

The bar and the score: in a Windows test build of a copy, with 100, 75, 50, 20, 5 and 1 of health: the fill is always inside the frame. Not seen in the browser.

The fires: in Play, in a copy of Level 01, three campfires at the Ultra quality and at the High one, which is the one of the web: no straight line, no errors. A web build was not made with this change.

Vibration: a web build of a separate copy, in Chrome made to act as a phone, with a pretend gamepad (the moments called by a script; nobody played the level):

- No errors on compiling. The main menu says v3.01.
- Gamepad used last: hurt 0.70 for 200 ms, goal 0.50 for 300 ms, dead 1.00 for 450 ms.
- A finger on the screen: the phone is asked to vibrate, 140 ms when hurt and 450 ms when dead; the gamepad nothing.
- Keyboard used last: nothing, with the gamepad still plugged in.

**Not checked:** a real gamepad and a real phone.

### To test (Leo)

1. Main menu: the version says **v3.01**.
2. With an Xbox gamepad: touch an enemy or a campfire (a short shake), lose all the life (a long strong one), reach the goal (a soft long one).
3. The same with the keyboard: the gamepad stays still.
4. AfroPenguin Settings > Vibration = Off: nothing, and Vibration Strength hides.

5. Level 01: walk up to a campfire and look at the glow against the ground: it fades, with no straight line. In the browser too.
6. Level 01: the health bar inside its frame, with all the life and with little. SCORE is white with a black outline, over the sky and over the snow.

### To undo

The bar: `Fill Area`, Left, Right, Top and Bottom at 0. The score: `ScoreText`, Font Asset = `Arcade Classic Font`.

The fires: `FireSphere1.mat`, Use Depth off.

Settings > Vibration = Off. For good: restore `Jugador1.cs`, `AfroPenguinSettings.cs` and its editor, and delete `AfroPenguinVibration.cs` and `Assets/Plugins/WebGL`.

## The page text and the devlog for the next build (#ITCH-NEXT1, 2026-12-26)

- New `Marketing/Itch.io Page/Description (next build).html`, Spanish and English: the controls line that says walk and turn, and the arrows.
- Devlog: `Marketing/Itch.io Devlogs/AfroPenguin - Devlog 02 (2026-12-25, ES-EN).md`, up to date with everything of these days. **NOT POSTED.**
- `Description (itch).html` was compared word by word with the live page: it said the new controls line, which was never on the page. Put back as the page is.
- Nothing went up to itch.io. The day of the build: that text, the "Last update" date in both languages, the nine screenshots and the devlog.
