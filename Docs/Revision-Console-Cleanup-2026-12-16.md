# AfroPenguin: console cleanup (#CONSOLE-CLEAN1, 2026-12-16)

Leo opened the game and saw red and yellow messages that got lost. None of them came from the game: they came from demo scenes and packs it does not use.

**Rule:** nothing is deleted. What the game does not use goes to a `Not Used` folder next to where it was, with "(Not Used)" in its name and the same GUID. What is broken is repaired, because a missing script gives its red error inside `Not Used` too. The fonts are in `Changelog-2026-12-16.md` (#FONTS-SYNC2).

## What was wrong and what was done

Paths are inside `Assets/Package Manager Assets/`, except the last one.

| # | Message | Cause | Done |
|---|---|---|---|
| 1 | Red x10: "You are trying to replace or create a Prefab from the instance 'Exploson1' that references a missing script" (1 to 10, and 'Point light') | The 10 prefabs of `Fx Explosion Pack` use a script that was never in the project | The missing script taken out (2 per prefab); moved to `Fx Explosion Pack/Not Used/Prefebs (Not Used)/`. The explosions can be used |
| 2 | Missing scripts in `Fx Explosion Pack/SampleScene` | The same, in the pack's demo | Taken out; the scene and its lighting settings moved to `Not Used` |
| 3 | Red: "Prefab instance problem: Barrel_01 (6) (Missing Prefab...)", 12 barrels | The demo of `Medfan_BarrelsAndBoxes` pointed to an old GUID (`c17c49a8...`) of `Prefabs/Barrel_01.prefab` | Pointed to the one it has now (`38666585...`): the 12 barrels are back. Two missing scripts (post-processing) taken out. `Demo` moved to `Not Used` |
| 4 | Yellow: "Lighting data asset 'LightingData' is incompatible with the current Unity version" | Two light bakes of `Winter Background Mountains` from an older Unity, whose scenes are not in the project. They cannot be converted | Both folders moved to `Not Used`; the two files kept in `Old Lighting (Not Used)~` |
| 5 | None | `Hovl Studio/Procedural fire/Demo scene`: a demo, not used by the game | Moved to `Not Used` |
| 6 | Yellow: "Please remove the CanvasRenderer component from the [...] GameObject" | 10 demo scenes of TextMesh Pro, made with an older version | That component taken out in `Assets/TextMesh Pro/Examples & Extras/Scenes`. They stay there: package files keep their place and name. Unity added a `...Settings.lighting` next to each |

**Folders that end in `~`:** Unity does not read them, so they do not show in the Project window and give no message. The files are there, in Explorer and in git.

## How it was checked

The errors of the first opening were lost: the three games were open at once and Unity writes one `Editor.log` for all. So each game was copied apart and opened from scratch (no `Library`, Unity 2020.3.27f1, command line), reading the Console after the import and after opening every scene.

| | Before | After |
|---|---|---|
| Red on the first opening | 11 | 0 |
| Yellow on the first opening | 1 | 0 |
| Opening every scene (45 scenes) | more, only in pack demos | 0 |
| Missing scripts, scenes and prefabs | 24 | 0 |

- The 10 scenes of the build gave no message before or after, and use no file of a `Not Used` folder.
- The project was then compared with the tested copy: the same files. No file and no GUID lost, none repeated.
- **Not checked:** playing the game. The builds are in `Changelog-2026-12-16.md` (#BUILD-ALL11).

## The project moved to the root of the repo

Before, the Unity project was in `AfroPenguin/`; now `Assets`, `Packages` and `ProjectSettings` are at the root. GitHub Desktop shows it as hundreds of files deleted and added until it is committed. Compared file by file with `9b28f13`: 1266 files, none missing, all the same except `Packages/manifest.json` and `packages-lock.json` (Visual Studio Editor package 2.0.17 > 2.0.23, editor only).

## If something fails

Every file as it was before is in the last commit (`9b28f13`, "v2.0"), under the old folder `AfroPenguin/`. To bring one back:

```
git show "9b28f13:AfroPenguin/Assets/<path>" > "Assets/<path>"
```

For one that moved, bring its `.meta` back too and delete the copy in `Not Used`: two files with the same GUID make Unity give a new one to one of them.
