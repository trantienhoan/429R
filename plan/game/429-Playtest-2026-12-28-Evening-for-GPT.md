# 429 | Evening playtest of 28 December 2026, for GPT

Written by Claude on 2026-12-28 from the owner's recording (37 minutes, their own build, PC VR, Christmas look, Defence I), the owner's notes, the linked video and the project files. Times are times in the recording. Causes come from reading the code and the prefabs. Nothing was test-run for this report.

**Nothing has been changed yet.** The plan comes first, then the fixes.

## What the owner said

> "in the room, the snowball head should not hide so obvious place like in middle of a stacks of boxes and there is only 1 stack of boxes in the middle of the room, at least place more stack of boxes in some corners, don't leave any places/corner empty, get them more barrels, boxes, also, empty paper boxes and them empty bottles are using old texture, check them out and give them new texture fit with the current style. When Player get teleported to the new room, the green path should be gone by then, don't let player see the green path when they get to the new room, that looks too fake. And it seems the armor piece after pick up does not stay with the knight, I want them to be permarnance items. The broken candy's prefab is using old texture also, help me fix that too. Oh and when the mini boss comes back, when it use call for minion skill, don't summon more minions, that skill should only work 1 time a room. All the room games should use more space of the room, like the whack snowball head on barrels, them barrels place too close to each other, make the game too easy. The place the jenga game is too short also, when the place room is so so big, we only 1 small space of that room. Whack a snowman game need to re-build to board, the whack place, so everything fit with the new stool texture. Help me re-design or create a new concept for it, the light not only cover the board, it spill to both sides also, help me fix it too."

> "The bow grabbing attach place should feel like we are really holding lower part the bow and the arrow should be longer and shoot from the middle of the bow. [video link] check this link, this is how I want the throwing hammer game be like."

## The 12 points

| # | Point | Cause | Size of the fix |
|---|---|---|---|
| 1 | Snowball head hides in the one obvious pile | Box Mountain builds one pile in the middle | Medium |
| 2 | Paper boxes and bottles look old | They still use the first furniture textures | Medium, art |
| 3 | Green path seen in the new room | It starts to fade only after the player has landed | Small |
| 4 | Armor doesn't stay | It is made for one run only | Large, a plan exists |
| 5 | Broken candy looks old | One old brown crumb serves all six candies | Small, art |
| 6 | Mini boss calls minions again | The one that comes back is a new copy that forgot it had called | Small |
| 7 | Room games use too little room | Everything is placed round the player's hands | Medium |
| 8 | Jenga bridge too short | 1.8 m long in an 11 m room | Medium |
| 9 | Whack-a-Snowman table and board look old | Old wood and metal textures beside the new stool | Medium, art |
| 10 | Its lights spill to both sides | The light string goes round the posts too, not only the board | Small |
| 11 | Bow: hold, arrow length, middle | Hand and arrow are 25 cm apart, the arrow is 83 cm | Small, needs the headset |
| 12 | Hammer game like the video | See the brief below | Large |

## Rooms

### 1. Hiding places

Pictures: [the pile, the empty corner, he waits in the open](playtest-2026-12-28-evening/1-hiding-places.jpg)

- **2:26 to 2:36, Storage, Box Mountain.** 13 paper boxes in one pile near the middle, with him inside. The first swing, at 2:36, blew the pile apart. The corners are bare.
- **Cause:** `BoxMountain` in `Assets/Scripts/Adventure/EncountersHouse.cs` always builds the one pile with him in it, and ends when 60% of the boxes are gone. There is nothing to search.
- **Idea:** five or six stacks of boxes and barrels: one in each free corner, one or two along the walls. He is in one of them, drawn each time, never the nearest. He laughs now and then as the only clue. A wrong stack gives a candy or a bug. When the room is half searched he may hop to another stack once.
- **All rooms:** fill empty corners with boxes, barrels and crates. Keep the owner's own corner hiding spots where they are, 1.2 m gaps to walk through, and nothing within 0.95 m of the player.
- **Seven more hide-and-seek rooms are already built and switched off:** Book Lanes, Moving Day, Pillow Fort, Dinner Party, The Reading Nook, Twin Forts and Crooked Castle. At his first hiding place he is 80 to 100% covered ([numbers](../../docs/429-review-rest-progress.md)). They answer much of this point.

