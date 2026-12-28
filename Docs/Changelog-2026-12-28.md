# Changelog 2026-12-28: the loading bar; the F2 panel without capitals

The version is the same. Nothing was published.

## The loading bar only goes forward (#WEB-BAR1)

- **Seen by Leo in every game:** under the Unity logo the bar loaded twice, or loaded and then went back.
- **Why:** Unity's own number counts files, not their size: it jumped, waited a long time near 60 %, and could go back when another file started.
- **Now:** the bar follows the bytes that arrive (85 % of it) and goes on, slower and slower, while the game starts. It never goes back.
- **Where:** `Assets/WebGLTemplates/Itch Embed/index.html`. Nothing inside the game changed.
- **Checked:** the bar recorded frame by frame in one game of each kind of page: never one step back.

## The F2 panel without shouting (#F2-CAPS1)

- **Before:** the titles were turned into capitals by the code, and some switches were typed in capitals to stand out.
- **Now:** titles and switches are written like the rest of the game: "No damage: On".
- **Checked:** only the texts changed in the code. The names of the keys stay as they are.

## No hover sound with a finger (#FINGER-HOVER1)

- **Before:** to a menu a finger is a mouse, so one tap was heard as going over the button and then as the press.
- **Now:** with a finger only the press sounds. With a mouse, keys or a gamepad nothing changed.
- **Where:** `GameFingerHover.cs` (new, the same file in every game that has it), used by `MenuButtons.cs` and `MenuSocialLink.cs`.
- **Checked:** by a script in a copy, the main menu with a mouse and with a finger. Not on a real phone.
