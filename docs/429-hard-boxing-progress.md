# Hard boxing in the Living Room: what is built and what was measured

2026-12-28. Plan: the Hard part of [GPT's review](../plan/game/429-After-Overnight-Review.md). Before: [morning report, 3B](../plan/game/429-Morning-Report.md).
Tested in the Unity Editor only, with a simulated fighter. **Nothing here has been in a headset yet.**

## The rule

Only the bonus after the Living Room, only on Hard. A head hit counts double when:

- he winds up or throws,
- he stands open after a parry,
- or it is the first head hit within 0.2 s after his punch ends. Once for each of his punches.

Every other head hit still counts, as a plain one: while he taunts, stands open, holds his guard low or steps in. His health stays at x1.15.

**One reading of the review:** his own recovery on Hard lasts only 0.08 s, so 0.2 s can't mean that state. It counts from the end of his punch, whether it landed, was blocked, dodged or caught. So a quick answer after a dodge counts double too.

Gate 2, Free Play, the boxer you draw, Easy and Expert are as before.

## Switch and numbers

- `Tools > 429 Game > Adventure > Hunt And War > On or Off: Living Room Boxing, Hard's Counter Rule`. Off: Hard as it was in the night.
- `Assets/Resources/Hunt And War.asset` > Box: `hardCounters`, `hardRecoverSeconds` (0.2), `hard` (1.15, his health).
- Code: `PumpkinBoxer.LivingRoom.cs` (`CounterNow`, `RecoveryBegins`, `SpendRecovery`).

## Measured

The real Living Room round on an empty floor. The fighter has two fists that move and hit through physics, sees a punch after about 0.2 s, and then hits, dodges, parries, blocks or does nothing. 20 bouts a row for Hard, 10 for Expert, 2 for Easy. A full bout is 84 s.

| | Punches a second | Average | Middle bout | K.O. in round 1 | Full 84 s | Head hits that count double | First knockdown | Candies |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Hard, before | 3 | 22 s | 22 s | 20 of 20 | 0 | 80% | 6.4 s | 75 |
| **Hard, now** | 3 | **45 s** | 27 s | 12 of 20 | 6 | 42% | 8.0 s | 102 |
| Hard, before | 2 | 43 s | 28 s | 12 of 20 | 3 | 86% | 9.2 s | 98 |
| **Hard, now** | 2 | **78 s** | 84 s | 2 of 20 | 18 | 52% | 11.6 s | 112 |
| Expert, for comparison | 3 | 78 s | 84 s | 1 of 10 | 9 | 29% | 8.9 s | 334 |
| Expert, for comparison | 2 | 84 s | 84 s | 0 of 10 | 10 | 50% | 12.0 s | 277 |
| Easy, for comparison | 3 | 13 s | 13 s | 2 of 2 | 0 | 75% | 2.6 s | 28 |

- **The goal was 40 to 60 s.** The fast fighter is there on average, the slower one is over it.
- **Hard is now all or nothing, like Expert:** a K.O. after about 25 s, or the whole 84 s. Few bouts end in between.
- **It costs more health:** he lands about twice as many punches as before (9 instead of 4, and 22 instead of 11).
- **Candies** go up by about a third for the fast fighter. The formula is unchanged.
- Last night's bot was another one, so its times (21 s on Hard, 58 s on Expert) can't be compared with this table directly.

Also tried, 10 bouts each: his health at x1.00 gives 38 s and 37 s. A window of 0.5 s changes little (42 s and 78 s). Both together: 22 s and 52 s.

**Checked in every bout:** the round takes the rule from the settings, and each head hit was judged a second time from outside. They agreed on all of about 3,400 head hits but one, which landed exactly on the 0.2 s limit (rounding, no effect in the game).

**Not tested:** real arms, how tiring it is, and the health it costs (the test had no health bar).

## If it is too long in the headset

Set `hard` from 1.15 to 1.00 first.

Test script and all bouts (outside the project): `C:/Users/Admin/Documents/429R_claude_backups/2026-12-28/hard_boxing/`.
