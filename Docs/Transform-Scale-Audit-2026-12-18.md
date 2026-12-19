# AfroPenguin - Transform Scale Audit (2026-12-18)

Every object below draws pixel art (sprite, UI image, text, tilemap, particles) through a Transform whose scale is not 1 (flips to -1 are fine and not listed). The scale is listed where it is AUTHORED: the scene or prefab that holds it, or the prefab override in a scene. A scaled parent is listed once and "Draws" shows what it carries underneath.

Categories, worst first:

1. **Fractional scale** - the art is resampled; pixels come out uneven (some 1 px, some 2 px) or squashed. Fix first.
2. **Integer scale** (x2, x3) - pixels stay square but bigger than the rest of the game (mixels).
3. **Particles** - a scaled particle system scales its particles when its Scaling Mode is Hierarchy or Local (shown in "Draws"); the pixels of the particle texture grow or shrink. Shape mode only moves the emitter and is filed under 4.
4. **Text / solid colour / no sprite** - no sprite art underneath (plain colour, text, or a renderer without a sprite); matters for pixel fonts.
5. **Zero** - hidden at rest, grown by an animation or code (pop-ins). Runtime scaling, review case by case.
6. **World-space canvas** - the canvas scale is its pixels-per-unit; expected, listed for completeness.

How to fix without scaling: re-export the sprite at the size it is shown, or change the sprite's **Pixels Per Unit**, or use the Sprite Renderer / Image **Draw Mode Sliced or Tiled** with a Size for stretchable pieces (roads, frames, bars).

Watch for **compensation**: a parent scaled up and a child scaled down (or the reverse) so the art "looks right". Both rows are listed; the real size is the product, and it almost never lands on whole pixels.

Reading the tables:

- **Where = Transform**: a plain object of that scene/prefab. Fix it right there.
- **Where = prefab override of X**: the prefab X is fine; this scene changed the scale of its copy. Fix in the scene (right-click Scale > Revert), the prefab is not touched.
- **Where = Transform, added inside an instance of X**: an object added by hand under a copy of prefab X in this scene.
- **Prefab sections** say which scenes reference the prefab (directly, or through another prefab). Fixing the prefab fixes all of them.
- **Draws**: the sprites under the scaled object; `[Sliced]`/`[Tiled]` = draw mode, `[renderer off]` = renderer disabled in the asset (may be switched on by code), `prefab X` = a prefab instance underneath, `particles (mode)` = particle scaling mode.

Source: read-only scan of the .unity / .prefab / .anim YAML (2026-12-18). Nothing in the game was changed.

## Highlights (read this first)

- `Hearts/Mini-Heart` x7 at **0.2**.
- `Canvas/HealthBar` at **1.25 x 1** (stretched sideways).
- `Canvas/Social Links` at **0.556**.
- `Cueva/Detalles` x6 at **x20..x40 by x20** (`grounds.png`).
- The level explosions (for example `Avión Explosion` at **x5**) are prefab overrides of a third-party particle prefab: the prefab is fine, the scene scales its copy.

## Summary (scenes + prefabs, backups excluded)

| Category | Objects |
|---|---|
| Fractional scale (pixels squashed / stretched unevenly) | 9 |
| Integer scale (pixels bigger than the rest of the art) | 6 |
| Particles (particle size follows the scale) | 12 |
| Text / solid colour / renderer with no sprite | 9 |

Third-party packages (Adventure Creator, Rewired, Corgi, ...) were skipped: 3 hits there.

`(*)` = several objects with the same name pattern (numbered copies) grouped in one row.

## Scenes in the build

### `Assets/Scenes/01 - Main Menu.unity`

| Cat | Object | Count | Scale (x, y) | Draws | Where |
|---|---|---|---|---|---|
| 1 | `Canvas/Social Links` | 1 | 0.5556, 0.5556 | Social Instagram - 01.png, Social Itch.io - 01.png, Social YouTube - 01.png | Transform |
| 4 | `Canvas/RawImage` | 1 | 1.3846, 1.281 | UI RawImage x1 | Transform |
| 4 | `Canvas/Sub Text` | 1 | 1.8125, 1.8004 | none [Sliced] | Transform |
| 4 | `Canvas/Title Text` | 1 | 1.7125, 1.2126 | UI TMP text x1 | Transform |

### `Assets/Scenes/03 - Intro 02.unity`

| Cat | Object | Count | Scale (x, y) | Draws | Where |
|---|---|---|---|---|---|
| 4 | `Canvas/10 Pesos` | 1 | 2.3626, 1 | UI RawImage x1 | Transform |
| 4 | `Canvas/100 Dólares` | 1 | 2.35, 1 | UI RawImage x1 | Transform |
| 4 | `Canvas/100 Pesos` | 1 | 2.3626, 1 | UI RawImage x1 | Transform |

### `Assets/Scenes/04 - Intro 03.unity`

| Cat | Object | Count | Scale (x, y) | Draws | Where |
|---|---|---|---|---|---|
| 4 | `Canvas/Cerveza` | 1 | 1, 2.1758 | UI RawImage x1 | Transform |
| 4 | `Canvas/Corazones` | 1 | 1.1509, 1 | UI RawImage x1 | Transform |
| 4 | `Canvas/Puchos` | 1 | 1, 1.4768 | UI RawImage x1 | Transform |

### `Assets/Scenes/06 - Level 01.unity`

| Cat | Object | Count | Scale (x, y) | Draws | Where |
|---|---|---|---|---|---|
| 1 | `Canvas/HealthBar` | 1 | 1.25, 1 | none [Sliced], Bar.png, Heart.png | Transform |
| 1 | `Hearts/Mini-Heart (*)` | 7 | 0.2, 0.2 | Mini-Heart.png | Transform |
| 2 | `Cueva/Detalles (*)` | 6 | 20..40, 20 | grounds.png | Transform |
| 3 | `Avión & Boxes/Avi\xF3n Explosion` | 1 | 5, 5 | particles (Hierarchy) | prefab override of `Assets/Package Manager Assets/Hovl Studio/Procedural fire/Prefabs/Explosion.prefab` |
| 3 | `Avión & Boxes/Avi\xF3n Fuego` | 1 | 20, 20 | particles (Local) | prefab override of `Assets/Package Manager Assets/Hovl Studio/Procedural fire/Prefabs/Magic fire pro orange.prefab` |
| 3 | `Avión & Boxes/"Avi\xF3n Fuego"/Smoke` | 1 | 3, 3 | particles (Local) | prefab override of `Assets/Package Manager Assets/Hovl Studio/Procedural fire/Prefabs/Magic fire pro orange.prefab` |
| 3 | `Efectos/Efecto Magia (*)` | 7 | 20, 20 | particles (Hierarchy), particles (Local) | prefab override of `Assets/Package Manager Assets/Magic VFX/Magic VFX - Ice (FREE)/Prefabs/Ef_IceMagicGlowFree01.prefab` |
| 3 | `End Goal Objectives/Particle System` | 1 | 6, 6 | particles (Local) | Transform |

## Prefabs

### `Assets/Stuff/BalaBlazer.prefab`

Referenced in scenes: 06 - Level 01 (build).

| Cat | Object | Count | Scale (x, y) | Draws | Where |
|---|---|---|---|---|---|
| 3 | `BalaBlazer/ProyectilRayoFuego` | 1 | 0.5, 0.5 | particles (Local) | Transform |
