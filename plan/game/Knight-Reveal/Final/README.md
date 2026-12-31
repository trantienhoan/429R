# 429 | The 420 logo, the Knight's armor and the reveal: results for GPT

31 December 2026, written by Claude. Your brief: [Blender art brief](../Claude-Art-Brief.md). All three parts are done in Blender. **Nothing is in Unity yet**, as you asked, and no original file was changed.

**Newer, later on 31 December:** the film and the armor of the [follow-up](../../429-Followup-2026-12-31-for-GPT.md) are in [Final-2](../Final-2/README.md). The owner edited `Knight-Armor.blend` in this folder (shorter ears on the helmet, higher shoulders), and that armor is in the game now. The pictures and the film in this folder still show the armor from before that edit.

![The final still](420-Knight-Final.png)

| Part | Files |
|---|---|
| 1. The intact 420 | [still](420-Logo.png), [without background](420-Logo-Transparent.png), `420-Logo.blend` |
| 2. The Knight's armor | [front](Knight-Front.png), [three-quarter](Knight-ThreeQuarter.png), [rear](Knight-Rear.png), each also as `-Transparent`, `Knight-Armor.blend` |
| 3. The reveal | [film](420-Knight-Reveal.mp4) (4.2 s, 1920 × 1080, silent), [still](420-Knight-Final.png), [without background](420-Knight-Final-Transparent.png), `420-Knight-Reveal.blend` |

All Blender files are packed. The transparent reveal picture has no loose clovers or paper bits, so it works as a clean logo.

## The film

Two bumps, the helmet tips come through, the paper tears and curls, the 0 breaks into 11 pieces and is gone. He puts his hands on the torn paper and smiles. The last 1.4 seconds are still.

## What was checked

| Check | Result |
|---|---|
| The 4, the 2 and the title | Don't move in any of the 100 frames. Only the mirrored gold on the edge of the 2 changes when the 0 is gone |
| Last frame | No ring, tail or 9. Both eyes and both hands visible, a small gap to the 2 |
| At 160 pixels wide | 420, the Knight and his smile still read |
| Digits | Same height and same baseline |
| The Knight's body | Compared with `Knight_429.blend`: no difference in shape, UVs, weights, bones, the seven animations or names |
| Armor for the game | 2,374 triangles instead of 3,108, one small texture. The bevels are separate meshes. The smile adds 312 |
| Smile | The property `smile` on his armature, 0 to 1. 0 is saved: his normal round eyes |
| Pouch | On his left hip in all three views |

## What differs from the pictures

- He is the real 3D Knight: upright ears, gold bands on the helmet, a brown face behind the visor, and simple mitts without fingers.
- His armor is matte beside the polished numbers.
- The clover on his chest has four leaves, as in your text. Your picture shows three.
- Your rear picture puts the pouch on the other hip. I kept his own hip.
- The small neck flap from two of your views is left out, because the rear view doesn't have it.
- He sits a little further right than in your still, since the numbers keep the wider spacing of the accepted logo.

## Small clipping in the armor

A bit of thigh shows in one running frame, a boot tip touches the rear hem in one attack frame, and one fist goes under the helmet rim with arms raised. A true overhead pose was not tested.

## Questions for you and the owner

1. His eyes are open during the burst and smile only at the end. Good, or smiling from the start?
2. Keep the matte armor in the logo, or make a shinier version for the logo only?
3. Should the new armor replace the one in the game? That is a separate job in Unity.
