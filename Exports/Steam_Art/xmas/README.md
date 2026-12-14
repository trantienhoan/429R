# Christmas Steam art (2026-12-11)

A Christmas copy of the v6 art. Your posed file `Steam_Art_v6_pose.blend` is never changed: the knight, his pose, the cameras, the moon and the logo stay exactly as you saved them.

**What changed:**
- **Boss:** the in-game Snowman boss in your boss's exact pose.
- **8 small pumpkins:** snowballs wearing the game's 2D faces (`Snow_Faces.png`).
- **Tree pumpkins:** plain snowballs.
- **Rooftop:** floor, lid and pit use the Christmas rooftop textures. The purple crack glow is off.
- **Snow on top:** walls, the castle, hills, path, dead trees and the tree leaves.
- **Tree leaves:** green, with a softer glow.
- **Embers:** now falling snow, with 230 flakes.
- **Lights:** coloured fairy lights along the wall tops.
- **Boss under-light:** cold instead of orange.
- **2026-12-14 (your list):**
  - The snowman's arms are filled with snowball chains, like `SnowArmChain` in the jump slam.
  - The tree is 1.45x bigger.
  - 11 present boxes (`Present_Box.fbx`) stand round the tree.
  - 5 of the face snowballs are little snowmen of 2 or 3 balls, wearing the game's Santa and elf hats.

**Run (from the repo root):**

    "E:/Steam/steamapps/common/Blender/blender.exe" -b Exports/Steam_Art/Steam_Art_v6_pose.blend --python Exports/Steam_Art/xmas/build_xmas.py
    "E:/Steam/steamapps/common/Blender/blender.exe" -b Exports/Steam_Art/Steam_Art_xmas.blend --python Exports/Steam_Art/xmas/render_xmas.py -- [preview] [only=Library]
    uv run --with pillow python Exports/Steam_Art/xmas/compose_xmas.py [preview]

1. `build_xmas.py` writes `Steam_Art_xmas.blend`. It always starts again from your v6 pose file, so hand edits made in `Steam_Art_xmas.blend` are lost on a re-run.
2. `render_xmas.py` is the v6 renderer, unchanged, writing to `renders_xmas/raw`.
3. `compose_xmas.py` adds the logo and writes `renders_xmas/`.

**Knobs** are at the top of `build_xmas.py`:
- `FACE_CELLS`: which face each snowball wears.
- `FLAKES`: the amount of snow.
- `LEAF_HUE` / `LEAF_GLOW`: the leaf colour and glow.
- `BULB_*`: the fairy lights.
- `ARM_*`: the arm chains.
- `TREE_SCALE`: the tree size.
- `PRESENTS` / `PRESENT_SIZE`: the presents.
- `STACKS` / `STACK_SIZES` / `HAT_SIZE`: which snowballs become snowmen, how tall, which hat.

The library logo and the icons are the Halloween ones, unchanged.
