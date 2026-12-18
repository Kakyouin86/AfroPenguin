# AfroPenguin: changelog 2026-12-18e, missing references and animations check (#AFRO-FONTS1, #AFRO-TMP1, #TOOLS-ANIM1)

### Summary
```
Missing references and animations checked in the whole project: nothing broken reaches the build; 12 font assets nobody uses out of Resources (#AFRO-FONTS1, about 3 MB less in every build: 6.6 MB of files, the atlas images are stored as text); TMP's line-breaking files back (#AFRO-TMP1); audit_animators no longer stops on an old controller (#TOOLS-ANIM1)
```

### Description
```
FONTS (#AFRO-FONTS1). Everything inside a Resources folder goes into the build whether it is used or not. TextMesh Pro/Resources/Fonts & Materials held 18 font assets (11 MB); 12 of them are used by no scene, prefab, material or setting and no script loads them by name. Moved, with their .meta (same GUIDs), to Assets/Fonts/Not Used as "<name> (Not Used).asset": Astron Boy, Fighting Spirit, Killer Instinct, Kirby, Liberation Font, Perfect Dark, Ponderosa, Press Start 1, Press Start 2, Super Mario Bros 2, Super Mario Bros 3, The King Of Fighters. The ones the game uses stay: LiberationSans SDF (+ Fallback, + its two materials), Mana, Arcade Classic, Barkentina 1, Super Mario Bros 1.
TMP LINE BREAKING (#AFRO-TMP1). TMP Settings pointed at "LineBreaking Leading Characters" and "LineBreaking Following Characters", which were missing from the project. Copied back from TMP's own files (same GUIDs as in TMP Settings). Only changes where a line may break next to some punctuation.
TOOLS (#TOOLS-ANIM1). Tools/audit_animators.py now reads transitions that point at a state in another file instead of stopping with an error. Same file in every project.
```

### Checked (2026-12-18, read-only scans of every YAML file, Unity closed)
- **Missing references (dead GUIDs) in what the build uses** (the 10 build scenes, Resources, Project Settings, followed asset by asset): only leftovers that do nothing. The Hovl fire materials keep an old "_TextureSample0" slot their shader does not have; Glow_Ice_02add / Glow_Ice_06 lost their emission map in the pack itself (v1.0 already looked like this; left as is); TMP's Examples fonts in Resources keep their dead source .ttf (static atlases).
- **Missing scripts in the build:** none (the TMP Examples scenes use the old UnityEngine.UI.dll GUIDs, which Unity maps itself; not in the build).
- **Sprites / sub-assets that point at an ID no longer in their file, broken references inside a scene or prefab:** none.
- **Animations:** the two controllers and their clips are fine; the only clip with a dead event (OnFadeComplete) is Stuff/Not Used/Fade Out Animation.
- **Not Used:** nothing the build uses lives in a Not Used folder. All backups kept.
- **Tools:** the shared Editor tools and the Diagnostics pair are the same files as the source project's; SharedToolsProject.cs declares the same members.

### If something fails
- A text shows the wrong font or TMP logs "font asset not found": move that font asset back from Assets/Fonts/Not Used to TextMesh Pro/Resources/Fonts & Materials (with its .meta) and remove " (Not Used)" from its name.
- Unity must be closed for the move; on opening, the font assets keep their GUIDs, so nothing is relinked. **Not played yet.**
