# Whack-a-Snowman's workbench

The table and board that match the stool (Concept A, `plan/art/429-Snowman-Workbench.png`). Used for Halloween and Christmas.

- `model.py` makes both meshes, `Whack_Workbench.blend` and `Assets/Models/Bonus/Whack/Whack_Workbench.fbx`:
  `blender --background --factory-startup --python model.py`
  It overwrites the .blend, so change the script, or save hand edits under another name.
- In Unity: Tools > 429 Game > Bonus > **Whack Workbench: New Look** / **Old Look**. `old_looks.json` is what Old Look puts back: keep it.
- Lights only: Theme > Christmas Setup > 27 Whack Christmas: Board Lights Only.
- Colours are vertex colours for the stool's material (Greenheart_Mat), alpha 0. There are no textures.
- Heights in the table are drawn about 2.1 times too tall: the game squeezes them (`WhackMachine.Shape`).
- Keep the 13 hole centres, `HOLE`, `TOP`, and `RO + RIM`: heads, scores and the board's place depend on them.