### 7 and 8. The room games

Pictures: [Barrel Ambush and the bridge](playtest-2026-12-28-evening/3-games-too-close.jpg)

Rooms are 7.8 m wide (Storage, Bedroom), 9 m (Living Room) and 11 m (Playroom).

| Game | Room | Where things stand now | Idea |
|---|---|---|---|
| Barrel Surprise | Storage | 5 barrels, 1.35 m from the player | 7 to 8 barrels, 1.5 to 3 m away, all round |
| Barrel Ambush | Living Room | 6 barrels, 1.35 m away, 0.9 m from one to the next. Over in about 18 s | 9 to 10 barrels, 1.5 to 3.5 m away, all round, at least 1.6 m apart |
| Build It Back | Playroom | A 1.8 m bridge, 1 m in front of the player. Over in about 16 s | A 5 to 6 m bridge across the room, blocks spread over the floor, 4 to 5 gaps, him at the far end |
| Toy Fortress | Playroom | One fort about 1.5 m wide | Two or three towers |
| Paint Panic | Playroom | Slimes float 0.7 to 0.95 m away | Bring some from further off, with paint to throw |
| Take Cover | Bedroom | 0.8 m in front of the player | Two or three places to guard, one after the other |
| Under The Crates | Storage | 1 to 1.6 m away | Crates in the corners too |

- **Barrels:** a head stays up 2.2 seconds and two are up at once. With barrels further apart the player has to walk, so the head should stay up a little longer on a first run. A seated player needs a way too: heads can also be hit with thrown things.
- **Numbers:** `barrelDistance`, `pieces`, `goalCount` in `Assets/Resources/Adventure Settings.asset`; `spanLength` in `Assets/Resources/Protect The Green.asset`; `gaps` in `Assets/Resources/Hunt And War.asset`. The barrels' arc and the number of bridge parts are in the code.

### 3. The green path after arriving

Pictures: [six arrivals](playtest-2026-12-28-evening/2-green-path-after-arrival.jpg)

- **2:11, 10:27, 19:53, 26:50:** after the green flash the player sees the green tube, a green glow on the floor and a ball of light in the new room, for 2 to 3 seconds. At 16:18 only the tube.
- **Cause:** `Teleport()` in `Assets/Scripts/Story/GreenPathRun.cs`. While the view is out, it moves the player. Only then do the path and the hallway start a 0.6 s fade, but the view is back after 0.24 s. The sparkles and their light last longer still.
- **Idea:** take the path, hallway, clouds, sparkles and lights away while the view is out, before it comes back.
- **The tube:** it travels with the player on purpose (owner, 27 November) and stays about 1.2 s after landing. Suggestion: end it inside the flash too.

### 6. The mini boss that comes back

- **3:36** the big spider died and came back. **Around 4:22 to 4:30** it had a new crowd of small spiders, and the player's health went from 189 to 121.
- **Cause:** in `Assets/Scripts/Enemies/SpiderBrain.cs` each mini boss may call once (`called`). The one that comes back is a new copy, so it starts at "not called yet".
- **Idea:** one call for each room, remembered by the room. The called minions keep attacking as they do now.

## Things that look old

### 2 and 5. Boxes, bottles, broken candy

Pictures: [old and new side by side](playtest-2026-12-28-evening/1b-old-looks.jpg)

| Thing | Prefabs | Look now |
|---|---|---|
| Paper boxes, candy box | `Paper_Box_0` to `_5`, `Candy_Box` and their broken pieces | `Bedroom_Set_1_Mat` |
| Bottles 1 to 3 | `Empty_Bottle_1` to `_3` and their broken pieces | `Bedroom_Set_1_Mat` |
| Bottles 4 and 5 | `Empty_Bottle_4`, `_5` and their broken pieces | `Bedroom_Set_2_Mat` |
| Broken candy | `Candy_Drop`, one for all six candies | `Bedroom_Set_2_Mat` |

