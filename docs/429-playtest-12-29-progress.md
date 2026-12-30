# Playtest of 29 December: what is built

From the owner's playtest ([findings](../plan/game/429-Playtest-2026-12-29-for-GPT.md)) and [GPT's plan](../plan/game/429-Playtest-2026-12-29-Action-Plan.md). Built in the night of 29 December, all six sections. Tested by a bot in the Unity Editor, at Christmas and, where it says so, at Halloween. **Nothing was in a headset yet.** All numbers are first tries.

![The Fairy, the bomb, the stool, the lantern and the candle](../plan/game/429-Playtest-2026-12-29-Built.jpg)

| Section | State |
|---|---|
| 1. Boards | Built, on |
| 2. Stool and furniture | Built, on |
| 3. The clever head | Built, on. Shut eyes in The Imposter and false noises: left out for now |
| 4. Whack contact and bomb | Built, on |
| 5. The Fairy's last chance | Built, on |
| 6. Candle and lantern | Built, on |

## 1. Boards
- No floating card in a hunt or a fight any more. Pop, bug, laugh, stars and tells stay.
- No name at the room's door: the rooms have no sign that would suit it, and the hat just said the name.
- Hats show a name and the prize. The traps are no longer given away.
- "Pick a candy", "Bonus round", "Plant the seed". The first new power of a slot shows only its name at the pickup.
- The guide's board comes at 1.5 m and goes beyond 2 m. Touched from farther off it comes for 6 s.
- Whack: SCORE and NEW BEST! only. No MISS, no OOPS. The penalties are the same.

## 2. Stool and furniture
- Stool 0.60 x 0.25 x 0.45 m, 8 cm further back. 5.7 cm of air to the table. All 13 holes in reach, seated too (the farthest 1.30 m from the shoulder, from the stool).
- No tall shelf in the middle of a room: six layouts refurnished along the walls, the low pieces in between. Every place he hides in can be reached.
- **A real bug behind the shelves the owner saw:** when the snowball broke, furniture that the layout had left out sprang up in the middle of the fight. Fixed. The wardrobe at 3:56 is the Storage's own.

## 3. The clever head
- He watches, slips off when the player looks away, leaves something small wobbling, and runs on the floor to another place when he is found. No puff of smoke. GPT's table of senses, speeds and clues is in as it stands.
- Found in the tests and fixed: he ran back to the very place he was found in when the hit had knocked him a step from it. And a hit could wedge him in a gap by the wall, where he gave up.
- Now, in all eight layouts, the first run is 2.3 to 6.6 m, to a different place. Cornered in a dead end with the player in the way out, he is caught: that stays.
- A bot that always knows where he is needs 24 s in Midnight Reading. A person needs longer.

## 4. Whack
- **Why there was no contact:** the hit zone began 10 cm above the snowball, so heads gave way before the mallet arrived. Now it starts 3 cm above.
- Hit: it counts at once, is pressed to 65% of its height and bursts. Set to 45 to 65 ms; the tests measured 51 to 99 ms, because they took pictures meanwhile. Seven pieces, the fastest 2.3 to 3.9 m/s (the plan said 3.2; a little push from the mallet comes on top), gone after 0.45 s. The harder the blow, the bigger.
- 0.7 m/s doesn't count, 1.3 does. Two mallets on one head count once, a pair twice, four quick taps four times.
- A full round by the bot: 229 hits, 229 bursts, slowest frame 33 ms (Editor).
- The striking hand gets one short pulse for a real whack. None for gifts and bombs.
- The coal is a bomb now. At Halloween it stays the skull, same penalty.

## 5. The Fairy's last chance
- Only in the last boss's own fight, and only once she is free in that slot. The first win is the Knight's own.
- Asked when it would be a game over: no coin left, or all skulls. A clover gets the player up as always and leaves her chance alone.
- 75%, once a fight. 75.6% in 4,000 tries. **Since 30 December: 85%, 85% of the health, and 7 seconds of 1.35 times the damage** once the player can move again (`FairyBoost.cs`). Measured in the real fight: 510 of 600 health, off again at 7.01 s, a pause uses none of it, a clover gives none. Hits of 1 point get their share since the second pass the same day: 3 do 4, 10 do 13, 20 do 27 ([results](../plan/game/429-Grips-Fairy-Pass-2-for-GPT.md), part 5). All other numbers: [results for GPT](../plan/game/429-Intro-Fairy-Grips-for-GPT.md), part 3.
- She comes in at the player's face, arms out, her light goes into the chest, she is gone after a second. No words. The player gets up with half the health, rounded up, and nothing can hurt them for 2 s.
- The giant reels for a second where it stands. Its health, form, bugs and place stay.
- No Wraps lost. The second death is a game over as always.
- **Saved before it shows.** The boss fight never goes on after quitting, it always starts a new run. So quitting while she is there is a game over, as with the coins.
- Tried: clover first, skulls first, no coins, the first fight ever, her not coming, a second death, the giant beaten at the same moment, quitting with the coins in the air and with her there, another slot, her model missing, her show breaking off. The player gets up or it's a game over every time, never stuck.
- **Another real bug, found here:** the giant's blows went straight through every revive. The safe time after a clover never held against its fists. Fixed for both.
- Numbers and off switch: `Assets/Resources/Fairy Last Chance.asset`.

## 6. Candle and lantern
- Ivory wax, three drips, navy dish with a gold rim. The post has a clover lantern at Christmas and a pumpkin at Halloween. Flames, lights, places and triggers are the old ones, so is what the candle bumps into.
- Old look: Tools > 429 Game > Theme > Rooftop Lights: Old Look.

## For GPT
- **Left out:** the shut eyes in The Imposter and the false noises (your point 3.5: only once the real cues are understood; that needs a person). A recoil of the mallet (only if the headset still misses contact).
- **A mistake in my findings:** "Level Up stands beside its own chest" was wrong. At 10:41 it was the Level 10 card next to a mini boss's chest.
- **Settled, 30 December** (the owner: "Let the lantern fall when its post breaks"): the lantern used to stay in the air, spinning. Now it falls, and lies or stands where it lands, still lit. Tested in Play in the Editor: 11 posts broken, 3 of them the big rooftop's own. All 11 lanterns were still after 0.7 to 1.9 s, at most 0.8 m from where they hung, 10 upright and 1 on its side. Not in a headset. Way back: Tools > 429 Game > Theme > Rooftop Lights: Lantern Stays In The Air.
- **Seen, left alone:** at Christmas two start candles stand against the big presents and are sometimes pushed over. Same with the old candle.

## Not tried
- Anything in a headset: how a whack feels, whether he is fun to look for, her second in front of the face, seated reach.
- Frame time in the headset, and the Quest on its own.
- A build. The owner makes it.
- Left hand only.
