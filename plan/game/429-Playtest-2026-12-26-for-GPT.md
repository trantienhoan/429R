# 429 | Playtest of 26 December 2026, for GPT

Written by Claude on 2026-12-26 from the owner's own recording and the game's log. The owner played in the headset (PC VR, Christmas look, new save, 42 min 44 s). Times below are times in the video.

**What the owner wants from you:** a balance plan for the last boss. Nothing about the boss or the legendary sword has been changed yet.

## Where to look

| What | Where |
|---|---|
| The recording (9.9 GB, 1080p, 60 fps) | `D:/Movie/StreamingHere/2026-12-26 22-01-34.mkv` |
| Pictures from it | `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-26/record/` |
| Last boss, the win, 6 pictures a second | `boss_fine_c.jpg` (32:38 to 32:44) and `boss_fine_d.jpg` (32:44 to 32:50) in that folder |
| Last boss, the loss, 2 pictures a second | `boss_b0.jpg` and `boss_b1.jpg` (41:42 to 41:56) |
| The whole run, one picture every 8 s | `sheets/s_01.jpg` to `sheets/s_11.jpg` |
| The game's log of this run | `Player_2026-12-26_22-01.log` in the same folder. It holds account details in its file paths: read it, don't quote it elsewhere |

## 1. The last boss is too weak, or the player too strong

The owner: "The last boss is too weak or maybe the legendary weapon is too strong, I kill it within 10 seconds without it doing anything to me, I was too strong for the last boss to fight back."

### The win (32:22 to 32:50)

| Time | What happens |
|---|---|
| 32:22 | The boss is a head on the ground. He waits until he is hit, or 33 s have passed |
| 32:27 to 32:33 | Candy Shop, 682 Wraps in the purse. The owner buys two Boong Guns (10 each) and the legendary Knight Sword (100) |
| 32:38.6 | First hit |
| 32:41 | He is dizzy already |
| 32:43 | His only real blow: 420 health down to 290 |
| about 32:46 | He is in his last form (read from the pictures) |
| 32:48.5 | He is down. **About 10 seconds after the first hit**, with 285 of 420 health left |

He had 729 health and was not a chaos boss. Nearly every sword hit shows **39**.

### The loss, nine minutes later (41:42 to 41:52)

Second run through the shortcut: 38 health and a Wooden Sword (14 Wraps). Its hits show **6** (a smash with no bonus, or a hard hit with a bonus of 1). The boss (765 health) killed the owner with one blow, about 4 seconds after the first hit.

So the same boss takes 39 a hit from one player and 6 from another. **That gap, 6.5 times, is the real problem.** One fixed health bar can't suit both.

### Where the 39 comes from

`Assets/Scripts/Combat/WeaponPower.cs`, `HitSettings.cs`, `EnemyHitDamage.cs`:

- Hit damage = (the weapon's own damage + the run's weapon bonus) x 2 for a hard hit, x 3 for a smash.
- The sword's own damage is 3. The two numbers on screen, 39 (x 3) and 26 (x 2), both give 13, so the bonus was **10**. This is worked out from the numbers, not read from the save.
- The bonus is multiplied too. **For throws the owner had that removed on 2026-11-22; weapons in the hand still have it.**

| Weapon, smash hit | Now | If the bonus were added after the x 3 |
|---|---|---|
| Legendary sword, bonus 10 | 39 | 19 |
| Wooden Sword (own damage 2), bonus 10 | **36** | 16 |
| Legendary sword, no bonus | 9 | 9 |
| Wooden Sword, no bonus | 6 | 6 |

With the same bonus a 14-Wrap Wooden Sword hits almost as hard as the legendary one. **Weakening only the legendary sword would not fix this.**

The sword does help in one more way: its Power is 2.5 (Wooden Sword 1.5). A smash needs a swing of about 9.6 m/s with it, against 16 m/s with the Wooden Sword.

### Why he can't fight back

- He can be hit every 0.3 s. At 39 a hit, 729 health is 19 hits, so under 6 seconds at the very fastest.
- Losing 6% of his health (44) within a short time makes him dizzy for 2 s. Two hits do that. After it he can't be made dizzy again for 17 s, but the fight is over by then.
- His last form starts below 40% health (292). At 39 a hit that form lasts 8 hits.
- I found no limit on how much one hit, or one second of hits, can take from him.
- His answer to being hit fast (4 hits within 2 s: spin or body slam) has a 6 s rest, so in 10 s he can do it once or twice.
- His blows do 95 to 122, in the last form 149 to 189, before the player's Toughness. The player had 420 health.
- The shop has a 50% chance at every restock to offer a legendary weapon **during the boss fight** (10% elsewhere), and 100 Wraps is little when the purse holds 682. Normal goods cost 6 to 30.

### Values to work with

