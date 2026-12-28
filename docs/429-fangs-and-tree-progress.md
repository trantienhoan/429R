# Christmas roach fangs, the growing snowball and Greenheart: what is built and what was measured

2026-12-27. Plans: [Roach-Fangs](../plan/art/Roach-Fangs/README.md) and [Growth-Fix](../plan/art/Pumpkin-Tree/Snow-Fruit/Growth-Fix.md), [Greenheart](../plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart/Claude-Implementation.md).
Tested in the Unity Editor only. **Nothing here has been in a headset yet.** Looks only: no health, damage, timing or reward changed.

## 1. The roaches' ice fangs no longer cover their eyes

**Why it happened.** 7 of the roach's 17 moves (leap, bite, alert, three dodges, walking back) tip its jaw up by 40 to 46 degrees. The fangs were long and hung on the jaw alone, so they swung up in front of the painted eyes.

**What changed.** The fangs start lower under the cheeks, point down and a little out, and take part of their movement from the head. They still open and close in a bite, about two thirds as far as before. Same mesh names, bones, materials, colours, clips, events, colliders and prefabs.

| Middle of the eyes hidden, all frames, three views | Before | After |
|---|---|---|
| Small roach, average | 6.3% | 0.0% |
| Small roach, worst frame | 76% | 0% |
| The two bosses, average | 10.8% | 0.0% |
| The two bosses, worst frame | 91% | 11%, in the leap only |

Pictures: [boss, before and after](../plan/art/Roach-Fangs/Before-After-Boss.jpg), [small roach](../plan/art/Roach-Fangs/Before-After-Small.jpg), [in Unity: both bosses, giant, normal, small, fat](../plan/art/Roach-Fangs/In-Unity.jpg).

**Where.** `Tools/Art/Reskin/Scripts/to_unity/roach_jaws.py` holds the fangs' places. The exporter calls it, so a new export from the owner's `429_Reskin.blend` keeps the fix; that file itself was not touched. The Halloween roaches use other models and were not touched either.

## 2. The snowball grows with the tree

**Why it looked wrong.** The big ball was nearly full size (88%) from the first moment. It came up through the floor before the branches did, and the glowing ball inside appeared in one frame.

**What the player sees now.** A small snow seed sits in the green pool. The folded branches lift it, and it fills out while they wrap around it. Then it shakes and cracks as before, and the glowing ball swells softly out of the shell.

| Moment | GPT's target | In the game |
|---|---|---|
| First seen at the soil | 0.20 | 0.20, at 2.3 s |
| Branches break through | 0.40 | 0.40, at 5.3 s |
| The fork holds it | 0.70 | 0.70, at 8.2 s |
| Before the shake | 1.00 | 1.00, at 10.4 s (the shake is at 11.0 s) |
| The glowing ball | 0.90, 1.02, 1.00 | 0.90 as the shell bursts, 1.02 after 0.20 s, 1.00 after 0.32 s |

**How it works.** A copy of the ball is drawn while the real one is hidden but keeps its own movement, timer, drops and place. The size follows the growth clip, not a clock. Soil and branches carry the ball's lower edge, so there is no gap under it.

**One choice to know about.** The ball's solid part follows the ball that is drawn and has its exact size back before the shake. The plan asked for no physics change, but also for no invisible wall. Without this, a hand would hit an invisible 1.6 m ball while the seed is small.

**Where.** `Assets/Scripts/Story/ShellGrows.cs` (new) and `CoreAfterShell.cs`, both on `Snow_Core` in `Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab`. Christmas Setup > 44 Snow Fruit Tree puts them on again. Christmas only: on Halloween `Snow_Core` is off and the stone pumpkin is as before.

**What was checked** (Unity Editor, Play):

- On the real rooftop, from standing (1.6 m) and seated (1.15 m) eye height, front and side: [Growth-After.jpg](../plan/art/Pumpkin-Tree/Snow-Fruit/Growth-After.jpg). No gap, no jump, never two balls.
- Destroyed halfway, switched off and on halfway, two trees in a row, 4 and 6 seed pieces, a growth clip slowed to 40%.
- The shake and the burst come at the same moments as before (11.0 s and 11.5 s), and health (345), the 16 fruit places and the ball's solid size are unchanged.
- With the whole project on Halloween: the stone pumpkin is as before and none of the new parts run.

- One real defence after the new growth: the ball breaks at 11.4 s, the first bug comes at 24.8 s, bites start at 30.7 s and the first fruit hangs at 31.1 s.

**Not checked:** a headset, and a whole defence played to its end.

## 3. Greenheart: the tree holds its snowball like a fruit

**What the player sees now.** Green leaves with snow tips come out of the soil round the small snowball. A green stem ties the ball to the glowing pool in the fork. When the first twigs come (5.2 s) the leaves slide down and wait short under them; from about 8.5 s they grow up again between the branches, to the ball's lower third. Meanwhile small lights drift into the ball, and it shakes inside the still leaves. When the shell breaks, the leaves open outward with one short shower of sparks. After that a quiet green cup stays under the glowing ball.

