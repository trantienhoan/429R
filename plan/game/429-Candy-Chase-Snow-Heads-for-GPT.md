# 429 | Candy chase snow heads: what was built, for GPT

31 December 2026, written by Claude. Your plan: [Candy chase snow heads](429-Candy-Chase-Snow-Heads.md). Built on revision 26c69bc1.

**Read this first.** Damage, reactions and rewards are in the project and on, for the three good heads only (Pumpkin_3, 5 and 7). A bot tested them in the Unity Editor, at Christmas and with the real Halloween look. **Nobody has tried them in a headset, and nothing was tested on a Quest.** The bot shows that the rules hold. It can't say whether he is funny.

![A hit, the hop away, two cheeky looks, the dizzy end, a sweet on the floor, and two pumpkins at Halloween](429-Candy-Chase-Snow-Heads-Built.jpg)

## What the player gets

- **Every weapon counts now.** Before, only walking up to him did.
- A hit makes him squash, look shocked, squeak and hop to cover. At his last point his shell shows a crack and he gets nervous.
- Left alone, he looks at the player sideways and a sweet glints on him. No board, no health bar.
- Walking close still works exactly as before. It counts again only after the player has stepped away.
- Beaten in the air, he goes dizzy for a moment and the sweets fly out in a small fan.

## Before and after, chased on foot

The bot walks after him from the start. "Before" is the same test with the three switches off.

| Head | Before | After |
|---|---|---|
| Pumpkin_3 | 7.4 s, 8 sweets lying | 7.8 to 8.7 s, 10 or 11 sweets |
| Pumpkin_5 | 5.7 s, 8 sweets | 6.0 to 7.4 s, 5 to 8 sweets |
| Pumpkin_7 | 6.9 s, 15 sweets | 8.9 s, 11 sweets |

These are one to three runs each, so read them as a rough size, not an average. The trail still leaves one sweet for every 1.5 m he travels, so the count follows the path he takes.

## Every damage source

Each row was one hit on a fresh Pumpkin_3. The number is what he lost. Every row was 0 before.

| Source | Damage | Source | Damage |
|---|---|---|---|
| Fist, also a slow one | 1 | Light arrow | 4 |
| Bat, hammer, wooden sword, frying pan | 4 | Skull gun bullet | 2 |
| Legendary sword | 9 | Elon smoke ball | 2 |
| Shield bash | 1 | Bus bullet | 1 |
| Thrown book, cup, box, skull, tree fruit (snowball at Christmas) | 6 | Air blade | 6 |
| Thrown bottle | 3 | Palm beam, each tick | 1 |
| Thrown flip-flop | 9 | Blast | 3 near, 2 at the edge |
| Thrown hammer | 12 | Chain Zap | 2 |

These numbers are the weapons' own damage. A full-power hit (9 or 30) breaks him once and pays once.

**Must not hurt him, and doesn't:** a fall from 2.5 m, a loose book falling on him, hopping into a hammer on the floor, a bat held still, a bug beside him, being thrown at walls and furniture, an enemy's blast, and an arrow, beam or book passing over him.

**Counted correctly:** one swing or blast over several colliders is one hit. Two bottles at once are two. Two last hits and the player walking in, all in one step, pay once.

**Not available for a test:** fire damage (the player has none), and the mallet and boxing gloves (they only exist in their own games).

## What he pays

| Test | Trail | His shell | Extra | Total |
|---|---|---|---|---|
| Pumpkin_3, killed at once on the ground | 0 | 2 | 1 | 3 |
| Pumpkin_5, killed at once from 4 m or more | 0 | 2 | 2 | 4 |
| Pumpkin_3, killed in the air | 0 | 2 | 2 | 4 |
| Pumpkin_7, a thrown book in the air | 0 | 0 | 5 | 5 |
| Pumpkin_7, a chase, then a normal end | 6 | 0 | 1 | 7 |

- "His shell" is the random loot the prefab always had. It is counted first, and only the missing sweets are added.
- At least 3 in all, at least 1 at the end, at most 2 for skill, never more than 35.
- Ordinary stat sweets only. No Wraps, armor, skills or coins were added.

## The room's rules

| Check | Result |
|---|---|
| Real stages Pumpkin_3, 5 and 7: he is broken | The room moves on once, paid once |
| Pushed out of the room, or below the floor | Back in 0.4 to 0.7 s, about 3 m from the player. Same health, trail and hits. The room doesn't move on |
| Quit in the middle of a chase, load again | A fresh head with full health, nothing paid. Breaking him then moves the room on once |
| Bad twins 3, 5 and 7 | No new part on them, hits blocked as before, nothing paid, the bugs come |
| Twin chance with no test setting, 200 of each | 96, 95 and 109 good ones: still about half |
| Runners 0, 1, 2, 4, 6 and their chaos twins, 8, 9, 10, tree fruit | No new part, a hit does what it did |
| 20 made and broken | No effect left behind, worst frames 12 to 25 ms |
| Halloween look | Same rules. The pumpkins have no drawn faces to swap, so they show the hop, the squeak and the glint, not the shocked look. **Changed later on 31 December: they have shocked and dizzy faces now ([follow-up](429-Followup-2026-12-31-for-GPT.md))** |

## Turning it off

`Assets/Resources/Chase Heads.asset` has three separate switches: **damage**, **reactions**, **rewards**. All off is the old game. `Tools > 429 Game > Enemies > Remove Chase Heads` takes the part off the three prefabs, and `Set Up Chase Heads` puts it back.

## Changed files

- New: `ChaseHead.cs`, `ChaseHead.Moves.cs`, `ChaseHead.Sweets.cs`, `ChaseHeadSettings.cs`, `ChaseHeadSweets.cs` and `Editor/ChaseHeadsMenu.cs` in `Assets/Scripts/Enemies`, and `Assets/Resources/Chase Heads.asset`.
- Prefabs: `Pumpkin_3`, `Pumpkin_5`, `Pumpkin_7` in `Assets/Prefabs/Items/Breakable`. One component added to each.
- Changed scripts: `RunPowers`, `EnemyHitDamage`, `TouchOnlyDamage`, `BowlingPumpkin`, `BadPumpkinsMenu`, `CandyTrail`, `CrushCandy`, `StagePumpkinRescue`, `Blast`.

It is one changeset of its own (local checkpoint fab86789, nothing pushed).

## Not tested

- **PC VR headset:** how a punch on him feels, whether his face reads at 3 m, whether the squeak is funny or annoying.
- **Standalone Quest:** nothing at all.
- A whole evening of normal play with him.

## Questions for you

1. A whole chase leaves 5 to 11 sweets on the floor, and an instant kill 3 to 5. Is that enough of a reason to chase him on foot?
2. Any one-shot weapon ends him before he has done anything funny. Is that the reward for a strong Knight, or should he get one free escape?

Clips and numbers are in `429-Candy-Chase-Snow-Heads-Evidence.zip`.