- **New style:** the castle barrel, the castle furniture and the new stool. Flat clean faces, warm oak, slate-blue bands, gold edges.
- **Boxes:** warm cardboard with a clean fold and tape. Two or three with a ribbon or a clover stamp. Same size and same solid shape, so the piles still stack.
- **Bottles:** faceted glass in emerald, amber and deep blue, with a cork and a small gold label.
- **Broken candy:** wrapper halves and candy bits in the colour of the candy that broke. The candies themselves stay as they are.
- **Trap:** a material with "Wood" in its name makes the game drop wooden weapons. Don't name these that way.

## Whack-a-Snowman

Pictures: [the machine now](playtest-2026-12-28-evening/4-whack-a-snowman.jpg)

### 9. Why it doesn't match

The stool is new: oak top, gold edge, green body, slate foot. The table and the board still use the old dark wood floor texture and the old metal texture, with 13 black holes. The mallets match the stool already.

**Concept A, "The Snowman's Workbench" (suggested).** The same game with a new body.

- **Table:** the same fan shape and the same 13 holes in the same places, so scores and records stay fair. Oak top, slate-blue rim with gold studs like the castle barrels, green front panels like the stool.
- **Holes:** a thin gold ring round each, dark green inside instead of black, so white heads stand out.
- **Board:** an oak panel in a slate frame with a gold edge. Two solid slate posts that grow out of the table instead of thin black poles.
- **Colours of the stool:** slate `#233345`, gold `#DE983A` / `#FFD060`, green `#087358`, oak `#653920` / `#D58A43` / `#EBA455`.
- **One finish** for table, board and stool. No snow on the table top.

**Concept B, "Snowman Chimneys".** A half ring of small brick chimneys with gold caps at two heights, heads popping out of them. It uses more room and looks more special. But it is a new game: new balance and a new record list. Better as a later step.

Both must also work at Halloween, with the pumpkin heads.

### 10. The lights

- **Cause:** the board's model has its two posts in it. The light string was laid round the whole model, from the floor to the top. The board itself only starts at 1.10 m, so 1.10 m of lights hangs in the air beside each post.
- **Also:** each bulb's glow is 13 cm wide and sits 5 cm inside the edge, so it spills a little over the edge.
- **Idea:** run the string round the board only, from 1.10 m up, 7 cm inside the edge. It is made in `BoardBulbs` in `Assets/Scripts/Themes/Editor/ThemeWhackChristmasMenu.cs`.

## Bow and hammer

### 11. The bow

Pictures: [side view, now and idea](playtest-2026-12-28-evening/5-bow-now-and-idea.jpg) · [in the game](playtest-2026-12-28-evening/6-hammers-and-bow.jpg)

| | Now | Idea |
|---|---|---|
| Hand | 14 cm under the middle | 20 to 27 cm under the middle, on the green lower limb |
| Arrow leaves at | 11 cm over the middle | The middle, through the green gem |
| Arrow length | 83 cm, and only 55% of that before drawing | About 112 cm, and at least 80% before drawing |
| In front of the bow, fully drawn | 10 cm | 38 cm |

- In the recording the drawn arrow is hardly visible: a small glow at the gem, behind the hand.
- The gem can light up as the arrow of light passes through it.
- Aim runs from the string hand through the arrow's place on the bow. Moving both changes the feel, so old and new must be compared in the headset.
- The same bow is used in Archery and in The Last Tower. Both must be checked. Prefabs: `Magic_Bow`, `Light_Arrow` in `Assets/Prefabs/Weapon/`.

### 12. The hammer game

**The video, from 2:21, in my own words.** Take the rhythm and the feeling, not the character, the hammer's design or the pictures.

1. A hammer slams into the wall. It breaks up into light at once and leaves only the crack and flying bits.
2. The thrower throws left, right, left, right, about four a second. A new hammer is in the hand the moment the last one leaves it. No reaching, no waiting.
3. The hits land in a row right behind someone running. Each hit is a flash and a puff, until a line of puffs stands along the wall.
4. At the end a hammer grows huge in the hand in a tenth of a second, and comes down.

