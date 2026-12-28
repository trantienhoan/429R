> Reference copy • [Open current project source](../../docs/429-playtest-checklist.md). If the files differ, use the current source.

# 429 | Playtest checklist (PC VR)

25 December 2026. Nothing below has been in a headset yet.

**Start.** Connect the headset, then double-click `Playtest.bat` in `Builds/429_PCVR_2026-12-25_2` (the one with the new Christmas look; the folder without `_2` is the older one).
- SteamVR (or Steam Link) with the headset has to run first: the game looks for it when it starts.
- Nobody has started this build yet. If anything breaks at the start, tell me first.
- **Slot 1:** the Adventure is won once, the Fairy is free, and you carry three Boss Seeds: one for each gate's tree. Use it for parts 1 to 6.
- **Slot 2:** empty. Use it for part 7, a whole new Adventure.
- These saves are apart from your own game. To begin again, delete the folder `_playtest` in `%USERPROFILE%/AppData/LocalLow/MeLikePie/Four Twenty Knight - 429/Saves`.

About 80 minutes in all; every part stands alone. Write only what is wrong or no fun. One word is enough: "far", "slow", "boring", "sick".

## 1. The start rooftop (5 min)
- [ ] The three pine trees: can you read the plaques? Pay one with a Boss Seed: is it clear how, and nice to see?
- [ ] Do you see which gates are open and which are still shut?
- [ ] The Back Road's sign and running Knight: do you see them without looking for them?
- [ ] A gate's board: two games and BACK. Can you read it and pick with the ray and with a finger, standing and seated?

## 2. Gate 1: the snow range (8 min)
- [ ] Archery: do the bow and the arrows go where you aim? Are the far targets fair?
- [ ] Infinity Hammer: does it fly as you throw it, and come back into the hand?
- [ ] **Throwing:** does your arm get tired before the round is over?
- [ ] The three marks (3, 7, 11): too easy, right, too hard?

## 3. Gate 2: boxing (15 min)
- [ ] **Boxing Arena:** six fighters, then the Champion three times. Does each one feel different?
- [ ] The Champion's three rounds: hard but fair? Is 120 health with 30 back after each fighter enough?
- [ ] **Fight Club,** 3 minutes: is it fun to the end, or too long? Do you get tired, and in a good way?
- [ ] Easy, Hard and Expert: is each step right? (Hard and Expert were never tried by hand.)
- [ ] The score board above the ring: easy to see, never in the way?

## 4. Gate 3: snow and balls (12 min)
- [ ] **Ball Valley, Peaceful:** calm? Does the ball roll the way you push it?
- [ ] **Ball Valley, Battle:** do you know what to do without being told?
- [ ] **Snow Bowling:** is the ball good in the hand? A straight throw should knock down about five of six: too easy, right, too hard?
- [ ] One, two, then three lanes: is the step to three too big?
- [ ] LANES button and ball stand: in reach, also seated?

## 5. The Back Road (8 min)
- [ ] The gold line starts the run. Did you see that by yourself?
- [ ] **Comfort:** any sickness while the road moves? After how long?
- [ ] The small board by the heart: can you read it while running?
- [ ] The giant's catch: funny, or a fright?
- [ ] RETRY and HOME: do you face the right way afterwards?

## 6. Clover Coins (2 min)
- [ ] After each game: is it clear how many you got and what for?
- [ ] Do you ever mix them up with Candy Wraps, seeds or the revive coins?

## 7. The Adventure, from the start to the ending (25 min)
- [ ] It still starts, goes on from room to room and ends as before.
- [ ] Hands: do you see the gold seam before Hot Hands? Do the rim and the crack stay out of the way? Guard, standing and seated.
- [ ] Hot Hands at 5 hits in 3.5 seconds: too often red?
- [ ] Storage and Bedroom spiders: is the helper funny, are the hops fair?
- [ ] Living Room bees: do you see the dive coming from the side? Is it too near your face?
- [ ] Bedroom, Living Room and Playroom: too hard now? A bot that never dodges was hurt about one and a half times as fast as before the new roaches, spiders and bees.
- [ ] Living Room and Playroom roaches: does the dash make you turn too much? Is Play Dead funny or in the way? Do bare fists feel too slow?
- [ ] The laughing snowball: can you find it on a wardrobe or behind the boxes? Does it come back when you throw it away?
- [ ] After a room: is the chest in reach, also seated? Can you read the receipt?
- [ ] Hats: size, colour, picking one up by the brim and the tip.
- [ ] Candies: size in the hand, and can you read the sign?
- [ ] Choice boards: can you read them, standing and seated?
- [ ] Bosses: they stop for a short moment when stunned, then can't be stunned again for some seconds. Fair?
- [ ] After a game over: "7 Wraps lost, 8 kept" under the HEE HEE. Clear?

## 8. The new Christmas look (while you play part 7)
- [ ] Faces on snowballs, snow pumpkins, slimes and bugs: clear from two metres, and do they fit?
- [ ] The snowman boss: face, crown and body from near by. Does anything come apart when it jumps or spins?
- [ ] Rooftop gates (towers, shield, lanterns): break the metal part by hand. Does it fall well?
- [ ] New walls in the storage room, bedroom and living room: too dark, too pale, any seam or flicker?
- [ ] Break a bedroom door by hand: do the pieces match the new wood?
- [ ] Frying pan, magic bow and light arrow: size in the hand.
- [ ] Bowling roads and the boxing ring wear the new stone too: does it look right there?
- [ ] The crowd round the boxing ring is still orange pumpkins at Christmas: keep, or snowballs?

## 9. Fun, last
- [ ] Which game do you want to play again right now?
- [ ] Which one would you skip?
- [ ] Which was too easy, which too hard?

## What nobody has tried yet
A bot has played every game in the Unity Editor. It can't say:
- how a throw, a punch or the hammer **feels**, and whether you get tired;
- whether anything makes you **sick**, above all the Back Road;
- how **hard** the levels are for a person, and whether the coins are fair for the time they take (10 tries a level would show it; this build writes a line for every game to `Playtest/Clover_Coins.csv` next to the `Saves` folder);
- **left hand** only, and **seated**: reach of the bell, the ball stand, the boards and the bow;
- the **frame time** in the headset;
- anything in the **build** after the health warning (the games were played in the Unity Editor);
- the whole look of **Halloween** (the build is Christmas);
- the headset taken off or its battery out in the middle of a game (pausing and leaving were tried, and lose nothing).
