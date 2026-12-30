# 429 | The legendary shield stores what it stops: proposal

Written 30 December 2026 for Pass 5, point 5. **A proposal. Nothing here is built, and no game file was changed for it.**

**GPT's suggested values are missing.** The brief says "using GPT's suggested values", but they are not in the Pass 5 brief, and a search of `plan/`, `docs/` and the Downloads folder found none. All numbers below are Claude's own, taken from what was measured in Pass 4. The last column of the table is empty for GPT's.

## The idea in three lines

1. The Knight blocks with the shield. What it stops fills the clover on its front.
2. The clover glows in three steps: a third, two thirds, full.
3. The next hard push that hits something lets it all out as one blast. The fuller, the bigger.

No words on screen, no new buttons. The hands buzz only as they do today when a hit is blocked.

## What the shield does today

| | Today | Source |
|---|---|---|
| Stops | Bug bites, webs, spit, book and box blasts, the snowman's ice: all of it, every time | read in the code |
| Doesn't stop | The giant's ordinary fists, slams and jumps | read in the code: they never ask the shield |
| Wears out | Never by blocking. It lasts 210 s from the first grab | prefab |
| Grows | Twice the size while the trigger is held | prefab |
| A push alone | Cockroach (4 health): 0 below about 9 m/s, 1 at 11 to 12 m/s. Bee (3 health): 1 at 5 to 9 m/s | measured, Pass 4 |
| With the Weapon Master skill | Every hit also blasts: 0.9 m, 8 damage less toughness, 0.4 s or more apart | measured, Pass 4 |
| Fairy's charge | Adds up to 100% to the push. Half and full feel the same at ordinary speed | measured, Pass 4 |

So the new blast has to be clearly better than the Weapon Master one, or nobody notices it.

## Suggested numbers

| | Claude's value | Why | GPT's value |
|---|---:|---|---|
| Full charge | 40 damage stopped | A roach or bee bite is 9 to 14, a spider 7 to 8 (measured 4 December, no Toughness). So 3 to 5 blocks | |
| Counts | What the attack would have done before Toughness and armor | A strong build doesn't charge slower | |
| Most from one hit | 20 (half) | One mini boss hit (31 to 56) doesn't fill it alone | |
| Same attacker again | Half, within 2 s | Standing still in front of one bug isn't the best plan | |
| Fades | Nothing for 8 s, then 5 a second | The charge is for this fight, not the next one | |
| One third (13) | 1.0 m, 4 damage | Kills one ordinary cockroach that has no toughness | |
| Two thirds (27) | 1.4 m, 8 damage | As strong as Weapon Master, half as wide again | |
| Full (40) | 1.9 m, 14 damage | Clears the bugs round the Knight | |
| Push needed | 5 m/s and a touch on an enemy | A light touch keeps the charge, as today | |
| Knock back | Small bugs 1.5 m | Reuses the Big Shove candy's push | |
| Bosses, mini bosses | The damage once, no knock back, no stun | Boss fights keep their length | |
| Pause | 0.6 s between two blasts | Same rule as in The Last Tower | |
| The Knight | Never hurt by it | | |

**With Weapon Master:** the stored blast replaces that hit's skill blast. They never go off together.
**With the Fairy's charge:** it adds to the push only, not to the blast.
**Grown shield:** the same blast. It already covers more.

## What stays apart

**The Last Tower keeps its own rules.** Two blocks give one charge there, one push uses it, 20 damage of 200, 0.75 m (0.98 m when grown), 0.6 s apart. That shield is judged by the tower's own code (`Weapon.Blocks`), so this system would simply not run there. One check belongs in the test: play the tower with the switch on and off and compare the same seed.

Also untouched: the wooden shield, the two-fist guard and the Bubble candy.

## How it would be built

- One small component next to `LegendaryGear` on the legendary shield's prefab. `LegendaryGear.TryBlock` already is the one place where a block happens, but it isn't told how strong the hit was. Each of the 13 places that call it would pass its damage. That is most of the work.
- The blast is the existing `Blast`, at the plate, with the existing smoke.
- The glow uses the clover's material through a property block. No new light.
- A switch, off by default: Tools > 429 Game > Weapons > Shield Stores What It Stops (Trial).

## Test list

1. Five blocks from one spider, from five spiders, and from a cockroach boss: charge after each.
2. Blast at each step on a cockroach, a bee, a red mini boss and the giant. Distance hurt and not hurt.
3. Shake for 5 s at full charge: one blast.
4. Drop it, holster it, let its time run out, die, change rooms: no charge left over, no late blast.
5. The Last Tower, same seed, switch on and off: the same result.
6. Headset: does the Knight see the glow without looking for it?

## For the owner and GPT to decide

1. GPT's numbers, or these?
2. Should the shield also stop the giant's ordinary fists? Today it doesn't. Stopping them would fill the charge quickly and make the last fight easier.
3. Should the charge fade at all?
