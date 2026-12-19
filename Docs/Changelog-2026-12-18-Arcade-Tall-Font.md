# Changelog 2026-12-18: the Arcade Tall 6x11 font (#ARCADE-TALL-FONT1)

Leo, 2026-12-18: "Esta fuente COPIALA A TODOS LOS DEMAS PROYECTOS Y COMITI! TODOS EH".

- **New font, nothing uses it yet:** `Assets/Fonts/Arcade Tall 6x11 Bitmap.asset` (TextMeshPro), with its `Sheet.png` (the letters, to view or edit) and `Atlas.png` (what the font samples). An original arcade-style bitmap font: tall condensed 6 x 11 capitals, 2-pixel strokes, a dark outline all round, the face shaded from white at the top to grey at the bottom, monospaced on 8 pixels. A-Z, the accented capitals of English / Spanish / Portuguese / French / German / Italian, 0-9 and ! ? . , : - ' / ¡ ¿ _. To use it: pick it in a TextMeshPro text, font size a multiple of 8 for whole pixels (32 = 4 screen pixels per font pixel); the text colour tints the white face and keeps the shading and the outline.
- **Shader added:** `Assets/TextMesh Pro/Shaders/TMP_Bitmap-Colored.shader` ("TextMeshPro/Bitmap Colored"), the one the font's material uses: it multiplies the atlas by the text colour, so the dark outline stays dark. Nothing else uses it.
- **Generator:** `Tools/arcade_tall_font.py`, the same file as in every other game. `python Tools/arcade_tall_font.py` from the project root rebuilds the three files after a letter changes; it finds the shader by its name and keeps the GUIDs, so nothing that uses the font breaks.
- **If it fails:** pink or invisible letters → the material lost its shader: check the Bitmap Colored shader is in the project and rerun the generator. Squares → the atlas did not import: reimport `Arcade Tall 6x11 Atlas.png`.
- **To undo:** delete the three `Arcade Tall 6x11` files (+ `.meta`) and `Tools/arcade_tall_font.py`, and the shader (+ `.meta`).
- Not seen in Unity yet: imported when the project is opened.

- **Shader fix (#ARCADE-TALL-FONT2):** Unity 2019 / 2020 stopped on "Shader error in 'TextMeshPro/Bitmap Colored': undeclared identifier 'UIGammaToLinear'": that helper is in UnityUI.cginc only from Unity 2022. The shader now carries the same curve itself (BitmapColoredGammaToLinear), so it compiles in every version; the file is the same in every game. If it fails: another "undeclared identifier" in this shader → the same kind of helper missing in this Unity: copy its body into the shader.
