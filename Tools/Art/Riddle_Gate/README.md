# Riddle Gate art

The wall with three doors that asks a riddle on the Back Road. Plan: [429-Runner-Riddle-Gates.md](../../../plan/game/429-Runner-Riddle-Gates.md).

| File | Makes | Run |
|---|---|---|
| `sheet.py` | `Assets/M_Textures/Riddle_Gate/Riddle_Signs.png` (digits, signs, pictures, 8 x 4 cells) | `uv run --python 3.12 --with pillow python -I Tools/Art/Riddle_Gate/sheet.py` |
| `model.py` | `Riddle_Gate.blend` here and `Assets/Models/Riddle_Gate/Riddle_Gate.fbx` | `blender -b --factory-startup -P Tools/Art/Riddle_Gate/model.py` |

Then in Unity: `Tools > 429 Game > Runner > Riddle Gates > Set Up`.

- The wood, slate, straps and studs come from the castle doors' picture. **If `../Castle_Doors/layout.py` changes, run `model.py` again**, or the wall shows the wrong bits of that picture.
- The order of the cells in `sheet.py` is the order of `GateSign` in `RunnerPuzzle.cs`. Change both together.
- `sheet.py` prints the widths of the signs. They stand as `Widths` in `RunnerGateWall.cs`.
