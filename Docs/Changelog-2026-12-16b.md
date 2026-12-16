# AfroPenguin: changelog 2026-12-16 (b), fonts (#FONTS-SYNC3)

### Summary
```
Fonts: five more in the shared set, as "(Not Used)" (#FONTS-SYNC3)
```

### Description
```
New in Assets/Fonts/Not Used, as "(Not Used)": Broken Console Regular Font, Broken Console Bold Font, Broken Console Bold Shadow Font, Game Over Font and Victory Bold Font. The shared set is now 112 fonts, the same files in every project. No scene, prefab or setting changed: nothing changes in the game, and they go in no build.
Broken Console and Victory Bold have no "¿" or "¡"; Game Over has no "ü".
Broken Console is (c) 2021 Arterfak Project and Victory Bold (c) 2021 IHDSTD, both with no licence file: check before using them in a build. Game Over is by fodkito (2009), Creative Commons BY-SA 3.0 as written inside the font: it asks for credit.
```

- **The fullest version of each:** the characters of every font of the set were counted and compared with every other copy found (all the projects and the asset library). No other copy has more characters.
- **Checked:** same files in every project (by content), no repeated GUID. Not opened in Unity yet with these five.
- **To undo:** delete the five fonts with their `.meta`.

### To test (Leo)
Open the project: Console without red; the texts look as always.
