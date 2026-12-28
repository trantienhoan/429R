# Face Workshop: progress

Plan: `docs/429-Face-Workshop.md` (user, 2026-12-22). **All passes P0 to P4 are built and Editor-tested on the K: PC, 2026-12-22.**
**Nothing here has been in a headset.** It is switched to **Editor Only**: no build has the booth until you set Everyone.

How each thing was checked is always said: *read* = source inspection, *compiled*, *Play Mode* = a hidden Unity run with scripted hands on a
throwaway save, *headset* = none so far.

## Next action (start here)

1. The 5-minute headset script below.
2. Then Tools > 429 Game > Face Workshop > Availability > **Everyone**, or leave it Editor Only.
3. Tuning after that, in the settings (Inspector controls below): pen contact, ray smoothing, board height, squash.

## Play it

**In the Editor, no headset:** press Play, start a run, stand on the start rooftop. The booth stands to the right of the pumpkin tree path at
(2.6, 0, -11.5). Shortcut: Tools > 429 Game > Face Workshop > In Play > Go To The Booth. The crosshair draws with the left mouse button held and
presses buttons with a click.

**In the headset:** take the pen off the ledge with either hand and draw, or point and pull the trigger. Poke the buttons.
Draw > SAVE > choose size and strength > LET'S FIGHT! > touch gloves or raise your fists > one 90 s round, 3 knockdowns = K.O. (28 s till 2026-12-27) > REMATCH / EDIT
THIS FACE / BACK. The pause menu has "Leave the Fight". Walking 4.5 m away also ends it.

**My Faces** (gallery): draw on it, new, favourite, plays along (may be worn by snowballs), pick this, new name, copy, delete (asks first). On its left:
what the game's snowballs wear: THE GAME'S FACES (default) / BOTH, MIXED / ONLY MY DRAWINGS / THE PICKED ONE, and HIDE MY DRAWINGS (for streams).

**Photos:** OPEN FOLDER, put PNG or JPG files in, LOOK AGAIN. **Stickers:** 16, cut from the game's own face sheets.

## The 5-minute headset script

| Min | Do | Look for |
|---|---|---|
| 0:00 | Walk to the booth. Take the pen, right hand | Does the board stop at a good height? Is the pen's tip where you expect it? |
| 0:30 | One big eye on the left, a smile off to the right | No gaps in fast lines, no line where you didn't touch, no buzz |
| 1:15 | Left hand: rub a bit out. Then point and pull the trigger | Both hands, seated too. Is the ray steady enough? (`raySmoothing`) |
| 1:45 | MIRROR, two brows. UNDO, REDO. A sticker: drag it, STAMP IT | Pokes count once, never twice |
| 2:15 | Boop the head beside the board. SAVE. NORMAL, EASY, LET'S FIGHT! | One face, not two, with both eyes open. Left eye still on the left |
| 2:45 | Touch gloves. A hook from each side, an uppercut, a K.O. | Does the face go the way you hit it? Too much, too little? (`push`, `squash`, `acting`) |
| 3:30 | REMATCH, then pause > Leave the Fight | The same face; the booth comes back without standing in you |
| 4:00 | MY FACES > your face > DRAW ON IT, angry brows, SAVE | |
| 4:20 | ONLY MY DRAWINGS, then hit a few snowballs in a room | Can you still tell coal, gold and clock heads apart at once? |
| 4:40 | Quit the game, start it again, go to the booth | Your face is there, health and candies as before |

Also note: frame time on Quest (**not measured**; Editor numbers only), sound levels, reach when seated.

## Where drawings are

`%USERPROFILE%/AppData/LocalLow/MeLikePie/Four Twenty Knight - 429/FaceWorkshop/<profile>/` (menu: Open The Drawings Folder)
`Faces/<id>.png` (512 x 512, about 8 KB), `gallery.json`, `gallery.bak.json`, `Import/` (yours, only ever read), `Thumbs/` (made again when missing).
One gallery per game profile, shared by the three save slots; never inside `Saves`, never sent anywhere. Every file is written beside the old one and
only then takes its place. A lost or broken list is made again from the pictures.

## Passes