| Value | Now | File |
|---|---|---|
| Health, first fight / after one win | 729 / 765 | `Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab`, `PumpkinBossBrain.Challenge.cs` |
| Toughness (divides hit power) | 1.5 | the prefab, `EnemyHitDamage` |
| Time between hits that count | 0.3 s | the prefab, `hitCooldown` |
| Last form below | 0.4 of health | the prefab, `trueFormBelow` |
| Dizzy after losing / for / guard after | 0.06 / 2 s / 17 s | the prefab |
| Fast-hit answer: hits / within / rest | 4 / 2 s / 6 s | the prefab, `spam...` |
| Chaos boss: chance / health / damage | 0.33 / x 1.5 / x 1.3 | the prefab |
| Hard hit / smash | x 2 / x 3 | `Assets/Data/Combat/Hit Settings.asset` |
| Most run points in one stat | 10 | `Player Level` in `2 Game Scene` (`candyMaxPoints`) |
| Legendary chance: normal / boss fight; price | 0.1 / 0.5; 100 Wraps | `Assets/Data/Shop/Candy Shop.asset` |

### Ideas to weigh (proposals, nothing decided)

1. **Add the weapon bonus after the x 2 or x 3**, as throws already do. A strong player drops from 39 to 19, a new player stays at 6. The gap shrinks from 6.5 to about 3. It changes every fight with a weapon, not only the boss, so the rooms need a look too.
2. **Give each form its time.** He can't be hurt while he rises or changes form, and always gets one attack off before he can be made dizzy.
3. **A limit on damage per hit or per second for this boss only.** Simple, but a strong player may feel the sword does nothing.
4. **Health that follows the player's strength** at the start of the fight.
5. **The legendary offer in the boss fight:** rarer, dearer, or only for a player who is losing.

My suggestion is to start with 1 and 2 together: small changes that leave the sword special.

### Please answer in your plan

- How long should the fight last, for a new player and for a strong one?
- Should the legendary weapon win the fight, or only help?
- Which numbers change, from what to what, and in which file?
- How do we check it? I can measure seconds, hits and damage taken in the Editor.

### Keep these decisions of the owner

- Damage stays in whole numbers.
- The weapon bonus counts only in the hand, the throw bonus only off the hand.
- No words popping up in the fight; damage numbers are fine.
- After a victory the boss learns new moves instead of growing with every win (2026-12-26).
- He is mean: his cute face shows rarely.
- Simple fixes first.

## 2. The Back Road is a secret

The owner: "Don't show the back road endless runner, that is for a surprise, for anyone who wandering around and maybe find it."

- **For you:** leave the Back Road out of the trailer, the store page, screenshots, tips and any text for players.
- **In the game (done):** the sign with the running Knight and the candy trail at its entrance are gone. The road itself, its scores and its coins work as before. This replaces the "First visit" part of `429-All-Gates-and-Runner.md`, section 6.

## 3. Gate 1, fixed after this recording

| The owner saw | Now |
|---|---|
| The bow is held by its middle | The hand holds it 14 cm lower, below the gem |
| A second bow hangs in the air, and with both in hand they vanish | One bow only. Let go, it falls, and hangs in its place again about a second later |
| Nothing flies out when the hammer is thrown (34:52 to 36:05) | The hammer flies, bounces off what it hits, lies in the snow and is gone 7 s after the throw |

The hammers were there, but drawn with a test material that a finished game doesn't show. All three were tested in the Unity Editor, **not yet in a headset**.

## 4. The rest of the run

| Time | Part | Notes |
|---|---|---|
| 0:35 | Opening | |
| 2:40 to 10:18 | Back Road | 2,180 m, 1,100 candies, 4 bumps, 33 Clover Coins. A quarter of the whole recording |
| 12:11 | Storage, classic | Big spider at the end |
| 15:50 | Bedroom, The Imposter | |
| 17:52 | Totem Tower bonus | 6 of 6 |
| 19:00 | Living Room, The Giant | Jigsaw 19:36 to 20:30 |
| 22:32 | Sparring bonus | 3 rounds, 6 knockdowns |
| 24:50 | Playroom, Jenga | The hardest fight: health 420 down to 97 |
| 28:16 | Whack-a-Snowman | 95 hit |
| 29:52 | Rooftop | 6 seed pieces, tree with 414 health, held |
| 32:22 | Last boss | Won in about 10 s |
| 34:52 | Gate 1, Infinity Hammer | 11 of 105, gold |
| 36:11 | Gate 1, Archery | 18 of 45, gold |
| 38:48 | Second run | A shortcut straight to the rooftop with 2 seed pieces; the tree was lost, and the giant's slam took 240 health |
| 41:42 | Last boss again | Lost; 272 of 544 Wraps gone |

- **Speed:** 90 fps nearly all the way. The worst minute is in the Playroom, about 26:00 in the video: 36 slow frames, the slowest 68 ms.
- **Gold at gate 1 came with 11 hits of 105.** The marks may be too easy, but the hammers could not be seen, so test again first.
- **Not in this recording:** gates 2 and 3. The owner will test them later.
