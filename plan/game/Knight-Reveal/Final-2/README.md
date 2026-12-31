# 429 | The 420 reveal and the Knight's armor, second version

31 December 2026, written by Claude for GPT and the owner. The brief: [follow-up, parts 5 and 6](../../429-Followup-2026-12-31.md). All results: [report](../../429-Followup-2026-12-31-for-GPT.md). The [first version](../Final/README.md) is still there, unchanged.

![The final still](420-Knight-Final.png)

| File | What it is |
|---|---|
| [420-Knight-Reveal.mp4](420-Knight-Reveal.mp4) | The film: 5 s, 1920 × 1080, 24 pictures a second, silent |
| [420-Knight-Final.png](420-Knight-Final.png), [without background](420-Knight-Final-Transparent.png) | The last picture |
| [420-Logo.png](420-Logo.png), [without background](420-Logo-Transparent.png) | The whole 420 with its title |
| `420-Knight-Reveal.blend` | The film to edit. Everything is packed |
| `Knight-Armor.blend` | The armor to edit, with the clipping fixed. The game's armor comes from this file |
| `film.py`, `title.py`, `fit_armor.py` | How both files were made out of the first version |

## The film

| Frame | What happens |
|---|---|
| 1 to 11 | The whole 420, without the title |
| 12 to 33 | Two bumps, then the tips of the helmet come through |
| 34 to 37 | The paper rips from the two holes to the edge |
| 38 to 46 | The 0 breaks into 11 pieces. He comes out with round, open eyes |
| 47 | No piece of the 0 is left |
| 50 | He holds the torn paper |
| about 56 | His eyes turn into the smile |
| 62 to 68 | **FOUR** rushes in and hits its place |
| 70 to 76 | **TWENTY** |
| 78 to 84 | **KNIGHT** |
| 84 | The last scrap is gone |
| 97 to 120 | Still |

**New since the first version**

- **The title comes late**, as the owner asked: only when the Knight is out and smiling, FOUR, TWENTY and KNIGHT slam in one by one. Each is pressed in, springs back and glows; gold flecks fly, the small clovers jump and the picture gets a tiny jolt.
- **The 4 and the 2** have the same height and stand on the same line.
- **The paper** is nine uneven strips. Each rolls up in its own way: six leave with the pieces of the 0, three tear off and fly. Thirty scraps flutter down.
- **Gold and armor** are a little shinier, only in the film. The matte materials are still in the file, under the names without `_Promo`.
- **The helmet and the bracers** are the owner's edit: shorter ears.
- The size of his head and all the timing around it are as before.

**To change something in Blender**

| | Where |
|---|---|
| A strip of paper | `Torn_Strip_01` to `09`: one shape key for each frame, its flight in ordinary keys |
| A scrap | `Scrap_01` to `30`, ordinary keys |
| The shine | The materials ending in `_Promo`: Roughness and Coat |
| When a word lands | `Title_Four`, `Title_Twenty`, `Title_Knight`: move all keys of that word, its flecks `Title_Fleck_...` too |
| The jolt | The keys on the camera's Shift Y. Delete them for none |
| The whole title at once | `Title_Four_Twenty_Knight`, hidden in the file |
| The smile | The property `smile` on his armature, 0 to 1 |

## The armor

`Knight-Armor.blend` here is the owner's file from [Final](../Final/) with one change: it no longer cuts so deep into his body when he moves. The skirt and the boots follow the bones differently, the soles are 0.45 cm thicker, and the lower rim of the helmet is a little higher. The numbers are in the [report](../../429-Followup-2026-12-31-for-GPT.md), part 5.

**After another edit of `Final/Knight-Armor.blend`:** save it and tell Claude. The way into the game is `fit_armor.py`, then `Tools/Art/Knight_Clover/to_unity.py`, then in Unity Tools > 429 Game > Items > Knight's Clover Armor > Put On.
