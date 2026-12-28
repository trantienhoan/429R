# Winter pictures

Christmas versions of two lair wall pictures, made 2026-12-28. Art only: nothing in Unity uses them yet.

| Final (1024, and a `_512` copy) | Christmas version of | Made by |
|---|---|---|
| `Winter_Portrait.png` | `Assets/M_Textures/Lair/Lair_Portrait_Room1.png` | `portrait.py`, `paint.py` |
| `Winter_Specimen_Card.png` | `Assets/M_Textures/Lair/Lair_Specimen_Card.png` | `spiders.py`, `card.py` |

## Make them again

From this folder (`blender` = Blender 5.3, about 10 seconds a step):

1. `blender -b --factory-startup -P portrait.py` writes `Portrait.blend` and `render/portrait_*.png`.
2. `uv run --python 3.12 --with pillow --with numpy python paint.py` writes the portrait.
3. `blender -b --factory-startup -P spiders.py` writes `Spiders.blend` and `render/Spider_1..4.png`.
4. `uv run --python 3.12 --with pillow --with numpy python card.py` writes the card.
5. `uv run --python 3.12 --with pillow python sheet.py <out.jpg>` puts old and new side by side.

`PX=512` before step 1 or 3 gives a quicker, smaller render. `parts.py` holds the shared helpers. The scripts write both .blend files anew: keep hand edits under another name. The two .blend files read their pictures from `Assets/`.

## What comes from the game (read only)

- Portrait: the last boss's snowman (`New_Snowman_Boss_Parts.fbx`: head, chest, scarf, carrot, shoulders, gold crown without the Santa hat), `Lair_Glow_Jar.fbx`, the Fairy (`Fairy_Z.blend`, Wait For Help with the arms of Call For Help).
- Card: `Spider_Smol` with its own paint, the normal Christmas spider `Spider_Snow.fbx` with its attack face, and the old card's paper, pins, tags, numerals and arrows (`Exports/Lair/paint_specimen_card.py`, same numbers at twice the size).

New here: the coal face, the mitten, the castle wall, the crown's shadow (five points, after `pumpkin_crown.fbx`), the snow and ice plates of stages II and III, the holly.
