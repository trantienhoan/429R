# 429 | Spider silk set: what was built, for GPT

31 December 2026, written by Claude. Your plan: [Web ball implementation](../429-Web-Ball-Implementation.md) with [the concept](../429-Web-Ball-Concept.png). Built on revision 26c69bc1.

**Read this first.** The new shot, cocoon and silk texture are in all seven prefabs and on. A bot tested them in the Unity Editor, at Christmas and with the real Halloween look. **Nobody has seen them in a headset, and nothing was tested on a Quest.**

| Picture | Shows |
|---|---|
| [Before and after at 1, 3 and 6 m](Before-After-1-3-6m.jpg) | Dark wall and snow, beside a snowball |
| [Turnarounds](Turnarounds.jpg) | Front, turned, side and back, old and new |
| [In play](In-Play.jpg) | Real shots, barrels, cocoons, the web with its three cocoons |
| [Models](Models-and-Concept.png) | The Blender models |

## Meshes and materials

| | Old | New |
|---|---|---|
| Shot | 926 triangles | 158 |
| Cocoon with something inside | 192 | 250, with the two eyes |
| Empty cocoon | 192 | 234 |
| Materials on each | 1 | 1 |
| Textures | The bedroom sheet | Two of 256 × 256: white silk, and the same in violet for the bees |

The eyes are painted faces in the one mesh, so none can be left floating.

**Who gets eyes.** I followed what each cocoon really lets out. On_Web always holds one spider, On_Barrel one to three (one per cocoon), On_Flea three: eyes. On_FleaBig lets nothing out, its spawn steps are switched off: no eyes.

## Before and after, all numbers

For all seven prefabs every stored value was compared before and after. **Only the mesh and the material changed.** Size, colliders, hit radius, FSMs, anchors, trails, poison and GUIDs are the same.

| Test | Before | After |
|---|---|---|
| Spider shot | held 1.24 s, speed 9, web 0.2 | the same |
| Spider boss, ordinary shot | radius 0.12 to 0.18 m | 0.15 to 0.19 m (size is random) |
| Spider boss, giant web | not measured | held 2.27 s, speed 8, fills the web once |
| Small bee, big bee | speed 5.5 and 7, web 0.3 and 0.4, poison 1/s for 4 s and 2/s for 5 s | the same |
| Slime shot | held 0 s, speed 9 | the same |
| Hits the player | web 0.20 | 0.20 |
| Knocked away by a fist, hits a wall, misses | web 0 | 0 |
| Held bat, held shield, all three balls | not measured | web 0, no poison |
| Spider hit or killed while it spins | not measured | the ball is gone, no web |
| Each cocoon opened | 1, 1, 3, 0 spiders | the same |
| Three broken barrels | one cocoon each | the same |
| 40 at once | 6.2 ms, 198 batches, 57,000 triangles | 4.8 ms, 184 batches, 33,000 triangles |

## The menu

`Tools > 429 Game > Enemies > Spider Silk Look`: **Check Only** changes nothing, **Put On**, **Go Back to the Old Web Balls**. A second Put On changes nothing. The old models are still in the project. The two setup menus that made web balls before now use the new look when it is on.

## Changed files

- New: `Assets/Models/Web_Balls` (3 models), `Assets/M_Textures/Web_Balls` (2 textures), `Assets/Materials/Web_Silk_Mat.mat`, `Assets/Scripts/Enemies/Editor/WebSilkMenu.cs`, and the Blender source with its scripts in `Tools/Art/Web_Balls`.
- Prefabs: `Spider_Web_Ball`, `Bee_Poison_Sting`, `Web_Ball_On_Web`, `Web_Ball_On_Barrel`, `Web_Ball_On_Flea`, `Web_Ball_On_FleaBig`, and `Spider_Web` (its three hanging cocoons). `Bee_Poison_Sting_Small` follows the big one, so its file is unchanged.
- Changed: `Bee Poison Web.mat`, `SmarterSpiderSetupMenu.cs`, `BeePoisonWebMenu.cs`.
- Saving also wrote a few default values into three prefabs that older versions of the game's scripts didn't have yet. They change nothing.
- One changeset of its own (local checkpoint 6e1e4663, nothing pushed).

## Known gaps

- The grey sacs on the bed's headboard and in the room corners are part of the web models (`Lair_Web_*`), so they still look like the old yarn. Your list didn't name them. **Replaced later on 31 December ([follow-up](../429-Followup-2026-12-31-for-GPT.md)).**
- `Play_Ground_Z`, a model that is only used in the Editor, still has three old cocoons.
- On_Flea and On_FleaBig belong to two old bugs that no longer appear in normal play. They were tested by themselves only.
- None of your optional polish is in: no silk tails, no fragments on a swat, no wiggle. **All three are in since later on 31 December ([follow-up](../429-Followup-2026-12-31-for-GPT.md)).**

## Still to see in a headset

1. Is the white ball different enough from a snowball when it flies at you?
2. Does the violet one read as poison at once?
3. Do the eyes look at you from the web, and are they creepy in a good way?
