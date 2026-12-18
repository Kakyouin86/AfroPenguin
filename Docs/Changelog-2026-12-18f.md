# AfroPenguin: changelog 2026-12-18f, story texts off the screen edges (#AFRO-TEXT-MARGIN1)

### Summary
```
The story texts of Intro 01 and the three endings keep 60 units from the sides of the screen; Good Ending (size 28) and Bad Ending with a bottom margin and their boxes adjusted by Leo, both clear of "click para cont." (#AFRO-TEXT-MARGIN1)
```

### Description
```
TEXT MARGINS (#AFRO-TEXT-MARGIN1). Leo, 2026-12-18: "esto esta MUY pegado a los márgenes. trata que tenga algo de espacio" (Intro 01), "idem los ending si se puede". The story text of 02 - Intro 01, 07 - Good Ending, 08 - Bad Ending and 09 - Super Bad Ending stretches over the whole canvas (1066.67 wide) with TMP margins 0, so the letters touched both sides. All four: TMP Extra Settings > Margins, Left 60, Right 60.
ENDINGS AND "click para cont." Leo, on the first try: "ojo con eso, que se encima, el click". With the side margins the last line of Good and Bad got long enough to run under the click button, in the bottom right corner (glyphs up to about 32 units from the bottom of the 231-unit text box under the picture). Leo on the next try: Super Bad "estaba bien antes" (its last line is short and ends far left of the click). Final state of each:
- 07 - Good Ending: Leo's own edit, saved from Unity: size 28 (was 30), bottom margin 40 (was 5.4), the text rect taller (anchored y -185, height delta -338.3, was -184.51 / -369.01: about 31 units more at the top). At size 30 in the old box it needed about 217 units, more than the room above the click.
- 08 - Bad Ending: Leo's own edit, saved from Unity: size 30, bottom margin 40, the text rect moved down 11.7 units (anchored y -196.25, height delta -367.51). The same save rewrote the file in Unity 2020.3.49's format (new default fields: RaycastPadding, WrapAround, LightingSettings...), no change in play.
- 09 - Super Bad Ending: size 30 and bottom margin 5.4 as before; only the side margins.
- 02 - Intro 01: the three paragraphs go from 3 + 2 + 3 to 3 + 3 + 4 lines (estimated: 48 characters fit in 1066 units at size 30, 43 now). To keep the block the same height (and away from "click para cont."), the gap between paragraphs goes from three empty lines to two (only line breaks changed, not a word).
```

### If something fails
- An ending text touches "click para cont.": raise its Bottom margin (TMP > Extra Settings > Margins) or lower the font size one step.
- Intro 01 overlaps "click para cont.": lower its Left / Right margin.
- Intro 01's paragraph gaps back to three empty lines: add one line break between the paragraphs.
- Leo checked the four scenes in Unity on 2026-12-18: "Afro ya esta bien".
- The same Unity session rewrote the 12 font assets in Assets/Fonts/Not Used on import: the internal name now matches the file ("Kirby Font" > "Kirby Font (Not Used)"), with its hash codes and TMP's newer default fields. Nothing in the build uses them.