| Pass | State | Checked |
|---|---|---|
| P0 curved face proof | Done | Play Mode: 7 of 7 expressions, both boxer prefabs, off and on, back to stock, not mirrored |
| P0 drawing, preview, save | Done | Play Mode: pen, ray, eraser, mirror, undo/redo, edges, tracking loss, full disk, broken files |
| P1 gallery, enemies | Done | Play Mode: 20 faces, all 4 modes, 6 snowball kinds, pooling, copies, 23 drawings with at most 16 at once |
| P2 Draw Your Opponent | Done | Play Mode: K.O., time, rematch, edit, menu, walk off, the game moves on, the scene reloaded in the middle, own gloves, both themes |
| P3 import, stickers, mirror | Done | Play Mode: 16 stickers, 20 test photos (8 camera directions, 8 bad files refused with a reason) |
| P4 reactions | Done | Play Mode: hits by direction and strength, the expressions, K.O. slip, CALM FACE |
| Tools, rollback | Done | Set Up run twice changes 0 files; Check 0 problems; assets removed, played, put back |

**Acceptance test (brief), with a real restart between two Unity runs: passed.** Drawn with the pen: one eye left, smile right. Saved, fought, a hook landed,
left, game closed, started again, the same pixels and name, fought again. In the pictures the eye's middle is at 0.37 of the width both times, the smile's at
0.69 and 0.68. Health 77 before and after, no EXP, the save the same.

## Measured (Editor on the K: PC, hidden runs; not Quest)

| What | Result |
|---|---|
| One stroke step while drawing | 0.08 ms ordinary, 12 ms the longest possible (right across, widest pen, mirrored) |
| Sending the drawing to the graphics card | 1.1 to 1.5 ms, only in frames where it changed |
| 20 saves | 134 ms of the game's own thread together; writing is done beside it |
| 16 snowballs, 16 different drawings | 2.51 ms a frame, the game's faces 2.49 |
| Reading one drawing in | at most 5.8 ms, one a frame, never as a snowball spawns |
| 16 drawings in memory | +13 to 21 MB |
| A fight | 2.52 ms median, 3.1 at 95%, worst 3.7 to 6.9 |
| One face reaction | 0.006 ms, no garbage |
| What the workshop adds to a build | about 3.1 MB of pictures and meshes (unpacked) |
| Ten times draw, save, fight, leave (all sizes and strengths, seated and standing) | +4 objects, 0 textures, 0 materials, 0 meshes, 0 MB; the same 74 listeners |

One atlas for all faces (plan section 4) was not built: 16 separate drawings cost 0.02 ms, so there was nothing to win. The Frame Debugger was not opened;
that all wearers of a drawing share one material follows from the code (*read*).

## Which heads wear drawings

| Prefabs | Shape | Drawings |
|---|---|---|
| Pumpkin_Man / Snow_Boxer_Any_Theme | Man | In the workshop's fight only. Sparring and gate 2 keep their 7 warning faces (tested) |
| Pumpkin_0 to 10, 6 1 / 6 2, the Chaos ones, Bad_Pumpkin_3 / 5 / 7 | pumpkin_evil | Yes |
| Pumpkin_00, Bug_Pumpkin, Nesting_Pumpkin_1 / 2 (tower) | pumpkin_0 | Yes |
| Whack_Machine: ordinary heads | pumpkin_0 | Yes (14 of 52 shown at once in the test: 13 drawn). Gold, rainbow, clock and coal keep theirs |
| Bowling_Pumpkin_Enemy | pumpkin_bowling_enemy | Yes |
| Skull_Pumpkin | pumpkin_evil | No: a danger marker (`RandomFace` > Game Faces Only) |
| Fat snowball, runner giant, the boss | sculpted eyes | No |
| The three heads one picks a boxer from | Man | No: they tell the difficulty |

At Halloween the pumpkins have no snow faces, so drawings only show in the workshop, where the opponent is always a snowman.

## Inspector controls

`Assets/Resources/Face Workshop/Face Workshop Settings.asset`: who gets it, where the booth stands, inks and pens, contact and ray, board height, share of
drawn faces in Mixed, most faces at once, round length, knockdowns, sizes, lamp, music, every reaction number, photo limits, stickers, sounds. Each has a tooltip.

## Menus (Tools > 429 Game > Face Workshop)

Set Up Or Refresh (safe to run again) / Rebuild The Booth / Check / Preview (any drawing on any head, no Play) / Fill The Practice Gallery / Open The
Drawings Folder / In Play > Go To The Booth, Draw A Test Face / Availability > Off, Editor Only, Everyone / Remove The Workshop's Assets.

## Way back

- **Availability > Off:** no booth, every snowball as before. Nothing else needed.
- **Remove The Workshop's Assets...** takes `Assets/FaceWorkshop` and the settings out; the scripts stay and do nothing (tested: the game plays, sparring works).
  To have it again: `python Exports/FaceWorkshop/tools/cut_stickers.py`, then Set Up Or Refresh.
