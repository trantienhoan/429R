# Castle Skulls

The skull family of `plan/art/Skulls/README.md` (Step 4A of `plan/game/429-Hunt-Plan-Final.md`), modelled 2026-12-28. One material, one 512 texture with a glow map. Everything is made by script; `Castle_Skulls.blend` is the editable result.

## Models

| Mesh | For | Triangles, old -> new |
|---|---|---|
| Castle_Skull_Stuffs | Skull_Stuffs (magic hat) | 1084 -> 574 |
| Castle_Skull_Chaos | Skull_Chaos (magic hat) | 1084 -> 568 |
| Castle_Skull_Chip | Skull_2 | 1056 -> 550 |
| Castle_Skull_Grump | Skull_3 | 1056 -> 580 |
| Castle_Skull_Candle | Skull_And_Candle | 1256 -> 748 |
| Castle_Skull_Curse, _Curse_Big | Skull_Candle_Purple, _Big (not used in the game today) | 1256 -> 748, 1284 -> 744 |
| Castle_Skull_Mask_000 | Skull_Mask.000 and .001 (the two old ones are the same shape) | 1016 -> 616 |
| Castle_Skull_Mask_002, _003 | Skull_Mask.002, .003 (half masks) | 556 -> 316, 624 -> 294 |
| Castle_Skull_Neutral | the skull on the spiders' backs | 1084 -> 532 |
| Castle_Skull_Giant, _Mini | Giant_Skull, Skull_Mini (slot 2 = the eyeballs) | 2056 -> 982, 2056 -> 404 |
| Castle_Skull_Drop_000 to _004 | Skull_drop.000 to .004 | 1572 -> 652 together |

Size, origin, resting base, the way it looks, the wicks' tops and the masks' eye openings are the old models'.

## Rebuild

From this folder, `blender` being Blender 5.3 and Python through uv:

1. `uv run --python 3.12 --with numpy --with pillow python paint.py` writes `Textures/`.
2. `blender -b --factory-startup -P model.py` writes `Castle_Skulls.blend` and `Export/Castle_Skulls.fbx`. With names after `--` (for example `-- Chip Grump`) only those, into `Export/Castle_Skulls_part.fbx`.
3. `blender -b --factory-startup -P validate.py -- Export/Castle_Skulls.fbx [unity_dump.json]` reads the FBX back: triangles, bounds, closed shells, normals, UVs. The dump is Unity's own numbers for the old meshes; without it only the health checks run.
4. `blender -b --factory-startup -P look.py -- <pictures folder> <unity_dump.json>`, then `uv run --python 3.12 --with pillow python sheets.py <pictures folder>`: before and after pictures.

`kit.py` holds the tools (cut heads, sockets, teeth, booleans, the axis change), `layout.py` the texture's cells. Unity (x, y, z) is Blender (-x, -z, y).

`model.py` writes the .blend anew: keep hand edits under another name, or export them from there with the settings in `model.py`.

## In Unity

The FBX goes to `Assets/Models/Castle_Skulls/`, the two pictures to `Assets/M_Textures/Castle_Skulls/`, then Tools > 429 Game > Art > Castle Skulls. The menu checks the bounds first; if a model's size is changed on purpose, change `Sizes` in `CastleSkullMenu.cs` too. `old_looks.json` here is what each part wore before: Back To The Old Skulls needs it, don't delete it.
