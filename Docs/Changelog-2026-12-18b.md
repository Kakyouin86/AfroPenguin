# AfroPenguin: changelog 2026-12-18b, review of the 12-17/12-18 revision (#AFRO-SHOTS2, #AFRO-FALL1, #AFRO-CHEATS2, #AFRO-SCENES2)

> **Correction (2026-12-18c):** the punches still hit nothing in play. The Golpe and GolpeBlazer components on the penguin are off in 06 - Nivel 01 (since v1.0), so no shot is ever spawned; #AFRO-SHOTS2 only matters once they are turned on. See Changelog-2026-12-18c.md.

### Summary
```
Review of the revision: the punches hit for the first time (#AFRO-SHOTS2), falling out of the level is a game over (#AFRO-FALL1), a cheat jump from the pause or the end screen no longer freezes the game (#AFRO-CHEATS2), Play's default scene (#AFRO-SCENES2)
```

### Description
```
PUNCHES (#AFRO-SHOTS2). The shots never hit anything, in v2.0 either: there is no Rigidbody on the shots, the enemies or the pickups, and Unity sends no trigger between two colliders when neither has one. #AFRO-SHOTS1 (what a shot destroys) was right in code but never ran. Bala and BalaBlazer now carry a kinematic Rigidbody (no gravity, no physics push): a punch destroys the enemies, fires and pickups it flies into, as Settings > Level > Shots Destroy says, and still flies through solid walls, as before. The texts that said "as v2.0 played" are corrected (v2.0 hit nothing).
FALLING (#AFRO-FALL1). Nothing caught a penguin that fell out of the level: it fell for good, no game over. New Settings > Level > Fall Out Of Level: Game Over (default) when it falls Fall Depth (20) under the lowest point the terrain can have; Nothing = as v2.0. God mode does not cover it.
CHEAT JUMP (#AFRO-CHEATS2). F2 > Go to scene from the pause or the end screen kept time at 0: the Osaka Studios logo stayed black for good. Time now runs again at the speed picked in the panel.
SCENES (#AFRO-SCENES2). MenuUI's default scene was "Nivel 01" while the menu has "Intro 01": a Reset of the component skipped the intros. Default now "Intro 01" (the scene itself already said so: no change in play).
Texts: the cheat panel header said the penguin walks while the panel is open (it waits); the logo-skip summary comment sat on the screen-shape property. The screen-shape doc cited a "before" screenshot that is identical to its "after" one: corrected.
```

### If something fails
- Punches now kill too much or too little: Settings > Level > Shots Destroy. To go back to v2.0 (punches hit nothing): remove the Rigidbody from `Assets/Stuff/Bala.prefab` and `BalaBlazer.prefab`.
- A game over while playing normally: Settings > Level > Fall Out Of Level = Nothing, and tell the assistant where it happened (the log line says "Died (fell out of the level)").
- **Not played yet**: the punches (#AFRO-SHOTS2) need a Play test: punch an enemy, a coin, a fire, the goal (it must stay).
