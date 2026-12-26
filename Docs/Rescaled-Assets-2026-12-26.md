# Re-scaled assets (2026-12-26)

**17 pictures** of the 25 that the game shows are drawn through a `Scale` that is not 1.

One line for each picture, or for each group of pictures with the same scale. The scale is the final one: the object and all its parents. A flip (-1) does not count, nor a difference under 0.002.

- **Read:** the scenes of the build and the prefabs they use, objects switched off included, and the pictures that an animation puts on a re-scaled object.
- **Final PPU:** the PPU of the file divided by the scale. Two pictures of one game with a different final PPU have pixels of a different size. It does not apply to the interface.
- **Not in the list:** 3D models, particles, text, the scale of the outermost Canvas, scales and pictures set by code while the game runs, and interface pictures whose size is changed with Width and Height and not with `Scale`.
- **To fix one:** export the picture at the size it is shown, or change its Pixels Per Unit, and put the `Scale` back to 1.
- **State:** a list only. Nothing in the game was changed.

It takes the place of `Transform-Scale-Audit-2026-12-18.md`, which was listed by object.

## Uneven scale (width and height do not grow the same: squashed or stretched): 10

| Picture | Scale (x, y) | PPU → final PPU | Times | Where | Set in |
|---|---|---|---|---|---|
| `Package Manager Assets/2D Ice Platform Pack/Platform/grounds.png` (from a package) | 20 x 20 · 40 x 20 | 100 → 5 · 2.5 x 5 | 6 | `06 - Level 01`: `Cueva/Detalles 04` and 5 more | Detalles |
| `Stuff/Bar.png`<br>`Stuff/Heart.png` | 1.25 x 1 |  | 1 | `06 - Level 01`: `Canvas/HealthBar/Border` and 1 more | HealthBar |
| `Stuff/Background.png` | 1.385 x 1.281 |  | 1 | `01 - Main Menu`: `Canvas/RawImage` | RawImage |
| `Stuff/100 Dólares.png` | 2.35 x 1 |  | 1 | `03 - Intro 02`: `Canvas/100 Dólares` | 100 Dólares |
| `Stuff/10 Pesos.jpg` | 2.363 x 1 |  | 1 | `03 - Intro 02`: `Canvas/10 Pesos` | 10 Pesos |
| `Stuff/100 Pesos.jpg` | 2.363 x 1 |  | 1 | `03 - Intro 02`: `Canvas/100 Pesos` | 100 Pesos |
| `Stuff/Corazones.jpg` | 1.151 x 1 |  | 1 | `04 - Intro 03`: `Canvas/Corazones` | Corazones |
| `Stuff/Cerveza.png` | 1 x 2.176 |  | 1 | `04 - Intro 03`: `Canvas/Cerveza` | Cerveza |
| `Stuff/Puchos.png` | 1 x 1.477 |  | 1 | `04 - Intro 03`: `Canvas/Puchos` | Puchos |

## Scale with decimals (pixels of different sizes): 7

| Picture | Scale (x, y) | PPU → final PPU | Times | Where | Set in |
|---|---|---|---|---|---|
| `Stuff/Mini-Heart.png` | 0.2 x 0.2 | 1 → 5 | 7 | `06 - Level 01`: `Hearts/Mini-Heart 03` and 6 more | Mini-Heart |
| `UI/Social/Social Facebook - 01.png`<br>`UI/Social/Social Instagram - 01.png`<br>`UI/Social/Social Itch.io - 01.png`<br>`UI/Social/Social Steam - 01.png`<br>`UI/Social/Social Twitter - 01.png`<br>`UI/Social/Social YouTube - 01.png` | 0.556 x 0.556 |  | 1 | `01 - Main Menu`: `Canvas/Social Links/Facebook Link` and 5 more | Social Links |
