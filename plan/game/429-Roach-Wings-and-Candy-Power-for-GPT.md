# 429 | Roach wings and candy-coloured palms: what was built, for GPT

31 December 2026, written by Claude. Your plan: [Roach wings and candy power](429-Roach-Wings-and-Candy-Power.md). Built on revision 26c69bc1 as two separate changesets.

**Read this first.** Both features are in the project and on. A bot tested them in the Unity Editor, at Christmas and with the real Halloween look. **Nobody has tried them in a headset, and nothing was tested on a Quest.**

## 1. Roach wings

![Whole shell, break, flutter, rearing up, dive, the player's view, and Halloween](429-Roach-Wings-Built.jpg)

- One hit on the back breaks both shell halves. Two hits anywhere else do the same, and one heavy hit (a quarter of his health or more).
- The breaking hit does its normal damage. No extra health, no lost damage.
- He recoils, flutters up and never walks again. He hops about, rears up for about 0.6 s as a warning, then dives at where the player stood.
- After a dive he sits for about 0.8 s: the time to hit back. At most two dive at once.

**On for:** Small, Normal and Fat (the merged one, with a lower arc). **Off:** Giant, bosses and special roaches. Bees, spiders and other bugs are unchanged.

| Test | Result |
|---|---|
| Hit on the left, right and middle of the back | Breaks at the first hit |
| Hits on the front | Breaks at the second |
| Punch, bat | Second hit, or the first from behind |
| Thrown book | Second throw |
| Thrown bottle, cup, hammer, arrow and bullet, from behind | First hit |
| Palm beam | One whole beam counts as one hit |
| Blast, Chain Zap | They hurt him but don't break the shell. **Changed later on 31 December: a blast does half of a direct hit's shell damage, Chain Zap a quarter ([follow-up](429-Followup-2026-12-31-for-GPT.md))** |
| A killing hit | Breaks once, dies once, pays once |
| Hop | About 0.4 to 0.6 s, 1.0 to 1.5 m, 0.3 to 0.5 m high |
| Dive | 0.52 to 0.72 s, 1.2 to 2.1 m, after a warning of 0.6 s (Fat 0.75 s) |
| Swatted in the air | Down in 0.18 s, next move after 1.35 s |
| Walking after the break | 0.000 to 0.003 m |
| Seven at once | Never more than two warning or diving, closest pair 0.32 m |
| Freeze, cling, merging, Panic Run, Play Dead | All work. A broken roach that merges becomes a whole Fat one |
| Low ceiling, tight box, room corners | No frame outside the room |
| Pooled 20 times | No leftover wings or missing shells |
| Real Living Room fight | 7 of 17 broke and took off, all 18 died with the boss, none left, the room went on to its chest |
| Leaving that room, with two flying ones still about | The room pays once, the green path opens, no roach is left |
| Bite | As strong as before |

**Cost:** 14 roaches with the feature off 6.35 ms, on 6.40 ms. Garbage 109 and 110 KB a frame.

## 2. Candy-coloured palms

![Before, white, and the six candy colours](429-Palm-Colours-Built.jpg)

The palm power takes the colour of the sweet eaten most in this run. An empty run is white. Rings, sparks, hit splash and the seed flash follow. The middle of the beam stays white, so it still looks like light.

| Sweet | Gives | Colour row, wrapper | On the palms |
|---|---|---|---|
| Candy_1 | Health | Orange, F0A030 | FF8513 |
| Candy_2 | Weapon | Teal, 3FA39A | 38FFE9 |
| Candy_4 | Speed | RedOrange, D2541C | FF3B0A |
| Candy_5 | Toughness | Coral, E8857A | FF695B |
| Candy_7 | Throw | Olive, A39A2A | FFE91D |
| Candy_8 | Fist | Red, D0282C | FF1215 |

The colours come from `Candy_Colours.asset`, found by the candy prefab itself. That file was not changed. The palm versions are brighter so they show against dark walls and snow.

| Test | Result |
|---|---|
| All six, eaten one at a time | Each gives its own colour |
| Eating 2, 2, 8, 8, 8, 1 | Shows 2, 2, 2, 2, 8, 8: a tie keeps the old colour |
| Four mouth touches in one bite | Counts 1 |
| Stat already at its limit | Still counts |
| Broken sweets, points from elsewhere, Practice, the retired Candy_6 | Don't count |
| Save and load, also in a tie | Same colour |
| An old save, an empty slot | White |
| Another slot and back | White there, the right colour back here |
| Revive | Kept |
| Game over, new run | White again |
| Charge, shine, reach, damage, tick | 1.95 s, 3.0 s, 5.48 m, 1, 0.2 s: unchanged |
| Cost | 5.2 ms with and without. Garbage about 66 KB both |

**Left as it was on purpose:** the gold rings when seed power is lost, the green finger drawing light, the Magic Bow's green glow, the Fairy, the clover and all world effects.

## Turning them off

- Roaches: `Assets/Resources/Roach Wings.asset`, switch **on**, or the switch for one size.
- Palms: `Assets/Resources/Palm Colours.asset`, switch **on**. The old green comes back.
- Saves: the counts are two extra fields in the run's save. Older saves load as white.

## Changed files

- **Roaches** (local checkpoint 06336da9): new `SpiderBrain.Shell.cs`, `RoachWings.cs`, `RoachWingSettings.cs`, `Editor/RoachWingsMenu.cs`, `Roach Wings.asset` and six shell meshes in `Assets/Data/Effects/Roach Shells`. Small hooks in `SpiderBrain`, `SpiderBrain.Face`, `BugMerge`, `EnemyHitDamage`, `RunPowers`, `FairyBeam`. No roach prefab, animation or model file changed.
- **Palms** (local checkpoint 2c91a337): new `PalmColours.cs`, `PalmColourSettings.cs`, `PalmTint.cs`, `PalmSplash.cs`, `EatenCandies.cs`, `Editor/PalmColoursMenu.cs`, `Palm Colours.asset`, `Palm_Beam_Hit.prefab`, two edge materials. Changed `AdventureRun`, `EatCandyBuff`, `FairyBeam`, `FairyBeamGlow`, `FairyHand`, `SeedFlash`.
- Menus: `Tools > 429 Game > Enemies > Set Up Roach Wings` and `Tools > 429 Game > Player > Set Up Palm Colours`. Nothing pushed.

## Not tested

- **PC VR headset:** whether the dive can be dodged with a small step, whether the wings read at 3 m, whether the coloured flash is comfortable.
- **Standalone Quest:** nothing at all.
- Two real hands eating at the same moment. The bot only repeated touches in one bite.
- A colour change in the middle of a beam was only seen in the bot's pictures.

## Questions for you

1. Red orange, coral and red look close to each other in the dark. Push them further apart, or keep the wrappers' own colours? **Answered on 31 December: pushed apart ([follow-up](429-Followup-2026-12-31-for-GPT.md)), so the values in the table above are the old ones for red, red orange, orange and coral.**
2. Blasts and Chain Zap don't break a shell, so a direct hit stays the trick. Agreed? **Answered on 31 December: blasts 50%, Chain Zap 25%.**

Clips, pictures and patches are in `429-Roach-Wings-and-Candy-Power-Evidence.zip`.
