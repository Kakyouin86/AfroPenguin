# AfroPenguin: changelog 2026-12-18, screen shape: the same 16:9 picture on every screen (#SCREEN-SHAPE1, #UI-EXPAND1)

### Summary
```
Screen shape: the same 16:9 picture on every screen, black bars where it does not fit (Settings > Screen Shape); every canvas on Expand; single instance (#SCREEN-SHAPE1)
```

### Description
```
SCREEN (#SCREEN-SHAPE1). A narrower screen (16:10 laptop, 4:3, the 960x600 web frame) cut the sides of the picture. New GameScreenShape (creates itself in Play): every camera draws the 16:9 picture, black bars where the screen does not fit. Settings > Screen Shape: Keep 16x9 Picture / Exact 16x9 (default here) / Fill Screen (as before). Live in Play; every change in the diagnostics log.
CANVASES (#UI-EXPAND1). Every canvas on Expand: identical at 16:9, never cut on another shape.
PLAYER SETTINGS. Force Single Instance on, as the other games.
Before/after screenshots: Docs/Screenshots/Screen-Shape-2026-12-18. Details and how to undo: Docs/Revision-Screen-Shape-2026-12-18.md.
```
