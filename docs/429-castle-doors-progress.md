# Castle doors: what is built and what was measured

2026-12-26. Plan: [Doors/README.md](../plan/art/Doors/README.md).
Tested in the Unity Editor only. **Nothing here has been in a headset yet.**

## What the player meets

All six room doors have a new model in the castle style, and each gives a clue before it is broken.

| Door | Room and side | Look | A gentle knock with a closed fist | Behind it (as before) |
|---|---|---|---|---|
| `Secret_Door` | Storage | honey planks, green straps, horseshoe with a coin | the coin flips and rings | coin toss |
| `Shortcut_Door` | Living Room, south | the same | the same | coin toss |
| `Chained_Door` | Bedroom, north | chestnut, leaves, chain, warm light in the seams | two muffled taps answer, the seams glow | secret room |
| `Double_Door` | Living Room, east | walnut, two leaves, shield lock | deep answering knocks, the seam glows | secret room |
| `Locked_Door` | Bedroom, west | crooked W/C door, paper roll, rusty chain | a drip and wind | a fall |
| `X_Door` | Living Room, north | dark red, black X, violet crack | wind and falling pebbles | a fall |

- The coin only shows both sides. It is not the real toss and gives nothing away.
- The two fall doors carry two down arrows on the frame, which stay when the door is gone.
- Cracks and hanging parts come at 75%, 50% and 25% health. At 0 the door breaks once, into pieces in its own colours.
- Two pieces of each broken door can be picked up and thrown: a plank, and the lock (the ring on the lucky doors). The rest behave as before.
- The four skull-and-candle doors (`Door_1-4_Set`) wear the same style. **The game never shows them today:** nothing switches their parent `Doors_Pos` on.

## Switches

- `Tools > 429 Game > Art > Castle Doors > Put Them In` and `Back To The Old Doors`. Both can be run again safely. They are in now.
- `Assets/Resources/Castle Doors.asset`: damage looks, knocks and grabbable pieces can each be switched off. The sounds and their volumes are there too.
- The room builders (Bedroom Kit, Livingroom Kit, Fit Doors) keep the new doors.

## Where things are

- Blender source, textures and the build script: `Tools/Art/Castle_Doors/` (`build.sh`). `old_looks.json` there holds what Back needs: keep it.
- Model, textures, material: `Castle_Doors` folders under `Assets/Models`, `Assets/M_Textures`, `Assets/Materials`.
- Broken pieces: `Assets/Prefabs/Items/Broken_Stuffs/Castle_Door_Drop_*.prefab`.
- Code: `Assets/Scripts/Rooms/Doors/` (`CastleDoor`, `DoorPiece`, `CastleDoorSettings`), menu in `Assets/Scripts/Rooms/Editor/CastleDoorMenu.cs`.
- Colliders, health, FSMs, coin toss, secret rooms, fall edges and room animations were not changed.

## Measured

| Test | Result |
|---|---|
| Knock, all six doors | 0.3 to 1 m/s answers every time with 0 damage. 0.1 m/s, an open hand or a miss: nothing. Real punches: 1 damage, no answer |
| Damage looks, all six doors | change exactly at 75%, 50%, 25%. One break even when hit twice in the same frame |
| Coin | clover on both lucky doors leads to the rooftop. Skull (forced, on the Storage door): door gone, no jump, the skull is kept for the pumpkin boss as before |
| Secret rooms | both open, dark until the player steps in. Giant spider and candies seen in the Bedroom, giant cockroach and seed chest in the Living Room. The fall edge moves back 9 m and returns when the room folds |
| Fall doors | breaking the W/C door from 3 m costs no health. Stepping over costs 55 health, one fall, back safely in the room. The X door has its fall edge behind it; the fall itself was tested only on the W/C door |
| Pieces | held 12 s without shaking. A plank and a lock thrown at a door at 6 m/s: 2 damage together. At 3 m/s: none |
| New run, or the room leaves during a knock | doors come back whole, no sound or glow left over |
| Menu twice, back, in again | identical files. Back gives the original prefabs, no line different |
| Christmas and Everyday | both looked at from 3 m and from arm's length |

## Cost

| | Old | New |
|---|---|---|
| Materials for all doors, frames and pieces | 3 | 1 |
| Textures | | 3 |
| Triangles, lucky / chained / W/C / double / X | 640 (Living Room 1932) / 1932 / 1887 / 3058 / 1542 | 628 / 1560 / 1616 / 1606 / 1442 |
| Triangles, frame | | 64, 136 or 176 |
| Triangles, broken pieces | | 718 to 2014 |
| Script time a door | | about 0.001 ms a frame, no memory allocated |

The triangle counts are the same on Quest and PC.

| Texture | PC | Quest |
|---|---|---|
| Colour | 2048, 5.3 MB | 1024 ASTC 6x6, about 0.6 MB |
| Relief | 2048, 10.7 MB | 1024 ASTC 5x5, about 0.9 MB |
| Glow | 1024, 1.3 MB | 512 ASTC 6x6, about 0.15 MB |

The PC sizes are read from Unity, the Quest sizes are calculated. No new lights, no extra moving bodies. Frame rate on a Quest or a PC headset is not measured.

## Still to see in a headset

1. The knock: does a natural tap answer, does a real punch still hurt the door, is the sound loud enough and in the right place?
2. Reach, grip and weight of the plank and the lock.
3. Can the coin, the W/C sign and the arrows be read at 3 m and at arm's length, standing and seated, also with the sound off?
4. Comfort at the two fall doors.
5. Look and frame rate on a Quest and on PC VR, above all at the moment a door breaks.

## Good to know

- The project has no flush sound, so the W/C door breaks with a splash from the owner's clips.
- A door needs many punches, because a punch does 1 damage. That is as before.
- Old rule, not changed: door pieces turn into pumpkins, and a big pile can make a rolling pumpkin bomb. It killed the test player once.

Pictures and a clip of all six: `Documents/429R_claude_backups/2026-12-26/doors/` (`before_after_front.jpg`, `before_after_side.jpg`, `both_themes.jpg`, `skull_before_after.jpg`, `doors_knock_to_break.mp4`).
