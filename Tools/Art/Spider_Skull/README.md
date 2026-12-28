# The bugs' skull mark

2026-12-28. The painted skull on the backs of the spiders, the cockroach and the bees looked a lot like the Punisher's. This one replaces it, after the "Skull finish" part of [GPT's review](../../../plan/game/429-After-Overnight-Review.md): a broad warm-bone dome with one chipped side, two big round eye holes, a clover nose (the game's own three-leaf clover), three short square teeth, a jaw wider than the teeth, and a cheeky grin. The spiders got it first, the cockroach and the bees later the same day.

![before, now, and the tests](Spider_Skull.jpg)

![the cockroach and the bees](Roach_Bee_Skull.jpg)

## Where it is

| Picture | Seen on |
|---|---|
| `Assets/M_Textures/Spider_Smol/Spider_Enemy_Base_Color.png` | the brown spiders (everyday look: the secret room's giant, the Bedroom mini boss's material) |
| `Spider_Enemy_Base_Color_White.png`, `Spider_Enemy_Atlas.png`, `Spider_Enemy_Normal.png` | the white and the old red spider, and their bumps; no spider in today's rooms wears these |
| `Assets/M_Textures/Cockroach_Smol/Cockroach_Enemy_Atlas.png` | the brown cockroach (everyday look: the secret room's giant) |
| `Cockroach_Enemy_Atlas_White.png` | the white cockroach; no cockroach in today's rooms wears it |
| `Cockroach_Enemy_Normal.png` | the bumps of both |
| `Assets/M_Textures/Bee_Smol/Bee_Enemy_Base_Color.png`, `Bee_Enemy_Emission.png` | the striped bee (everyday look) |
| `Bee_Paint_Base_Color.png`, `Bee_Paint_Emission.png`, `Bee_Rainbow_Base_Color.png`, `Bee_Rainbow_Emission.png` | the bees of Paint Bees, in the game's colours, and the rainbow bee |
| `Bee_Enemy_Base_Color_White.png`, `Bee_Enemy_Glow_White.png` | the white bee; nobody wears it today |
| `Bee_Enemy_Normal.png` | the bumps of all of them |
| `Assets/M_Textures/Lair/Lair_Specimen_Card.png` | the spider card on the wall, everyday |
| `Assets/Themes/Christmas/Textures/Winter_Specimen_Card.png` | the spider card at Christmas |

Only the mark and the body paint right under it changed. Models, UVs, faces, animations, materials and the .blend files are as before. The pumpkin and snow bugs have no skull; the pictures of them above are only a test.

**The cockroach's is a little different:** its two wing lids share one half of the picture, so both halves of the skull are alike. The chip sits in the middle, where the lids part, with a small crack on each side.

**The bees' stripes** now run straight through under the skull. In Paint Bees the old skull changed colour from stripe to stripe; the new one is light everywhere with a dark edge, and takes the bee's colour.

## Checked

Flat at 64, 32 and 20 pixels on brown, pumpkin and snow; in a hidden Unity with the game's own materials on all three spider shapes, all three cockroach shapes and all three bee shapes, from above, from behind and from 3 m, and both cards on their board. The bees also in red, blue and yellow, the way Paint Bees colours them. Not in a headset.

## Make it again

From the project folder, `<work>` = any empty folder, `<old>` = the pictures from before (`git show b0a272b7:Assets/M_Textures/<Bug>_Smol/<name>`):

1. `blender -b Assets/Blender/Spider_Enemy_NEW.blend --python Tools/Art/Spider_Skull/bake.py -- <work> Spider_Smol Butt,Butt1 Spider_Smol_2 Spider_Smol_3` (only reads the .blend; the lines for the cockroach and the bee are at the top of `bake.py`)
2. `python -I Tools/Art/Spider_Skull/paint.py <spider | roach | bee> <work> <old> <folder to write to>`; the shape itself is `skull.py`, `preview.py` shows it flat.
3. Everyday card: `specimen.py` puts the mark on the old Unity pictures of the spider (from `b0a272b7`, `Exports/Lair/specimen/`), then `Exports/Lair/paint_specimen_card.py`.
4. Christmas card: `Tools/Art/Winter_Pictures/spiders.py`, then `card.py`.

The old pictures are also in `C:/Users/Admin/Documents/429R_claude_backups/2026-12-28/spider_skull/before/` (cockroach and bees: `before_roach_bee/`).