- Players' drawings are never deleted by either.
- The scene was not changed: the booth makes itself while the game waits on the start rooftop.

## Files

New: `Assets/Scripts/FaceWorkshop/` (13 scripts, and 3 more in `Editor/`), `Assets/FaceWorkshop/` (meshes, booth, pens, materials, stickers, `Snow_Boxer_Any_Theme`),
`Assets/Resources/Face Workshop/`, `Exports/FaceWorkshop/tools/cut_stickers.py`.
Changed: `Bonus/PumpkinBoxer.cs` (says where and how hard a head punch landed), `Themes/RandomFace.cs` (asks for a drawing first; off = exactly as before),
`Combat/FairyHand.cs` (quiet at the booth), `Level/PlayerLevel.cs` (lent practice gloves are no news). The stock face sheet, its material and meshes: untouched.

## The fight lasts longer (2026-12-27)

User, after a headset fight: "the boxing match ends too fast, I can't feel anything". Their Expert fight: K.O. 20 s after the bell, 12 hits.
- **Why:** this fight never took Hard's and Expert's extra toughness (every other fight does), so Expert fell like Easy, in one round of 28 s.
- **Now:** that toughness, times `tougher` 1.7; 90 s on the clock; after each knockdown he comes back quicker and trickier (the sparring's next round);
  his STAMINA, KO and DOWN 0/3 are on the board over his head, which hangs higher (0.34) so the hat doesn't cover it.
- **His punches hurt now**, with the living-room sparring's numbers (jab 6-9 health, more on Hard and Expert), never below 1. Full health at each bell;
  the player's own health comes back after the fight and nothing is saved (tested: 60 before, 60 after). Before, they took none.
- **Editor, the same test boxer before and after** (it hits less hard than the user; one fight each, Expert two):

| Level | Before | Now |
|---|---|---|
| Easy | 28 s, time up, 2 knockdowns, 9 hits | 48 s, K.O., 24 hits |
| Hard | not run | 90 s, time up, 2 knockdowns, 35 hits |
| Expert | 28 s, time up, 2 knockdowns, 17 hits | 75 and 87 s, K.O., 51 and 49 hits; in the second he landed 11 punches, the player was down to 5 health |

- Still practice: nothing earned or lost. The hand buzzes on a hit or a block, as before. Both themes looked at. **Not in the headset yet.**
- To tune: `Round Seconds`, `Ko Knockdowns`, `Tougher`, `Punches Hurt` in the settings. The living room's sparring and gate 2 were not touched.
- Gate 2, measured the same night with the same test boxer (nothing changed; the old 28 s Quick Fight is retired and has no way in since 2026-12-25):
  Boxing Arena on Easy 7-17 s and 4-5 hits a fighter, the Champion 25 s and still going when the test stopped it at 97 s; on Expert 9-21 s and 3-10 hits a
  fighter, the Champion not reached in 97 s. Fight Club is always 180 s.

## Fixed on the way

- Every poke counted twice (the rig's own finger and the booth's): one finger at a time now, and the game's again when a menu is up.
- "NEW PUNCH!" cards came up after a practice fight with lent gloves.
- A copied snowball kept a drawing's shape after the drawings were switched off.
- The pen just taken off the ledge, lifted through the board from behind, left a line.
- The booth came back on top of a player who still stood there: it waits and says STEP BACK now.
- Slow disk: NEW FACE pressed while the last one was still being written gave the new drawing the old one's id, so the next SAVE would have
  overwritten it. Each drawing keeps to itself now (tested with a disk 1.2 s slow).
- The level-up menu opened at the booth: the board is shut and the rig's fingers press the menu.
- Each fight left one text material behind.
- If anything ever goes wrong while a fight is put away, saving is switched on again all the same.

## Known and left as it is

- A half-downloaded JPG opens with a grey rest, as in any picture viewer. Photos can be moved, turned, sized and cut to an oval; there is no other crop.
- Without a headset the hands are the Editor's; the pen itself can't be judged there.
- Sounds are the game's own. Nothing buzzes (house rule).
- Drawings by profile: a guest who plays on your Steam account sees your gallery. HIDE MY DRAWINGS is the switch for that.
- Play-through bot with the workshop's code in: all three gates to the rooftop, 19.6 min, no exceptions (2026-12-22 19:43); the whole main game to its
  ending, 32.8 min (20:30; 33.2 before the workshop).
- Not in it, as the brief says: sharing, online galleries, face recognition, multiplayer.
