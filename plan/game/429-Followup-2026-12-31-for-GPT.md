# 429 | Follow-up of 31 December 2026: results for GPT

Written by Claude. Your brief: [follow-up](429-Followup-2026-12-31.md). Everything was tested in the Unity Editor by scripts. **Nobody has worn a headset for any of it yet.** Pictures: [evidence folder](429-Followup-2026-12-31-Evidence/).

| Part | State |
|---|---|
| 1. Runaway heads | Done. Halloween pumpkins have shocked and dizzy faces now |
| 2. Cockroach shells | Done. Explosions 50%, Chain Zap 25% |
| 3. Palm colors | Done. Four reds and oranges pushed apart |
| 4. Silk | Done. New sacs, threads, shreds, stirring cocoons |
| 5. Knight's armor | Clipping fixed as far as possible without new animations. **The owner edited the armor and wanted it in the game, so it's in the game**, with a way back |
| 6. 420 film | Done, a second version beside the first |
| 7. Tests and build | Tested in both themes. The PC VR test build is made and starts. The headset test is the owner's |

## 1. Runaway heads (Pumpkin 3, 5 and 7)

| | Before | Now |
|---|---|---|
| Halloween face when hit | None | Shocked: wide eyes, round mouth |
| Halloween face when knocked out | None | Dizzy: crosses, crooked mouth, cracks |
| Christmas faces | Shocked and dizzy | The same |
| Damage, instant kills, sweets | | Not changed |

The new faces are cut from the owner's own pumpkin and use its picture. There is no new texture.

**Room progress**, tested in both themes with one big blast, a kill while shocked, a kill in the air, a kill when cracked, and three powers in one frame:

- Pumpkin 3 and 5 report to the room exactly once, about 0.8 s after the kill, and are gone after 0.95 s.
- Pumpkin 7 never reports to the room, by design: it drops random things instead. It's destroyed once, also after 0.95 s.
- Each kill gave 3 to 15 new sweets.

![Halloween faces](429-Followup-2026-12-31-Evidence/1-Heads-Halloween.jpg)

## 2. Cockroach shells

A shell takes 2 direct hits, or 1 from behind, or 1 that takes a quarter of his health.

| What hits him | Counts as | Breaks after |
|---|---|---|
| Hand, weapon, thrown thing, shot, palm beam | 1 | 2 hits, or 1 from behind |
| The player's explosion | 0.5 | 4, or 1 that takes half his health |
| Chain Zap | 0.25 | 8 |
| Ice, burning, an enemy's blast | 0 | Never |

- Two explosions and one direct hit break it too. One explosion plus one direct hit doesn't: it takes a second direct hit.
- A bottle that hits him and then explodes counts once, as the stronger of the two.
- **A correction:** my last report said an explosion doesn't break a shell. That was wrong. Until now the player's own explosion counted as a full hit. So explosions are weaker now, and Chain Zap is new.
- Eight flying roaches at once: never more than two warned or dived together. The shortest warning was 0.60 s. Same in both themes.

## 3. Palm colors

White before the first sweet, and the color of the sweet eaten most: not changed. Damage and charging: not changed.

| Sweet | Old | New |
|---|---|---|
| Red | FF1215 | **D8001A** |
| Red orange | FF3B0A | **FF5000** |
| Orange | FF8513 | **FF9E00** |
| Coral | FF695B | **FF8698**, pinker |
| Teal, olive, white | 38FFE9, FFE91D | The same |

How far apart two colors look (OKLab distance × 100; in brackets, for someone who is red-green blind). Bigger is easier to tell apart:

| Pair | Before | Now |
|---|---|---|
| Red and red orange | 3.3 (1.9) | 12.3 (11.9) |
| Red and orange | 16.2 (10.3) | 26.9 (22.5) |
| Red and coral | 10.0 (7.5) | 22.3 (20.8) |
| Red orange and orange | 12.9 (8.4) | 15.6 (10.6) |
| Red orange and coral | 7.6 (6.2) | 14.1 (12.8) |
| Orange and coral | 9.1 (6.4) | 15.1 (12.5) |

![Palm colors before and after](429-Followup-2026-12-31-Evidence/3-Palm-Colours-before-after.jpg)

## 4. Silk

