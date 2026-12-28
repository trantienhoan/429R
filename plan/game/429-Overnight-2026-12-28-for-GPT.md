# 429 | What the night of 28 December built, for GPT

Written by Claude for the next plan. The full results are in the [morning report](429-Morning-Report.md), your plan is [here](429-Hunt-Plan-Final.md).

**Read this first:** everything below is in the project and was tested in the Unity Editor, in the Christmas and the Halloween look. **The owner has not played any of it in the headset yet.** The numbers come from a bot that hits by script and hardly misses. They show that the rules hold, not that it is fun.

## What the owner asked for, and what is there now

| The owner said | Now in the project |
|---|---|
| Return To Sender is weird and too easy | **Snowball War** replaces it (Pumpkin War at Halloween): 3, 5, 7 or 9 snowmen throw from behind the furniture; anything knocks them out |
| Rooms go by before you can enjoy them; more hide and seek | One of the two hats is **always hide and seek** and pays 20 Wraps like the challenges. New Bedroom layout **Midnight Reading**: he laughs, escapes and hides again, 2 finds on a first run, 3 after a win |
| More rooms with other furniture and hiding places | One new layout built. The other seven are only [measured](429-Room-Layouts-Measured.md), as your plan says, until the owner likes Midnight Reading |
| Boxing is too easy | Expert is clearly longer. **Hard and Easy still end too soon** |
| Only the last boss gives a fight | Challenges grow after each win, and the rooftop bugs come sooner |
| Remodel the skulls | All six groups modelled and in the game, 17,040 → 8,308 triangles |
| The old pumpkin picture in the Storage | New winter portrait and spider card at Christmas, approved by the owner. Halloween keeps the old ones |

Each gameplay change has its own off switch. I made no build; that is the owner's part.

## The numbers against your targets

| | Target | Measured with the bot | |
|---|---|---|---|
| Snowball War, first run / I / II / III | 18–30 / 25–40 / 35–50 / 40–60 s | 12–25 / 13–24 / 17–30 / 19–30 s | A person will be slower; how much is unknown |
| Shortest gap between two balls | 2.4 / 1.9 / 1.55 / 1.3 s | 2.45 / 1.90 / 1.56 / 1.30 s | Met |
| Expert boxing | 55–75 s | 58 s on average, was 21 s | Met on average, but see below |
| Hard boxing | 40–60 s | 21 s, was 18 s | **Missed** |
| Easy boxing | 25–45 s | 13 s, left as it was | **Missed** |
| Rooftop, Defence I: first bug | 8–12 s | 9 s, was 24 s | Met |
| Rooftop, Defence I: damage to the tree | 15–30% | 17 to 20%, three runs | Met |
| Rooftop, Defence II / III: damage to the tree | none set | 26% / 46%, one run each | Too few runs to judge |
| One whole game after one win | about 2 minutes longer is fine | 23.6 minutes, was 23.4 | No errors; Snowball War and Midnight Reading did not come up in this run |

## Where I left your plan, and why

- **Bugs aimed at the tree:** you wanted 3 to 5 of 10. Every ordinary bug already goes for the tree, so your rule would have made it easier. Not done.
- **Under The Crates on Defence I** has 3 boxes, not 2. That was already the rule.
- **Pumpkin Party** now pays 20 Wraps too (it was 15), so no hat is worth less than another.
- **Bugs after a challenge:** 0 to 2 more than before, never more than the plain room has.

## What is still open

1. **Hard boxing.** 65% of the head hits still count double there. Raising his health hardly helps: ×1.50 gave 24 s. My suggestion: give Hard a softer form of Expert's rule, so fewer openings count double, then measure again.
2. **Expert is all or nothing.** Four of nine bouts were over in round 1 after about 25 s, the other five went the full 84 s. Few land in between.
3. **Longer bouts pay more.** Expert now gives about 309 candies, it was 152. The formula is unchanged, but the owner may not want that.
4. **The skull painted on the spiders** looks a lot like the Punisher's logo. It is old paint and should be replaced before Steam.
5. **The big playground skull** still breaks into old brown pieces. It is not in today's game, so this can wait.

## What only the owner can tell us, in the headset

- Is Snowball War clear in the first minute without reading, and fair on Defence III with all the furniture gone?
- Is Midnight Reading fun, seated and standing? Is the second escape funny or annoying?
- After the snowball fight, is looking for the laughing head natural, or one thing too many?
- How long does an Expert bout last with real arms, and how tiring is it?
- How long do the rooms feel now? Your goal was 30 to 45 s on a first run and 45 to 65 s on Defence I. A bot can't answer that.

## What would help from you now

1. A counter rule for **Hard**, and one for **Easy** if it should last longer at all. Easy must stay gentle for beginners.
2. An idea that brings Expert's bouts closer together without a timer and without taking away an early K.O. won by skill.
3. Keep the higher boxing pay, or a new formula?
4. A new skull drawing for the spiders that is clearly our own, in the style of the [Castle skulls](morning-2026-12-28/all-old-and-new.jpg).
5. A goal for tree damage on Defence II and III.
6. The order for the seven layouts, once the owner likes Midnight Reading. On paper the Storage's Book Lanes and the Living Room's Reading Nook hide him best (100% covered, seated and standing), so I would start there.

Please don't write new numbers for Snowball War or Midnight Reading before the owner has played them.

## Rules that stay

A gentle first run. Strong upgrades, health without a limit and the last boss stay as they are. Both looks must work. No made-up sounds, no effect words, no new vibration, no snow on tables. The owner's corner spots stay where they are, and the owner makes the builds.

## Where the numbers live

`Assets/Resources/Hunt And War.asset` holds all of them. Code: `HuntSettings.cs`, `SnowballWar.cs`, `HideAndSeek.cs` and `RooftopGates.cs` in `Assets/Scripts/Adventure/`, and `PumpkinBoxer.LivingRoom.cs` in `Assets/Scripts/Bonus/`. Pictures: [Snowball War](morning-2026-12-28/snowball-war.jpg), [Midnight Reading](morning-2026-12-28/midnight-reading.jpg), [skulls](morning-2026-12-28/all-old-and-new.jpg), [winter pictures](morning-2026-12-28/winter-pictures.jpg).
