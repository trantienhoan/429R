# 429 | Power glove art direction

> **Built 29 December 2026**, checked in the Editor, not in a headset. See [Built](#built-29-december-2026) at the end.

[V2 concept sheet](429-Power-Gloves-V2.png) · Proposed repaint only. Keep the approved V1 red fist. Use V2 for the green and blue proposals. The lower row illustrates badge placement. Keep the actual game mesh and hands.

## Read the power before the first swing

The six mitt prefabs share three designs. Compare Exports/Gloves_Concept/unity_v3_chubby_player_view.png with unity_v3_chubby_six.png. All three large outward badges show a crossed pumpkin. The small side fist repeats across powers and the wearer sees mostly a stitched oval. Solve both pickup and first-person views.

| Texture in Assets/M_Textures/Gloves | Main symbol | Small side mark | Paint / inset |
|---|---|---|---|
| Glove_Boxing.png | Rising fist with three speed streaks for flying punches | Fist | #D62A39 / #621222 |
| Glove_Throwing.png | Open hand releasing a ball with two curved speed streaks | Ball and streaks | #10945C / #063B2A |
| Glove_Soldier.png | Heavy hammer striking a jagged gold burst | Hammer and spark | #245BDC / #111D52 |

Gold #FFBA35, ivory #FFF0B0. Keep cuffs dark with gold laces. Preserve the gap between ball and palm, and the impact shape below the hammer. Check that players understand thrown objects and weapon strikes broadly. The ball and hammer are examples. Keep explosive throws, weapon Impact and all unlocks unchanged.

## Texture pass

1. Inspect Assets/Blender/Gloves.blend against Assets/Models/Gloves/Gloves.fbx. Map the wearer-facing oval with a temporary direction mark and check both hands in Unity before painting. Do not guess UV orientation from the flat map. Keep mesh, scale, UVs, pivots, materials and colliders.
2. Trial red first. Fill the visible stitched oval with a dark patch and bold ivory fist. Use most of the available panel, leaving a clean margin at seams. Repeat on the outward pumpkin patch. Check the symbol stays upright in a natural guard. Accept mirrored motion, never an upside-down icon. Use solid shapes, broad gaps, baked edge highlights. No extra renderer, separate decal, light or particles.
3. Apply to the other two only after confirming the player view. Preserve dimensions, alpha, import settings and GUIDs. Do not edit Glove_Pumpkin_Man.png, sparring opponents or shared cuffs. Check any materials sharing the three maps before replacing. Keep source backups outside Assets.
4. Capture both hands for each type at pickup, natural guard, partial turn and full punch in a dark room and on snow. Check the Fairy display and borrowed Gate 2 pair. Check both themes. Compare grayscale thumbnails. Ask a fresh player to match punch, throw and weapon hit without names. If the wearer cannot read the patch, simplify the silhouette and adjust placement before adding brightness.

## Built 29 December 2026

Only three pictures changed: `Glove_Boxing.png`, `Glove_Throwing.png` and `Glove_Soldier.png`. Mesh, UVs, materials, sizes, import settings and GUIDs are the same. `Glove_Pumpkin_Man.png` wasn't touched. The crossed pumpkin is gone from all three.

| Glove | Badge on the back of the hand and on the wearer's side |
|---|---|
| Red, flying punch | Rising ivory fist with three gold speed streaks |
| Green, throwing | Open hand, a gap, a ball with two curved streaks |
| Blue, weapon hits | Hammer on a jagged gold burst |

- **Seen in the Editor, both hands:** ready, guard, a partial turn, full punch, held close, in a dark bedroom and on the real snow field. All three can be told apart in ready, guard and turn. **In a full punch only the edge of a badge shows**, because the back of the hand faces away.
- **Also seen:** the Fairy's pair on the floor, the Knight's hanging pair, the pair gate 2 lends (red, taken back afterwards), and gate 2's tree, which carries the red gloves too.
- **Themes:** neither theme swaps these pictures. With the theme set to Halloween in a test, the gloves read the same on the lit rooftop (that test keeps the rooftop's snow, so it isn't the full Halloween look).
- **After compression:** the fourth version has softer badge edges, because the third looked jagged in the game.
- **Go back:** copy the three PNGs from `Documents/429R_claude_backups/2026-12-29/gloves/orig/` over the ones in `Assets/M_Textures/Gloves`. The painting scripts are in `gloves/work` next to it.
- **Left for the owner:** the look in a headset, and asking a fresh player to match punch, throw and weapon hit without names: GPT's five steps are in part 9f of the [checklist](../../docs/429-playtest-checklist.md).