**The game now** (34:24 to 35:24, 540 points, 37 of 64 throws hit). It has two free hands, a see-through hammer at each empty hand and endless hammers already. What is different:

| | Now | Like the video |
|---|---|---|
| Next hammer | A new squeeze of the grip for each one | Stays with the hand: throw, and the next is there |
| After a hit | It bounces off and lies in the snow for 7 s | It breaks up into light at once |
| Hit | A puff | A flash, bits of what was hit, a mark that fades |
| Throw | Up to 16 m/s | Faster and straighter, with a short light trail |
| Targets | Slimes pop up one by one | Runs of targets that cross the field, so hits land in a row |
| Finisher | None | A row of hits charges a giant hammer |

**Ideas**

- **Rhythm:** left, right, left without a miss builds the row. The same hand twice keeps it, a miss ends it.
- **Next hammer:** holding the grip and swinging throws by itself at the fastest point. Let go and squeeze still works as now. Which of the two feels better is a headset question.
- **Runs:** a slime on a sled crosses the field with five to eight targets behind it, to be hit along the way.
- **Giant hammer:** 12 hits in a row and the next hammer grows to about four times its size. It smashes a whole lane of presents or the ice wall. One swing, then it is gone.
- **Speed limit:** four throws a second is for the eye. Two to three a second is a hard workout for an arm. Aim for that, over 60 seconds.
- **Records:** old scores (now 540) can't be compared with the new game, so it needs its own record list.
- **One change of an earlier wish:** on 26 December the owner asked for thrown hammers to fall and lie for 7 seconds. Suggestion: hits break up into light, misses still fall and lie.

Files: `Assets/Scripts/Adventure/RangeHammers.cs`, `WinterGames.cs`, `Assets/Resources/Winter Range Settings.asset`.

## 4. Permanent armor

- **Cause:** armor was designed for one run. `NewRun()` in `Assets/Scripts/Combat/KnightArmor.cs` clears it after a game over, after a win and when a save was left in the boss fight. No armor was seen being picked up in this recording, so this comes from the code.
- **A full plan already exists and isn't built:** [Permanent Knight armor](429-Permanent-Armor.md). Each piece belongs to the save slot for good, shows on the Knight, never drops twice, and its protection refills at every new adventure. Better chances to find one, and a sure one after ten rooms without.
- **What the owner should know:** pieces get a little weaker because they stay for good. Armor 15 / 25 / 15 / 15 becomes 10 / 20 / 10 / 10. Bonus points 2 each become 1, only the boots keep 2.
- This ends the older rule that the pause menu's Knight wears only armor found in this run. Saves are touched, so it should be built and tested on its own.

## Suggested order

1. **Small and clear:** the green path (3), the minion call (6), the lights (10), the broken candy (5).
2. **Rooms:** Box Mountain and the corners (1), the seven rooms, barrels and bridge (7, 8).
3. **Permanent armor (4),** alone.
4. **Looks:** boxes and bottles (2), the Whack table and board (9).
5. **Bow (11),** then the **hammer game (12)**, each with a way back to the old one for the headset comparison.

## Questions for the owner

1. **Armor:** is it fine that each piece is a little weaker, because it stays for good?
2. **The seven finished rooms:** switch them on now?
3. **Minions:** one call for the whole room, also if two mini bosses are in it?
4. **Arrival:** should the green tube also be gone when you land?
5. **Whack-a-Snowman:** Concept A, B, or A now and B later?
6. **Hammers:** hits break up into light, misses still lie in the snow?

## Rules that stay

- Gentle for first-timers. Strong upgrades, unlimited health and the last boss stay as they are.
- Christmas is live, and Halloween must keep working.
- No made-up sounds, only clips the game has. No effect words. No new vibration, only when dealing damage.
- No snow on tables. The candies, the owner's slimes and the owner's corner hiding spots stay as they are.
- Reuse the shared smoke. Keep an eye on the frame rate when rooms get fuller.
- The owner makes the builds and does the headset tests.