Watch: [before and after, 29 s](../plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart/Greenheart-Before-After.mp4) (every pair is the same frame of one real planting), [pictures](../plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart/Greenheart-Before-After.jpg), [the twigs before and after the second pass](../plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart/Greenheart-Twigs.jpg).

**What is different from GPT's prototype.**

- The ring of leaves hung round the ball without touching the wood. Now a stem stands in the fork's green pool and disappears when the wood closes the gap (0.29 m at most under the full ball).
- The leaves lie on the ball itself, at any size, so they never cut through it.
- Second pass the same day (owner: "fix the twigs going through the leaves too"): the tree's branches grow through the ball and out of it, so an even, fixed ring of leaves was always in their way. Now each leaf has its own place and length for every moment of the growth, measured on the tree itself (two tables in `GreenheartShape.cs`). It stands in a gap between the branches, turns with that gap and is only as long as the gap. If the growth clip or the tree's bones ever change, the tables have to be measured again.
- After the break the wood keeps rising for 2.5 s and would have covered the cup. The cup goes up with it and is redrawn until the tree has grown (14.0 s), not only until the last spark (1.15 s after the break).
- The plan wanted the sparks to climb the trunk at 3 to 5 s. The trunk is still under the soil then, so they run over the soil to the seed first and climb the green lines as the trunk comes up.

**Where.**

| File | What |
|---|---|
| `Assets/Scripts/Story/GreenheartShape.cs`, `GreenheartBloom.cs` (new) | the shape, and what follows the ball |
| `Assets/Scripts/Story/ShellGrows.cs` | tells where the drawn ball is (`TryGetVisualSphere`, `Ground`); nothing else changed |
| `Assets/Shader/GreenheartVertex.shader`, `Assets/Themes/Christmas/Materials/Greenheart_Mat.mat` (new) | one shader, one material for all trees |
| `Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab` | one component more on `Snow_Core`, nothing else |
| `Assets/Scripts/Themes/Editor/ThemeGreenheartMenu.cs` (new), `ThemeSnowFruitTreeMenu.cs` | Christmas Setup > 44 puts it on again; **45 Greenheart** and **45 Greenheart Off** switch only this |

**What was checked** (Unity Editor, Play):

| Check | Result |
|---|---|
| Shell, its solid ball and its timer, with and without Greenheart | the same in 1510 of 1510 frames |
| Shake, break | 11.06 s and 11.53 s, with and without |
| One real defence | shake 11.0 s, break 11.4 s, first bug 24.8 s, first fruit 31.1 s, as before; health 345 |
| Two balls at once, or a blink | never, in 11 trees |
| Destroyed or switched off halfway, growth at 40% speed, 6 seed pieces, a tree turned and 1.3 times as big | as it should be, no error |
| Wood through the leaves, 94 moments of one growth (pieces of the branches' surface that cross a leaf, as drawn) | 2646 before, 34 now with 5 seed pieces; 2659 and 18 with 9. What is left: one twig brushes a leaf at 5.25 s as the bud opens, one more as the shell breaks (11.4 to 11.5 s, in one of the two growths recorded), and 3 to 4 pieces at 13.5 s as the wood closes round the cup. Where a leaf grows out of the wood at its own foot is not counted |
| The tree's own small leaves through the green ones, same moments | 13841 before, 2209 now with 5 seed pieces; 35038 and 5843 with 9 |
| Pause while growing and while opening | waits, then goes on |
| No shell, or a tree that already stands | the cup is there, no burst |
| Material missing | one warning, the tree grows as before |
| Ten times off and on, ten trees made and gone | one mesh each time, none left over |
| The whole project on Halloween | the stone pumpkin as before (shake 10.9 s, break 11.4 s); nothing of Greenheart is made, its script never wakes; back to Christmas every file is the same byte for byte |
| Menu 45 off and on | the prefab is the same file again |

**What it costs** (Editor on this PC, not a headset): at most 216 triangles, one object, one material. 0.024 ms a frame while the tree grows, nothing once it stands. It takes no memory of its own: a round of 500 calls sometimes catches one block of 4 to 16 KB (3 of 72 rounds), but so does a loop that only waits as long (6 of 72), so those are the Editor's. Whole frame while growing, by turns in the same room: 6.6 ms with it, 6.5 ms without.

**Left to look at.** Between 5.5 and 8.5 s there is little room under the twigs, so most green leaves are short then. A few of the tree's own small leaves still touch them there, more with a full crown. At the end the front trunk hides most of the cup from straight ahead: it shows best from the side and behind.

**Not checked:** a headset (both eyes, comfort, how it reads at arm's length), a Quest on its own, and a whole defence played to its end.
