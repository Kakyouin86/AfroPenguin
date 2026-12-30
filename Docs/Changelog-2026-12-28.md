# Changelog 2026-12-28: the game on a phone; the loading bar; the F2 panel without capitals

The version is the same. Nothing was published.

## The level is lighter on a phone (#PHONE-SPEED1)

- **Seen by Leo:** on his iPhone the level jerked: 34 to 49 frames a second, 58 in the menu.
- **Why:** three suns, and the second and third drew the level again each; and nine magic glows of 17 particle systems each, all working all the time, near or far.
- **Now, on a phone or a tablet only:** the main sun keeps its light and shadows, the other two only light; the glows and fires more than 60 units from the camera stop, and start again when it comes near. On a computer nothing changes.
- **Settings:** AfroPenguin Settings > Touch > Lighter On Phones (On or Off) and Glow Distance On Phones.
- **Where:** `AfroPenguinPhoneSpeed.cs` (new), `AfroPenguinSettings.cs`.
- **Checked:** the web build at phone size in a browser on the PC: about 73 frames a second before, 93 to 124 now, at the start of the level and walking. **Not yet measured:** on the iPhone.

## The game on a phone (#TOUCH1, #TOUCH-SWAP1)

- **Before:** no buttons for fingers. The web page told a phone that the game was for a computer.
- **Now, in the level:** a stick at the left (up and down walk, the sides turn), the jump at the right, the pause at the top right. A thumb can land anywhere on its half of the screen. They sit on the black bars beside the picture (#TOUCH-EDGES1), and go below it with the phone upright (#TOUCH-UPRIGHT1). On an iPhone, a finger that is still down is no longer lost when another one lifts (#TOUCH-LIFT1).
- **In the pause:** on a phone or a tablet, one more button over Menu, "Move: Stick" or "Move: D-Pad", changes the stick for four arrows at once (#TOUCH-STICK1). It starts with the stick (#TOUCH-STICK2). The game remembers it.
- **No punch button:** the punches are off in the level (#AFRO-PUNCH-OFF1). The browser also reports a finger as the left mouse button, which is the punch key: with fingers it no longer plays that animation.
- **The page (#WEB-PHONE1, #WEB-FULL1, #WEB-LANG1):** it loads on a phone, asks for a tap first (for the sound), in the language of the phone, draws sharp, and has a full screen button where the phone allows it. The notice "for a computer" is gone; a small line says that it was made for a computer first (#WEB-DESKTOP1), and on an iPhone or iPad another one speaks of the silent mode (#WEB-SILENT1).
- **Settings:** AfroPenguin Settings > Touch > Touch Controls, On or Off.
- **Where:** `AfroPenguinTouchControls.cs` (new), `GameTouchStick.cs`, `GameTouchFit.cs`, `GameFingers.cs` and `GameFingers.jslib` (new here, the same files in every game that has them), the pictures of `Resources/Touch Controls`; `Jugador1.cs`, `Golpe.cs`, `GameManager.cs`, `GameUI.cs`, `AfroPenguinVibration.cs`, `AfroPenguinSettings.cs`; the web page.
- **The story and the endings:** on a phone the button says "tocá para cont." and not "click para cont." (`ChangebtwScenes.cs`).
- **Checked:** the web build at phone size, lying down, with simulated fingers: from the menu to the level with taps; the stick walks and turns, the arrows too, the jump jumps, the pause opens, and Move changes one for the other. In a later build: the "tocá" text shows, and with the phone upright the menu, the first page of the story and the level read well, with the stick and the jump under the picture. **To be seen:** a real phone, with its speed.

## The loading bar only goes forward (#WEB-BAR1)

- **Seen by Leo in every game:** under the Unity logo the bar loaded twice, or loaded and then went back.
- **Why:** Unity's own number counts files, not their size: it jumped, waited a long time near 60 %, and could go back when another file started.
- **Now:** the bar follows the bytes that arrive (85 % of it) and goes on, slower and slower, while the game starts. It never goes back.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`. Nothing inside the game changed.
- **Checked:** the bar recorded frame by frame in one game of each kind of page: never one step back.

## The loading bar gets to the end (#WEB-BAR2, 2026-12-29)

- **Seen by Leo:** on the phone the bar went away before the end, and the loading looked cut. The game started well.
- **Why:** the last part of the bar is the start of the game, which nobody can measure. When the game was ready the bar went away at once, wherever it was.
- **Now:** when the game is ready the bar is seen full for a quarter of a second, and then it goes. Only on phones and tablets: on a computer it goes at once, as before.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`.
- **Checked:** in the web page, in a computer's browser with the size of a phone: the bar gets to 100 % and goes. Not on a real phone.

## The F2 panel without shouting (#F2-CAPS1)

- **Before:** the titles were turned into capitals by the code, and some switches were typed in capitals to stand out.
- **Now:** titles and switches are written like the rest of the game: "No damage: On".
- **Checked:** only the texts changed in the code. The names of the keys stay as they are.

## No hover sound with a finger (#FINGER-HOVER1)

- **Before:** to a menu a finger is a mouse, so one tap was heard as going over the button and then as the press.
- **Now:** with a finger only the press sounds. With a mouse, keys or a gamepad nothing changed.
- **Where:** `GameFingerHover.cs` (new, the same file in every game that has it), used by `MenuButtons.cs` and `MenuSocialLink.cs`.
- **Checked:** by a script in a copy, the main menu with a mouse and with a finger. Not on a real phone.

## A pressed button is seen, and a button that changes the scene waits for its sound (#MENU-PRESS1, #MENU-BLINK1, #PAUSE-SOUND1)

- **Before:** the action came in the same frame as the press. The menu went away before the press was seen, and the sound was lost under the change of scene.
- **A press:** the button looks pressed for 0.12 seconds and then does its action (since #MENU-BLINK2, below, it blinks for 0.35). The sound is heard at once.
- **A button that goes to another scene, or closes the game** (Play, Quit, Restart, Menu, View Ending): it blinks while its sound is heard, between 0.35 and 0.66 seconds, and then it goes. Closing the menu in that moment stops it.
- **Meanwhile** the other buttons take no press.
- **The pause:** it opened and closed in silence. It has a sound for each now. Settings > Menus: Pause Open Sound and Pause Close Sound. Empty = silent. The button Resume keeps its own sound.
- **To change it:** the times are at the top of `GameButtonPress.cs`.
- **Where:** `GameButtonPress.cs` (new), `MenuButtons.cs`, `GameManager.cs`, `AfroPenguinSettings.cs`.
- **Checked:** by a script in a copy, every button of the main menu and the pause: the sound at the press, the look, the time and the scene it goes to. Not on a real phone. The end screen uses the same code and was not run.

## Another sound when a button is pressed (#MENU-CONFIRM1)

- **Asked by Leo:** he likes this one more.
- **Now:** `UI Confirm (Arcade Pulse) - 02.wav`, short (0.3 seconds), in the main menu, the pause and the end screen. It sounds twice at once, because it is short and the music covered it.
- **Before:** `UI Confirm (Confirm 09) - 01.mp3`, kept in `Assets/Audio/Not Used`.
- **The blink** of a button that changes the scene is 0.35 seconds now: it follows the length of the sound.
- **Where:** Click Sound of the three Menu Buttons (scenes 01 and 06) and `MenuButtons.cs`.
- **Checked:** the code and the files, by reading. **Not heard yet** in a build.

## Every button of the menus blinks, always (#MENU-BLINK2)

- **Asked by Leo:** some buttons blinked and others only looked pressed. If it blinks, it always blinks.
- **Now:** every button of the main menu and the pause. The ones that stay in the menu blink for 0.35 seconds and then act. The ones that leave go on while their sound lasts, as before. Not the Move switch, which is only on phones.
- **To change it:** the times are at the top of `GameButtonPress.cs`.
- **Where:** `GameButtonPress.cs`.
- **Checked:** by a script in a copy, with the keys and with a click held for 1 second: every button of the main menu and the pause. Not on a real phone.

## The public texts, up to date (#DEVLOG-UPDATE1)

- **What:** Devlog 02, in Spanish and English. Not posted.
- **Now they tell:** the buttons that blink and the sound of the pause.
- **Where:** `Marketing/`.
- **Checked:** each line against the sections of this file. The texts wait for the next builds.

## A big download is announced on phones (#WEB-HEAVY1)

- **Asked by Leo:** the heavy games have to say so, and ask for Wi-Fi, on the same screen that says the game was made for a computer.
- **Now:** under "Tap to play": "Heavy game: it downloads about 100 MB. Connect to Wi-Fi." In the language of the phone (Spanish, Portuguese, French, German, Italian, Japanese; English for any other). The whole screen is now in Argentine Spanish, as this game: it was in neutral Spanish.
- **The number** is written in the page (`megabytes`), rounded, from the web build of today. If the game grows a lot, change it there.
- **On a computer** nothing changes.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`.
- **Checked** in a computer's browser with the size of a phone. Not on a real phone.

## A tap made while the game loads does not skip the studio's logo (#OSAKA-EARLYTAP1)

- **Reported by Leo,** in every game: touching the screen while the game loads skips "Osaka Studios".
- **Why:** the taps made during the load wait, and arrive all together when the game starts. The logo took them as a press.
- **Now:** on a phone or tablet the taps that arrive in the first 5 frames of the logo, or in its first 0.2 seconds, do nothing. On a computer nothing changes.
- **Later the same day** (#OSAKA-ONETAP1): at first the wait was 1.5 seconds, and Leo had to tap two or three times. Now one tap on the logo is enough.
- **One day later** (2026-12-29, #OSAKA-FINGER1), two more things. A web build could still use the 1.5 seconds kept with the scene by an older build, so the field has a new name, Tap Ready Seconds. And a quick tap could also press the button of the menu under the finger: on a phone or tablet the next scene now waits for the finger to go up, one second at most.
- **To change it:** the logo's scene, the object with OsakaStudios: Tap Ready Seconds. 0 = as soon as the taps made while the game loaded are over.
- **Where:** `OsakaStudios.cs`.
- **Checked:** in the web build, in a computer's browser with the size of a phone: the taps of the load do not skip it, one tap as soon as it is seen does, and nothing behind it is pressed. Not on a real phone.

## The notes of the first screen, all of one size (#WEB-TEXTSIZE1)

- **Reported by Leo:** on his iPhone "No sound? Turn off silent mode" was smaller than the other lines.
- **Why:** Safari makes long lines of text bigger by itself, and leaves the short ones.
- **Now:** Safari leaves them alone, and all of them are a little bigger (17, they were 15). Only on phones: a computer has no such screen.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`.
- **Checked** in a computer's browser with the size of a phone. Not on a real phone.

## The short sounds, whole on an iPhone (#WEB-SHORTSFX1)

- **Reported by Leo** on his iPhone: the confirm sound of the menus is hardly heard, as if a second of it came out in a tenth; the effects in general are weak.
- **Why:** Unity's sound files do not say how much silence was put before each sound. Safari takes the usual number of Apple and cuts the first 0.05 seconds. A short sound has almost everything there. Chrome cuts nothing, so it was never heard on a computer.
- **Now:** on an iPhone or iPad the page measures the cut with a test click, opens every sound of up to 20 seconds with some silence before it, and takes that silence off. Songs are left alone. If nothing is cut, nothing is done. A computer and the other phones do not enter here.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`.
- **Checked:** in a Chrome made to cut the sounds in the same way: the confirm sound inside this game sounds from 11 to 72 thousandths, as in the file; without the change, only the last 24 thousandths of it. **To be heard:** a real iPhone.

## An iPhone in silent mode muted the game (#WEB-RINGER1, 2026-12-29)

- **Reported by Leo, on his iPhone:** some games had no sound at all, or none until the first song.
- **Why:** Safari mutes the sound of a page while the phone is in silent mode, unless the page says that it plays, as a video does. A long song said it by itself when it started; short sounds never do.
- **Now:** the page says it from the start, so the game sounds in silent mode too. The line "No sound? Turn off silent mode" shows only on an iPhone too old to be told (before iOS 17). Music of another app may stop while the game is open.
- **Only on an iPhone or iPad:** nothing changes on a computer, nor on Android.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`. Nothing inside the game changed. The test build got the same page.
- **Checked:** in a computer's browser that says it is an iPhone, the page asks for it and the line is gone; as a computer, it asks for nothing. Not heard on a real iPhone yet.

## The infotips, up to date (#INFOTIPS2, 2026-12-29)

- **Asked by Leo:** every field of the Inspector with its infotip, in every game.
- **Now:** `SocialIconsRow.cs` (the network, shown or hidden, its page, the row); the Settings say that one tap skips the logo on a phone.
- **Only texts:** the game plays the same.
- **Checked:** every field that the Inspector shows, in the scripts of the game (not in the packages it uses).

## Everything looked at once more (#REVIEW-ALL1, 2026-12-29)

- **Asked by Leo:** look again at everything done in these days, and nothing for phones may touch the game on a computer.
- **After a stutter (#STUTTER-CAP2):** on a phone the game catches up 0.1 s at most: one long frame no longer brings a second one behind it. New: `GamePhonePace.cs`. On a computer nothing changes.
- **The tap that skips the logo:** an iPad that says it is a Mac is known by its first finger. A Mac never gets the times of a phone.
- **The full screen button of the web page** never shows on an iPhone, where it cannot work.
- **The keys after a press:** if the menu gave the keys back while a button blinked, they stayed off. They come back with the end of the blink (`GameButtonPress.cs`).
- **The F2 panel (#GUI-OPEN1):** closed, it costs nothing: it is drawn by `GameOpenPanel.cs`, which is on only while the panel is open.
- **Infotips and notes** that no longer said the truth: corrected.
- **Checked:** in the final web build, at the size of a phone and of a computer: the logo, the menu, the story, the level (stick and keys), the pause and the F2 panel: no errors. Not on a real phone.

## What a phone needs is in the project (#WEB-FOR-PHONES1, 2026-12-29)

- **Asked by Leo:** everything inside each project, the same in every game.
- **What:** when Web is built (Tools > Build, or File > Build), the files named in `Web Build For Phones.txt` go in lighter, for the memory of a phone. When the build ends every file is put back as it was.
- **Windows, Mac and Linux** never pass through it: those builds are as always.
- **To know:** there is one Web build, so a browser on a computer gets the same lighter files.
- **If Unity closes in the middle of a Web build,** the files are put back when the project is opened again.
- **Where:** `WebBuildForPhones.cs` and `Web Build For Phones.txt`, beside `BuildAllPlatformsTools.cs`.
- **In this game:** the list is empty: it fits as it is.

## The Move button blinks (2026-12-29, #MENU-BLINK3)

- **What:** on a phone, the button of the pause that changes the arrows for the stick was the only one that did not blink. It changes at once and blinks.
- **On a computer** nothing changes: that button is not there.
- **Where:** `GameUI.cs`.
- **Checked:** it compiles. Not checked: a phone.

## The first Play after a change is faster (2026-12-30, #PLAY-FAST1)

- **Asked by Leo:** Play took too long.
- **Why:** on the first Play after any change, the Missing Reference Checker opened every prefab of the project, one by one.
- **Now:** on Play it only looks at the open scene, and so does the Missing Script Checker.
- **To check the prefabs:** Tools > Checkers > Run Missing Reference Check Now. Good to do before a release.
- **Only in the editor:** the game does not change and no build has to be made again.
- **Where:** `MissingReferenceCheckerTools.cs`, `MissingScriptCheckerTools.cs`, `PlayModeRunSettings.cs`. The same change in every project.
- **Checked:** on copies, in Unity 2019, 2020, 2022 and 6: it compiles, and a broken reference in the scene is still found. Not checked: pressing Play by hand.

## Only this game in its notes (#ONLY-THIS-GAME1, 2026-12-30)

- Leo: "cada juego TIENE y DEBE tener solo lo suyo" and "Ningun juego debe nombrar a otro en notas. Son INDEPENDIENTES".
- The notes and the Marketing of this repository name no other game. Where an older note did, it says "the other project"; a shared font that has a game's name is a "display font".
- Only notes were changed: no code, no scene, no picture, no sound. The game is the same.
- To undo: `git revert` of this commit.
