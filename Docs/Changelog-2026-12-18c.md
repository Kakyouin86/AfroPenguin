# AfroPenguin: changelog 2026-12-18c, second review: whole game (#AFRO-PUNCH-OFF1, #AFRO-PERF1)

> **Correction (2026-12-18e, #AFRO-PERF1):** Mountains 07 is ON again. It is an exact copy of Mountains 01, but the copy is part of the v1.0 look: in forward rendering each copy adds its own light pass, so the lavender light hits the slopes twice. Without it the left mountain and the snow slope came out clearly darker and greyer (a Play render: about 80,000 pixels changed from the start camera). Turning it off for speed needs the same brightness some other way: Leo decides. The terrain change (instanced, plain shadows) stays: no visible difference.

### Summary
```
Second review, the whole game: the punches are off in the level since v1.0 (the punch keys only play the animation), shots made safe for the day they are on (#AFRO-PUNCH-OFF1); duplicate mountains off and the terrain drawn instanced (#AFRO-PERF1)
```

### Description
```
PUNCHES (#AFRO-PUNCH-OFF1). The Golpe and GolpeBlazer components on the penguin (AfroPenguin 7b) are OFF in 06 - Nivel 01, and have been since the first version: nothing ever spawns a shot, Fire1 / Fire2 only play the punch animation. So #AFRO-SHOTS1 / #AFRO-SHOTS2 change nothing in play (18b said "the punches hit for the first time": wrong). Not turned on here: it is a design call (Leo). Ready for that day:
- The punch shot's collider is a trigger now (the special one already was): a solid shot moving at 3 u/s in front of a penguin walking at 15 blocked the penguin or pushed it sideways.
- Settings > Level > Shots Destroy defaults to Enemies Only: with pickups, a shot took the bad ones (notes, beer, cigarettes: -794 in all) away with no penalty.
- The itch page listed punch and mouse-camera controls (added in 18b): both out again (the punches are off, the mouse camera object is inactive).
PERFORMANCE (#AFRO-PERF1). Mountains 07 was an exact copy of Mountains 01 (same place, same 10 mountains and colliders): every mountain drawn, shadowed and collided twice. Mountains 07 is now off (not deleted). The terrain is drawn instanced and casts plain shadows (was Two Sided).
```

### Not changed (for Leo)
- **Punches: Leo decided to leave them OFF (2026-12-18)**, as every version so far played. If they are ever turned on (AfroPenguin 7b > Golpe and GolpeBlazer): an enemy and a fire go, the goal stays, the penguin is never blocked by its own punch.
- **View Ending after a Game Over** still opens an ending (0 points = Bad, over 100 = Good), as in v1.0.
- Touching an enemy plays the death animation even when it is not lethal (or in God mode); in the air it lasts until landing.
- Main Camera has HDR on and the Frost effect does a full-screen pass every frame; the web build starts on quality High.
- Enemy Model 06 patrols outside the level (no collider, harmless).

### If something fails
- Mountains 07 was turned back on (see the correction at the top).
- Compiled with Unity 2020.3.49f1's compiler, 0 errors. **Not played yet.**