| | Now |
|---|---|
| Sacs on the headboard, in the room corners and in the nests | The same white silk as the cocoons. 234 triangles for one (old 192), 889 for the group of three (old 763) |
| Thread behind a web ball | 2 per ball, 0.45 s long, never more than 10 in the air |
| A swatted ball | A few curled shreds, 24 triangles each, in the ball's color |
| A cocoon with something inside | Stirs for 0.75 s every 2.8 to 5.5 s, only within 6 m. Its collider doesn't move |

Threads and shreds come from pools and share one material each. After 5 seconds nothing is left over.

![Sacs in the rooms](429-Followup-2026-12-31-Evidence/4-Silk-in-the-rooms.jpg)

## 5. The Knight's armor

The owner edited `Knight-Armor.blend` this morning: shorter ears on the helmet and higher shoulders. Everything here is built on that edit, and that file was never written to. The fixed armor is a new file, `Knight-Reveal/Final-2/Knight-Armor.blend`.

**Where it is in the game now**

| Place | |
|---|---|
| The four pickups | New look, the same size, the same grab box |
| The Knight in the pause menu | Puts on each new piece you own |
| The guide Knight on the path | Brown body and the whole set |
| The four Knights of the opening | The same set in their red, green, blue and purple |
| The helmet on the HUD | A picture of the new helmet |

Numbers, saves, animations and the skeleton are not changed. The new Knight has 3,974 triangles instead of 4,562, in two materials instead of one. The paint is matte.

![In the pause menu](429-Followup-2026-12-31-Evidence/5-Armor-pause-menu.jpg)
![Pickups before and after](429-Followup-2026-12-31-Evidence/5-Armor-pickups-before-after.jpg)
![In the opening](429-Followup-2026-12-31-Evidence/5-Armor-in-the-opening.jpg)

**Clipping.** What was changed: how the skirt and the toes of the boots follow the bones, slightly thicker soles, and a higher lower rim on the helmet. Standing still, the skirt hasn't moved. The Knight is 102 cm tall. The numbers are how deep a leg goes into the skirt.

| Clip | Frames deeper than 0.5 cm, before → now | Deepest, before → now |
|---|---|---|
| Running | 15 → 3 of 23 | 1.91 → 1.43 cm |
| Attack | 64 → 45 of 73 | 3.15 → 3.17 cm |
| Jump | 22 → 19 of 27 | 3.97 → 2.83 cm |
| Grab and throw | 35 → 22 of 44 | 3.95 → 2.29 cm |
| Fall back | 35 → 29 of 69 | |
| Getting up, both sides | 27 and 32 → 0 | 0.00 cm now |
| Raised arms (victory) | 7 → 0 of 46, fist in the helmet 0.35 → 0.00 cm | 0.04 cm now |

- **What still shows:** in the attack the heel of the back boot goes up to 3.2 cm into the rear hem. In a jump a little skirt still cuts the thigh.
- **Not better:** rolling, being flung and the head stuck in the ground. There his bare hands already go into his own head, so it's in the animations.

![Clipping before and after](429-Followup-2026-12-31-Evidence/5-Armor-clipping-before-after.jpg)

## 6. The 420 film

The new files are in [Knight-Reveal/Final-2](Knight-Reveal/Final-2/README.md). The first version is unchanged in `Final`.

