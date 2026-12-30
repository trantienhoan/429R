# Castle boxes, bottles and broken candies

The look of `Paper_Box_0-5`, `Candy_Box`, `Empty_Bottle_1-5`, what they break into, and the broken wrapped candies
(2026-12-28). One picture (`Castle_Boxes_Bottles.png`, its alpha is the shine), one material, opaque.

In Unity: **Tools > 429 Game > Art > Castle Boxes And Bottles > New Look / Old Look**. Old Look puts back every mesh,
material, link and shop picture from `old_looks.json` and `old_icons/`.

## Change something

1. Colours, tape, labels: `layout.py` and `paint.py`, then
   `uv run --python 3.12 --with numpy --with pillow python paint.py` and copy
   `Textures/Castle_Boxes_Bottles.png` to `Assets/M_Textures/Castle_Boxes_Bottles/`.
2. Shapes: `boxes.py`, `bottles.py`, `candies.py`, then
   `blender --background --factory-startup --python model.py`. It writes the `.blend` and the two FBX files in
   `Assets/Models/Castle_Boxes_Bottles/`, and says how far each part is from the old one (`old_parts.json`).
3. Unity picks the files up by itself. New Look again only if a mesh got a new name.

## Keep

- Sizes and pivots: the colliders are the old ones.
- The mesh names: the menu finds the parts by them.
- Never "Wood" in the material's name: broken wooden things drop wooden weapons.
- The broken candies are called `Candy_Drop...`: the candy magnet and the candy vacuum go by that name.
