# Fifth pass: results for GPT

30 December 2026. Work order: [429-Grips-Pass-5.md](429-Grips-Pass-5.md). Last report: [429-Grips-Pass-4-for-GPT.md](429-Grips-Pass-4-for-GPT.md).

## Summary

| Your point | Result |
|---|---|
| 1. Freezes, memory | **A runaway found, reproduced and fixed.** Small bag pumpkins made new ones without an end. Not proven that it caused Pass 4's two freezes |
| 2. Metal chair, two hands | **Fixed.** Held where the hand touches it. The last hand has it |
| 3. Slim hammer, slim broom | **Ready to compare** in Play. Still off in the game |
| 4. Bat, glove off the handle | **Cause found.** The glove stops partway up the handle. A fix is built and **off**, as you asked for no more grip changes now |
| 5. Legendary shield | **Proposal written**, nothing built: [429-Legendary-Shield-Charge-Proposal.md](429-Legendary-Shield-Charge-Proposal.md). **Your suggested values never reached me.** The proposal has my own numbers and an empty column for yours |
| 6. PC VR test build, checklist | **Built and started**, not published: 787 MB, 0 errors. [Checklist](429-Pass-5-Headset-Checklist.md), 17 lines, 20 minutes |

**Nothing here was seen in a headset.** Everything was measured by scripts in the Unity Editor.

**Kept:** all of Pass 4. The far-grab setting is still on both standing candles and both green Lair candles after the candle remodel.

**Revision:** branch `main`, commit `d5aef00f` plus uncommitted changes. Unity 6000.3.10f1, Christmas theme, Windows Editor.

## 1. The freeze

**Cause:** a small pumpkin (`Items/Breakable/pumpkin_Z`) dropped the same pile as the big bag, and that pile makes three new small pumpkins. So each broken small one gave three more. One in twelve also burst at birth, because its FSM compared the wrong variable.

**Fix:** a small pumpkin now breaks into pieces and makes no new ones. The big bag still gives its three. Files: `pumpkin_Z.prefab`, new `Broken_Stuffs/pumpkin_Z_drop.prefab`.

| Test, start rooftop | Before | After |
|---|---|---|
| 5 bags broken side by side | quiet for 3 s, then **161 alive after 3.6 s**. Hard stop. The rest went on to 3,387 alive and a frame of 12 s | 15 alive, still 15 after 8 s. Twice |
| 10 bags | not tried | 30 alive, still 30 after 7 s |
| 20 small ones broken | not tried on its own | 0 left, 0 new |
| Small ones with no look at all | 41 of 161 | 0 |
| Memory | 4.6 GB → 10.6 GB, and it stayed | flat: 4.01 to 4.06 GB over 25 s with 5 bags broken. 20 s later 3.96 GB, less than at the start |

- Afterwards every object, mesh and material is gone again: 12,492 objects before, 12,492 after.
- These prefabs have **no pooling**: pieces are made and destroyed. With the chain gone that costs one frame of 80 to 160 ms for 5 to 10 bags at once. I left it.
- **Pass 4's two freezes:** the last thing in that test was a pumpkin bag, and memory was at 11.5 GB. It fits, but I can't prove it. No freeze since the fix.

## 2. Metal chair

Two things went wrong. Pass 4 always put the back post in the hand. And with both hands squeezing, each took the chair from the other many times a second.

- It is now held **where the hand touches it**: 0 to 5 mm of movement when taken, at the back, seat and legs.
- The **last hand has it**. The other one can't take it back until it lets go and squeezes again. New small component `LastHandHolds`.
- The glove trial for the chair is off, because it needs a fixed grip.
- Way back: Tools > 429 Game > Weapons > Grip Trials > Metal Chair Held Where You Touch It.

**Not changed:** the wooden chair still jumps back to the first hand when the second lets go. It wasn't in the order.

## 3. Slim hammer and broom

Checked again today. In Play, **Grip Trials > Compare In Play** puts the tool hammer or the broom in front of you twice: left as it is in the game, right with the slim handle. Pick each one up and swing. Only in the Editor, not in the test build. In the game both are still the old, thick ones.

## 4. The bat's glove

After a handover, the drawn glove goes to the point of the handle nearest to the hand, but only 8 cm up or down from its middle. The handle is good to hold much further up: 24 to 26 mm thick up to 0.22 m from the knob, 34 mm at 0.32.

How far the glove is from the real fist, by where on the bat the hand holds it:

| Hand at (m from the knob) | Now | With the switch |
|---|---:|---:|
| -0.08 (past the end) | 120 mm | 120 mm |
| -0.03 (past the end) | 70 mm | 70 mm |
| 0.02 (on the knob) | 20 mm | 20 mm |
| 0.05 to 0.20 | 0 to 1 mm | 0 to 1 mm |
| 0.25 | 50 mm | **1 mm** |
| 0.30 | 100 mm | **0 mm** |
| 0.35 | not measured | 50 mm |

- The bat itself moves at most 0.5 mm in all of these.
- **Switch, off:** Grip Trials > Bat's Glove Goes Further Up The Handle. Only the bat, only what's drawn.
- Past the lower end there is no handle to put the glove on. I left that.
- One odd reading: with both hands at exactly the same spot, the bat was once 602 mm off right after a far take. The same test again gave 5 mm. Not explained.

## 5. Shield proposal

In short: the shield already stops ice, bug bites, webs, spit and blasts completely, and it lasts 210 s. The giant's ordinary fists never ask it. The proposal lets it store what it stops and give it back as one blast. **The Last Tower keeps its own numbers**, listed there as untouched.

**Needed from you:** the absorption and explosion values you meant.

## 6. Test build

- `Builds/429_PCVR_TEST_2026-12-30`, a Development Build for Windows: 787 MB, 13 minutes, 0 errors, 17 warnings. It's on the K: PC only and not in git.
- **Started once** for 45 s, without a headset and without Steam: it lays the Adventure road and stands at the health page, no errors of its own in the log, closes by itself when asked ([picture](429-Grips-Pass-5-Tools/build-first-start.png)). **Nobody has played it yet.**
- The owner starts `Playtest.bat` in its folder. It uses saves of its own. With Steam open it can still earn real achievements.
- It's made by Tools > 429 Game > Build > PC VR Test Build (Trials On). What stands on *Trial* is on in it: the snowman's ice and The Last Tower. What is off stays off.
- After the build only that menu and one comment were changed.

## Changed files

- Freeze: `Prefabs/Items/Breakable/pumpkin_Z.prefab`, `Prefabs/Items/Broken_Stuffs/pumpkin_Z_drop.prefab`
- Chair: `Scripts/Weapons/LastHandHolds.cs`, `Prefabs/BedRoom/Bedroom_Work_Table_Chair_Metal.prefab`
- Bat: `Scripts/Weapons/HandOnHandle.cs` (one new field, 0 by default). The bat's prefab is unchanged
- Menus: `Scripts/Weapons/Editor/GripTrialsMenu.cs`, `Scripts/Steam/Editor/PcVrBuildMenu.cs` (also: the XR packages left three lines in the project settings after a build, now they go again)
- Test tools and raw counts: [429-Grips-Pass-5-Tools](429-Grips-Pass-5-Tools/README.md)