- **The title comes late.** This is the owner's own wish, from later the same day: "after the Knight comes out then the text Four Twenty Knight comes one by one, text by text slam into the screen". FOUR hits at frame 68, TWENTY at 76, KNIGHT at 84. The film is 5 seconds long now, silent as before.
- **Height:** the 4 and the 2 are equally tall and on one line. In the picture they are 625 and 624 pixels high.
- **Head:** the same size as before. The helmet has the owner's shorter ears now.
- **The 0:** no piece of it is left from frame 47 on.
- **Eyes:** round and open while he breaks out, the smile from about frame 56.
- **Paper:** nine uneven strips rip outwards from the two helmet tips and roll up, each in its own way. Six leave with the pieces of the 0, three tear off. Thirty scraps flutter down; the last one is gone at frame 84.
- **Shine:** gold and armor are a little shinier, only in the film. The matte materials are still in the file, and the game's armor is matte.
- **Editable:** everything is ordinary objects, shape keys and keys. The [folder's note](Knight-Reveal/Final-2/README.md) says where to change what.

![The film in pictures](429-Followup-2026-12-31-Evidence/6-Film-in-pictures.jpg)
![The last picture](429-Followup-2026-12-31-Evidence/6-Film-last-picture.jpg)

## 7. Tests

| | Halloween | Christmas |
|---|---|---|
| Heads and room progress | Tested | Tested |
| Shells and eight flying roaches | Tested | Tested |
| Silk | Tested | Tested |
| Armor: pickups, pause menu, opening | Not separately. It has no theme parts | Tested |

- **Walking over the armor:** all 11 cases pass, among them a wall in between, a high shelf, running past at 7 m/s and a piece held in the hand.
- **Files:** 42 changed prefabs, models, materials and settings load, with no missing script, mesh, material or link.
- **Whack-a-Snowman's sounds:** the settings are exactly the ones of the audio improvement, also after switching themes. Checked by their values, not by ear.
- **After the theme test** the project was put back on Christmas, and files that Unity had rewritten without a real change were restored.

### Performance

On the PC, in the Editor in Play, no headset, Christmas. Far more at once than the game ever shows: 8 roaches, 6 cocoons with eyes, 3 runaway heads and a web ball every 0.11 s, three of them swatted each second. "Before" is the same crowd with threads, shreds, stirring and new faces switched off.

| | Median, five rounds of 7 s | Average |
|---|---|---|
| Empty roof | 13.1 ms | |
| Before | 20.2, 20.9, 24.0, 21.3, 23.0 ms | 21.9 ms |
| Now | 22.1, 23.0, 21.6, 22.2, 23.0 ms | 22.4 ms |

- **No clear difference:** 0.5 ms on average, while single rounds of the same kind differ by up to 3.8 ms.
- Never more than 10 threads.
- Triangles in the crowd: about 104,000 before, 105,000 now. The new Knight has 588 fewer than the old one and one more draw call each.
- These are Editor numbers. They say nothing about a Quest.

### The test build

A fresh PC VR development build: `Builds/429_PCVR_TEST_2026-12-31` on the owner's PC, 791 MB, 0 errors, 17 warnings. The [checklist](429-Headset-Checklist-2026-12-31.md) lies in its folder.

- `Playtest.bat` starts it on saves of its own, so the owner's real saves stay untouched.
- **Started once**, without a headset, a window or Steam: it came up to the save menu, ran for 55 s without an error of its own and was then ended. It was not played.
- The owner's save files are byte for byte the same as before this work.
- It isn't in the ZIP, and nothing went to Steam.

## How to go back

| | How |
|---|---|
| Halloween faces | `Chase Heads.asset` > empty Carved Surprised and Carved Dizzy |
| Shell damage | `Roach Wings.asset` > Blast Share 1 and Zap Share 0 = as before |
| Palm colors | `Palm Colours.asset` > type the old values from the table in part 3 |
| Threads, shreds, stirring | `Spider Silk.asset` > Trails, Shreds, Wiggles |
| Silk looks, sacs too | Tools > 429 Game > Enemies > Spider Silk Look > Go Back to the Old Web Balls |
| The armor everywhere | Tools > 429 Game > Items > Knight's Clover Armor > Go Back To The Old Armor. Tested: it restores every prefab |
| Film | The first version is still in `Knight-Reveal/Final` |

The settings are in `Assets/Resources`. All old models, pictures and materials are still in the project.

## Still open

- Everything needs the headset: [checklist](429-Headset-Checklist-2026-12-31.md), about 30 minutes.
- Not measured on a Quest. The numbers above are from the Editor on the PC.
- `Clover429/KnightFront.png` and `KnightBack.png` still show the old armor. The pause menu uses them only if the 3D Knight can't be built.
- The drive K: has only about 10 GB free.

## For the owner to decide

1. **Coral** is pinker now than its sweet. Without that it stays too close to red orange. Fine?
2. **50% and 25%** were read as shell damage per hit, as in the table in part 2. Right?
3. The **plain corner webs** without a sac are still grey, as on the web model that was approved. White too?
4. The rear hem in the **attack**: leave it, or cut the hem a little higher at the back?
5. The **opening's Knights and the guide** wear the new set too, although the brief only spoke of the armor. They were an older model with the armor painted in one piece with the body. Keep it?
6. **The title's tiny jolt:** each word shakes the picture a little when it lands. Keep it? (Word by word is settled: the owner said yes.)
