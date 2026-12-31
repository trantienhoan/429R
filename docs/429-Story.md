# 429 story reference

The one maintained story note for "Four Twenty Knight - 429". Last checked: 2026-12-24, by reading the source, the settings and the saved scene. Nothing was run in Play mode for it, so event order still needs a play-through where marked **(check in Play)**.

**The premise.** You are the Knight. You protect the Green of the World. The Green Fairy keeps its power, and forces from the world below want to steal it. This Christmas, evil snowmen summon bug minions. Follow the Fairy's light, recover the Green Seed piece by piece and fight to free her. When you fall, you come back. Once she is free she stays free, but evil has no holiday: it keeps coming for the Green power, so the Knight fights on.

**How to use this note**
- Part 1 is canon: only the owner's own words or decisions go there, each with a date.
- Part 2 is what the game does now. A model name, a code comment or an old plan never makes something canon.
- Part 3 holds conflicts and open questions. Part 4 holds ideas nobody has approved. Don't write either into the game as fact.
- Change the story in the game and this note in the same piece of work, and add a line to part 5.

**Seven quick answers**

| Question | Answer | Status |
|---|---|---|
| Who protects the Green? | The Knight, who is the player | Canon |
| Who keeps its power? | The Green Fairy | Canon |
| Why do the villains want it? | To gain power. The evil pumpkin grows bigger and stronger on it | Canon (2026-11-25) |
| What changes after a death? | A clover coin gets you up on the spot. All skulls, or no coin left, starts a new run from the opening rooftop, and the slot remembers you met the Fairy | In the game |
| What changes after a victory? | The Fairy stays free for good. She waits at the start and offers a choice of paths | Canon (2026-12-24), in the game |
| Why fight again after a victory? | Evil has no holiday. It keeps coming for the Green power, and the Knight must hold it off | Canon (2026-12-24) |
| Why does the Fairy leave before the chest lands? | So the chest doesn't fall on her head | Canon (2026-11-30) |

---

## 1. Owner-confirmed story

### The core (2026-12-24, handed over by Codex at the owner's request)
- The Knight protects the Green of the World.
- The Green Fairy keeps its power.
- Forces from the world below seek to steal it.
- At Christmas, evil snowmen summon bug minions.

### The why (owner, 2026-11-25)
- We fight "because it feels right, protecting the helpless, fighting off the evil."
- The evil pumpkin **kidnapped the Green Fairy** to keep her Green Power for itself. With it, the pumpkin keeps getting bigger and stronger.
- Its growing power turns the house's bugs part pumpkin.
- Every room is a lair of the evil pumpkins.
- A small laughing pumpkin holds a small piece of the Green Seed. It is mostly harmless. It runs and hides until it has absorbed the piece, then becomes a giant pumpkin monster.
- When it breaks, that room's mini boss pops out and flees, and the fight begins.

### The Knight's journey (owner, 2026-11-23, shortened)
The Knight hears a distress voice in the dark and finds a tiny, weak girl with a green light in a prison-like place. A big laughing pumpkin drops from the sky on her, and she is gone. The Knight follows the laugh from room to room, breaks it, fights the bugs it called and collects glowing seed pieces. On the rooftop the pieces join, dive into the dirt and grow into a tree. The tree gives its life for the Knight. The giant falls, the girl thanks the Knight, and it begins again: "I will do it again and again even there is no one there to thank me."

The full text, unedited, is in `Exports/Story/STORY.md`. Keep that file as the owner's original words. Later decisions below replace it where they differ.

### After the first victory (owner, 2026-12-24)
> "no, she stays free, but the evil has no holiday, they will keep coming for the Green power, we still need to prevent them from coming and take the Green power. To prevent that, our Knight must go on and fight them off."

- The first victory frees the Fairy for good. She is not captured again.
- Every later run is a **defence of the Green**, not another rescue. The enemy comes back for the Green power, and the Knight stops it.
- This is why the game starts again after a win.
- **The Fairy's last chance (owner, 2026-12-29; in the game since 2026-12-30):** after the first victory, when the Knight is about to die in the last boss fight, there is a high chance that the Fairy comes and gives them life. She is free, so she comes by her own choice. Once a fight, never in the first one: that victory is the Knight's own. She says nothing, and the game never hints at it. On trial since 2026-12-30: 85%, 85% of the health, and for 7 seconds the Knight hits harder (1.35 times). `docs/429-playtest-12-29-progress.md`, part 5.

### Decisions on how to tell it

| Date | Decision |
|---|---|
| 2026-11-24 | The story is for the main game. The gates are side games for relaxing |
| 2026-11-25 | The start goes three ways, by what the save slot remembers |
| 2026-11-25 | First meeting: the Fairy barely dodges the falling pumpkin by teleporting |
| 2026-11-26 | "I prefer telling story with visual than listening. Hints or easter eggs are better." |
| 2026-11-26 | Claw marks, nests and the growth chart are out. No seed piece on the escaping boss's back |
| 2026-11-27 | The escaping mini boss runs, then vanishes in a black smoke bomb |
| 2026-11-30 | Ending: the Fairy comes in a spiral of green dust, congratulates, teleports away, **then** the chest drops. No words on screen for her |
| 2026-11-30 | "Remove that The Green Protector thing": the end title card is off |
| 2026-12-02 | The green line from the jar to the boss is off |
| 2026-12-22 | The secret early win is kept on purpose |
| 2026-12-23 | A game over goes back to the first stage, never a checkpoint |
| 2026-12-24 | After the first victory the Fairy stays free. Later runs defend the Green |
| 2026-12-24 | Her "Please... find me..." at the seed pieces stops after the first victory |
| 2026-12-24 | A lost room snowball or pumpkin comes back with its health. Getting lost never moves the story on |
| 2026-12-25 | The old gate challenges are retired and not moved anywhere. Each gate has two side games, the Back Road stands alone, and neither leads to the tree or the ending |
| 2026-12-26 | After a victory the last boss learns new moves and does not grow with every win. This replaces the 2026-11-30 rule (bigger and stronger with each win) |
| 2026-12-26 | The Back Road is a secret: "that is for a surprise, for anyone who wandering around and maybe find it." No sign or candy trail at its entrance, and it is not shown in the trailer, on the store page or in tips |
| 2026-12-31 | "This is our new Adventure direction" (`plan/game/429-Connected-Castle.md`): the four rooms become one connected castle, and the Knight walks from room to room. Being tried in a two-room prototype. The shipped Adventure is unchanged until the owner has reviewed it |
| 2026-12-31 | For the castle: a dark hallway with a few wall lights leads from each room to the next, every door has a frame, and a room's light turns red while its bugs attack. Same prototype, same condition |

---

## 2. Implemented events

Paths are under `Assets/Scripts` unless they start with `Assets` or `docs`. State names are in the `GAMESTAGES` FSM in `Assets/Scenes/2 Game Scene.unity`. `Adventure/AdventureFlow.cs` changes that road in memory as the scene loads, so read both. `Assets/Resources/Adventure Settings.asset` has `where: 2` (Everyone). An older PC build can differ.

### Before the rooftop

| Route | Trigger | The player sees | They learn | Evidence |
|---|---|---|---|---|
| Opening battle | Once per launch, not per save | A dream world. A Knight slaps you awake, other Knights fight the giant and get flung, the giant leaps at you, black | Others fight this giant, and it noticed you | `Menus/OpeningCutscene.cs`, `Assets/Resources/Opening_Battle.prefab` |

### The three openings (per save slot)

`Story/StoryStart.cs`, `Current`, picks one. The two flags are save unlocks.

| Route | Trigger | The player sees | They learn | Evidence |
|---|---|---|---|---|
| First meeting | No `Story_Met_Fairy`, no `Story_Boss_Beaten`, and no progress (level, EXP or a bought gate) | Darkness, her weak green light and fading calls. No guide Knight. The laughing attacker drops, she teleports away in a green flash and leaves gloves behind | Someone small needs help, and something wants her | `StoryDarkWalk`, `StoryWeakFairy`, `StoryFairyActs` (`WatchForPumpkin`) |
| Fairy gone | She was met (or the slot has progress), final boss not beaten | An empty purple jail. The path lights up slowly and the guide Knight stands on it. The attacker drops as before | She is missing. You go after her | `StoryStart.Dress`, `StoryDarkWalk.LightUp` |
| Fairy free | `Story_Boss_Beaten` | The Fairy, with no cage. Touch her for "Choose your path": The Path, any gates bought, Dreamland once it is earned (one round finished at each of the three gates on this save, won or lost; owner's brief, 29 December 2026). She sends you off and teleports | You freed her, and you choose to go again | `StoryFairyBoard`, `StoryFairyActs` |
| Fairy free, how hard | The same, with `challenge` on | Under The Path on her card, a small row of leaves: Calm, Defence I, II, III, as many as the slot has won. The newest is lit at first, a lower one stays picked. Now and then she looks over to the way they come from | She is free, and still watching with you | `Adventure/LeafPicker.cs`, `StoryFairyBoard`, `GreenSigns.Glance` |

- `Story_Met_Fairy` is saved when the first attacker drops. `Story_Boss_Beaten` is saved in the state `Thank For Playing`.
- **Going on from a checkpoint** skips the opening and continues the same run (`Save/Checkpoints.cs`, `Resume`).
- **Quitting at the final boss** (`CP Boss`) starts the next session as a new run (`NoResume`).

### The four rooms

Order: Storage, Bedroom, Living Room, Playroom (`Adventure/RoomPlan.cs`, `Rooms`). Challenges vary; the player picks the Bedroom's and the Living Room's by hitting a hat.

| Room | Variants (`Adventure Settings.asset`, `rooms`) | Mini boss (from `Exports/Story/STORY.md`, 2026-11-25) |
|---|---|---|
| Storage | The Storage, Box Mountain, Barrel Surprise, Under The Crates, Book Lanes and Moving Day (hide and seek, since 2026-12-29) | `Spider_Boss` |
| Bedroom | The Bedroom, Chaos Bedroom, Pumpkin Party, Pillow Fight, The Imposter, Take Cover, Midnight Reading (hide and seek, since 2026-12-28), Pillow Fort (hide and seek, since 2026-12-29) | `Spider_Boss_PumpkinButt` |
| Living Room | The Living Room, Chaos Living Room, The Giant, Barrel Ambush, Snowball War (Halloween: Pumpkin War; since 2026-12-28, in the place of Return To Sender), Reading Nook and Dinner Party (hide and seek, since 2026-12-29) | `Cockroach_Boss` |
| Playroom | The Tower, Toy Fortress, Paint Panic, Build It Back, Twin Forts and Crooked Castle (hide and seek, since 2026-12-29) | `Cockroach_Boss_PumpkinButt` |

| Beat | Trigger | The player sees | They learn | Evidence |
|---|---|---|---|---|
| The laugh | The room's target laughs from hiding | The lamp stutters, the room turns colder, a giant's shadow shakes on the wall. Its own green glow grows as it absorbs its piece | The laugh is dangerous, and it will become something bigger | `LaughChill`, `StoryGiantHints`, `StoryPumpkinGlow` |
| The escape | The player breaks the target (in rooms that play it) | A look-only copy of the mini boss pops out, runs and vanishes in black smoke. The real one arrives later, in smoke | Something was hiding inside | `StoryBossEscape`, `Assets/Resources/Story Boss Escape Settings.asset` (`escape: 2`, `seedOnBoss: 0`) |
| The fight | Straight after the escape | The walls go, the bugs come, the mini boss is last | The laugh called them | States `Mini Enemy`, `Enemy1 - Wait`, `Enemy2 - Wait`, `Enemy 3 Stuffs` |
| The seed piece | The player takes the room's seed | A green smoke puff and the Fairy's voice | She is still calling you | `StorySeed`, `Assets/Resources/Story Seed Settings.asset` |
| The green shoot (Take Cover, one of the Bedroom's six) | The room's hat | A small green shoot stands before the player. A shadow in the corner fires at it three times, slowly. The Knight stops each shot with a pillow, a hand or the body; the shoot straightens, turns to the Knight and opens a leaf. A shoot that is hit only bends, and a touch raises it. Then the laughing target falls out, and the room goes on as always | The Knight protects the Green with what is at hand, and the Green answers. The shoot is only a sign: it is not a seed piece and has no name | `Adventure/EncountersGreen.cs`, `Adventure/GreenShoot.cs`, `Assets/Resources/Protect The Green.asset` (`rooms`) |
| The shoots under the boxes (Under The Crates, Storage) | The room's hat | Two green shoots lie flat with a box on each. The Knight lifts or knocks the boxes off, and each shoot stands up again. The two then point at the corner he hides in | Small things need the Knight too, and the Green helps back | `Adventure/EncountersGreenMore.cs` (`UnderTheCrates`) |
| The snowball fight (Snowball War, Living Room, since 2026-12-28; on Halloween Pumpkin War) | The room's hat | His gang plays a snowball fight round the furniture: they peek, laugh, wind up and throw. The Knight knocks them out with anything at hand, a book, a pillow, a fist or their own ball. When the last one is down the laughing one falls out, and the room goes on as always | He plays with you, and he plays unfair | `Adventure/SnowballWar.cs`, `Assets/Resources/Hunt And War.asset` (`war`) |
| The two seals (Return To Sender, Living Room), **retired 2026-12-28** | One switch brings it back | A pale shoot tied to two purple seals; each ball sent back broke one | - | `EncountersGreenMore.cs` (`ReturnToSender`) |
| The long hide and seek (Midnight Reading, Bedroom, since 2026-12-28; seven more rooms since 2026-12-29) | One of the two hats is always hide and seek | Found, he cracks, laughs, puffs away in smoke and hides elsewhere with another face: found twice on a first run, three times after a victory. The seed piece falls only the last time | He's enjoying this | `Adventure/HideAndSeek.cs`, `Hunt And War.asset` (`hunt`, `layout`) |
| The broken bridge (Build It Back, Playroom) | The room's hat | A light waits at one end of a small block bridge with two gaps, a shoot at the other. The Knight puts a block in each gap, and the light walks across | Mending is protecting too | `EncountersGreenMore.cs` (`BuildItBack`) |
| The shoot's answer | The seed piece of a room is taken, after the Knight protected its shoot (not if the room was left alone) | A small shoot comes up beside the player and opens its leaves, once. Once she is free, the Fairy's green light also runs from the saved shoot to the place where the laughing one hides | What you protected is still with you | `Adventure/GreenSigns.cs`, `Protect The Green.asset` (`signs`) |
| The harder rooms (Defence I to III) | The slot has won one, two, or three and more times | The four protection challenges come back harder: shots from two sides, a box that slides back, (until 2026-12-28) a bug that guards a seal, a bridge with a fork. Since 2026-12-27 each level has its own list: Storage and Playroom, then also the Living Room, then also the Bedroom. A room on the list without a protection challenge has one planned move in its wave of bugs instead. All bugs of the run are a little tougher, come a little more often and use their moves together, and the main rooms pay more Wraps. The first return always starts with Under The Crates | The evil has no holiday: it learned, and it comes again for the Green | `Adventure/GreenChallenge.cs`, `Adventure/DefenceNow.cs`, `Protect The Green.asset` (`challenge`, `defence`) |
| The last boss after a victory | The same levels, `BOSS` | As big as the first time, healthier (since 2026-12-27 x1.15, x1.3, x1.5), and its moves add up: at Defence I its slam comes down a second time in the same place, with a ring on the floor and two glowing fists to hit; at Defence II it also throws two slow balls to catch or knock back; at Defence III these two in turn. Under 65% health it calls one or two bugs if nothing has touched the player yet; under 30% it strikes twice and then stands open. A strong Knight sees the new moves too: they come right after the spin that answers quick hits, and it slides back a step for its double slam. A blow that hurts lets out a bug, seldom | It learned a new way, it did not just grow | `PumpkinBossBrain.Challenge.cs`, `Protect The Green.asset` (`boss`) |
| The lost target | It falls, gets stuck or leaves the room | The same one comes back with the same health | Nothing. It is a rescue, not a story event | `Rooms/StagePumpkinRescue.cs`, `docs/runner-rescue/TESTS.md` |
| The fish on the green path | The player rides the green hallway on to the next room | Pumpkin fish swim and leap in the clouds beside the path. One may toss a candy to a free hand | Nothing. It is a small game event, not a story event | `Story/CloudFishing.cs`, `Assets/Resources/Cloud Fishing Settings.asset` |

### Rooftop, tree and final fight

| Beat | Trigger | The player sees | They learn | Evidence |
|---|---|---|---|---|
| Planting | The player presses PLANT THE SEED. Nothing starts by itself | The last seed on a pedestal with the pieces round it. The pieces fly out, circle, join into one seed and drill into the dirt | Everything you collected was for this | `Adventure/RooftopRest.cs`, `StorySeedsFlight` |
| The tree | The seed is in the ground | A tree grows and bugs attack it. More pieces make it stronger: 5 pieces are 100%, each one more or less is 20% | Your care in the rooms protects it now | `SeedTreeHealth`, `SeedTreeLeaves`, `treeSeconds: 120` |
| Water for the tree | Any time in the tree fight | Two small bowls with a gold flame stand by the north and south gate. A snowball thrown through one melts into a drop of water (Halloween: a pumpkin gives green sap). Thrown at the tree, the drop heals it a little, and the first three open more leaves and small fruits. A fallen tree never comes back | You look after the Green, and it grows for you | `Adventure/LastGarden.cs`, `Assets/Resources/The Last Garden.asset` |
| A thief and a web | When the tree bears fruit, from about 50 seconds into the song; at most one of each in a fight, never together | A bee snatches a ripe side fruit and flies it low to a gate; a hit makes it drop it. A spider webs a branch with fruits; a swing tears the web, a drop of water washes it off and heals the tree. Left alone, one fruit is gone, and the web falls off by itself | They want the tree's fruits too, not only the tree | `Adventure/GardenSurprises.cs`, `Adventure/BranchWeb.cs` |
| The four gates | Closed from the seed's stop on; one opens every 31 seconds of the tree fight | Four stone gates with the clover shield close the rooftop's four ways in. When the minions come, only the metal part breaks and they run in through it; the stone stays, with purple fire on top. In the opening there are no such gates: pine trees block the ways | The evil breaks in for the tree | `Stone_Pumpkin_Gate.000`-`.003` on `Assets/Prefabs/Bases/Rooftop_Base_Z.prefab`; menu 40 New Rooftop Gates |
| The tree's choice | The giants come up while the tree still stands | The tree trembles away while they climb. The moment they stand tall it bends over the Knight and opens its leaves, the same movement as the Bedroom's shoot. Light runs up from its roots into a big see-through clover over the Knight (the owner, 2026-12-28). It ripples under the giants' fists and breaks outward with the tree. With no tree left, nothing of this is shown | It chose to stand there. You protected the Green, now it protects you | `Adventure/TreeEcho.cs`, `Adventure/LeafShield.cs`, `Protect The Green.asset` (`treeEcho`) |
| The giants | The tree phase ends | Giants arrive. If the tree still stands, it takes the great smash instead of the player, who stays on the ground (the owner, 2026-12-28). Its last twelve fruits fly on ahead and land round the Knight in the boss's arena, ready to throw. With no tree left the player is thrown up and hurt, and no fruit comes (checked in Play in the Editor, 2026-12-28) | The tree gives its life for you | `Info` FSM on `Assets/Prefabs/Bases/Rooftop_Base_Z.prefab` (`GiantSmash`, sets `BOSSPUNCH`); `docs/429-flow-progress.md`; `Adventure/LastGift.cs` |
| Final fight | State `BOSS` | The giant, with the Fairy calling from a glass jar inside a purple lock. Only until the slot's first victory. After that there is no jar, lock or call, just the giant **(check in Play)** | First victory: she was taken, and this is who holds her. Later: the giant is back for the Green | `StoryFairyJar` (`FreedBefore`, `flowToBoss` off) |
| Rescue | The giant dies (state `wait`), first victory only | The lock breaks, the jar shatters and she flashes away | You freed her | `StoryFairyJar.BreakAll` |

The two barrel fights (`Whack 6`, `Whack 7`) are **not** on the short road. They stay in the FSM and as Free Play games. Don't show them as required story scenes.

### The two endings

| Ending | Trigger | What happens | Evidence |
|---|---|---|---|
| Normal victory | The giant dies in `BOSS` | 1. A spiral of green dust closes and the free Fairy pops out. 2. She waves, cheers and showers you in green. 3. She waves goodbye and teleports away. 4. The chest drops where she was. 5. Opened, it gives the Boss Seed and the Thank You banner. 6. Fade to black, and a new run starts | `StoryEnding`, `Assets/Resources/Story Ending Settings.asset`, `Treasure_Chest_GAMEOVER` |
| Secret early victory | A laughing target is left alone long enough to grow into the real final boss, in an eligible room, and the player beats it there | The SECRET WIN! card, then the same ending from step 1. It counts as beating the final boss | `Story/EarlyWin.cs`, `Enemies/PumpkinBossBrain.cs` (`Gone`), global event `Win` to state `wait` |

A room moving on because its target fell out or got stuck is **never** a secret win. That was a bug, fixed on 2026-12-24.

### Defeat and revive

| Event | What happens | Story state | Evidence |
|---|---|---|---|
| Clover on a coin | The player gets up where they fell | Same run, nothing resets | `Combat/ReviveCoins.cs`, `Combat/PlayerRevive.cs` |
| All skulls, or no coin left | Game over. A new run starts at the opening rooftop. Every Candy Wrap that wasn't spent is gone (since 2026-12-30; half of them before) | "Fairy gone", or "Fairy free" if this slot has won before | `Checkpoints.GameOverCheckpoint` (always `""`) |
| The start after a game over | A flattened leaf lies beside the player. It stands up when they raise a hand or walk on. Only after a real defeat, never on a normal start | The same | `GreenSigns.Fallen` |
| Victory | A new run starts | "Fairy free" | `StoryStart.BossBeaten` |

### The gates (optional)

The gates are side games for relaxing. They are not part of the story: no tree, no seed, no ending and no achievement comes from them, and the player always comes home to the opening rooftop as they left it. A pine tree stands before each gate and still costs one Boss Seed the first time.

| Gate | Games (since 25 December 2026) | Evidence |
|---|---|---|
| 1 | Archery, Infinity Hammer. Bronze in both opens a third, Knight's Arsenal: the slimes fight back, and the player answers with a borrowed legendary sword and shield. Nobody is hurt in it. On trial since 28 December 2026, in the Editor and test builds only: The Last Tower, slimes from all sides against a small tower | `Adventure/FreeGamesField.cs`, `Adventure/FieldArsenalGame.cs` |
| 2 | Boxing Arena (five rivals, then the Champion), Fight Club | `Adventure/ClubGames.cs` |
| 3 | Ball Valley (Peaceful or Battle), Snow Bowling | `Adventure/WinterGames.cs` |
| None | The Back Road, an endless run from the south arm. A secret: nothing points to it. The giant snowman catches the player for fun: no damage, no game over. Every 1,000 active metres make the Knight 1% faster on foot in the Adventure for good, up to 25% (Knight's Endurance, a game reward, not lore) | `Runner/BackRoadRunner.Solo.cs`, `Coins/Endurance.cs` |

They pay **Clover Coins**, a purse of its own for the Knight's future gear. Clover Coins are not the clover coins of a revive, not Boss Seeds and not Candy Wraps.

**Retired on 25 December 2026** (owner's decision, not moved anywhere): Defend the Pot, the old Shooting Slimes, the old Pumpkin Boxing challenge, Snowman Bridge, the old Run and Snooker with its bowling extra, and the way from a won gate to the tree and the ending. `Adventure/RetiredGates.cs` closes the three old roads. Their records, unlocks and achievements stay in the save. With gate 1's old challenge, the secret early win there is gone too: it now happens only in rooms.

Free Play, Dreamland, bonus rounds and medals don't change the story either.

**Dreamland is a surprise** (owner's brief, 29 December 2026, `plan/game/429-Dreamland-Unlock.md`): a save sees no sleeper, moon or card before it has finished one round at each gate. A loss counts. Then one line on the results says "Find the little moon on the rooftop." It stays through deaths and later runs. No tip or notice points to it before that.

### Themes

`Assets/Resources/Theme State.asset` says which theme is on (now `Christmas`). The swaps are in `Assets/Data/Themes/Christmas Theme.asset`. Object names keep saying "Pumpkin" in both themes.

| Role | Halloween | Christmas |
|---|---|---|
| First attacker, room target | Laughing pumpkin | Laughing snowball |
| Final giant | Giant pumpkin | Giant snowman (`Snowman_Boss_Z`) |
| Bugs | Part pumpkin | Snowy bugs |
| The tree | Pumpkin tree | Snow Fruit Tree: chestnut trunk, snowy crown, snowballs as fruit |
| Tutorial and tip words | "pumpkin" | "snowball", "Snowman Boss" (`Themes/ThemeWords.cs`) |
| Knight, Fairy, Green, rescue | The same | The same |

### Keep these apart
- **Snowballs and pumpkins:** the first attacker, a room's target, the mini boss, the final giant and throwable snowballs are five different things. Only a target left to grow becomes the final boss.
- **The Green:** the Green is the protected power, the Fairy is its keeper, seed pieces are what each room gives, the planted seed grows the tree, and the Boss Seed comes from the end chest.
- **Items:** armor, candy, Wraps, magic candies and powers are game rewards. They have no confirmed origin in the story.

---

## 3. Open questions and conflicts

### Decisions for the owner

| # | Question | What we know |
|---|---|---|
| 1 | How was the Fairy taken? | **Who** and **why** are canon: the evil pumpkin, for her power. **When and where** are not. She is already in a purple jail when we first meet her, escapes by teleporting, and is a prisoner again at the end. The game never shows the second capture |
| 2 | How do the evil pumpkin and the snowmen relate to the world below? | Is the giant their leader, their servant, or one of many? Are the snowmen the same evil in winter, or a different enemy? |
| 3 | What is the world below called? | "Underworld", "dark side" and "shadow land" have been used. None is the approved name |
| 4 | What is the Green, and where does it come from? | Not settled. Nor is how the Boss Seed relates to the planted seed |
| 5 | Bees or mosquitoes? | The owner wrote "not bee, mosquitoes" on 2026-11-25. The game still has bees |
| 6 | What does the Secret Win card say at Christmas? | It says "YOU BEAT THE PUMPKIN KING EARLY!" (`Story/StoryEndingSettings.cs`), and the theme words don't change it. "Pumpkin King" isn't a confirmed name |
| 7 | Is the place a house or a castle? | The rooms are "lairs" in a house in the owner's words of 2026-11. The brief of 2026-12-31 makes them one castle round a courtyard with a dead clover fountain that lights up, piece by piece. Who built it, and why the fountain died, is not said |
| 8 | What happens to the Green Path between rooms? | 2026-12-22: "keep the walk every run". The brief of 2026-12-31 keeps it only from the rooftop to the castle and back |

### Where sources disagree

| Source | Says | Use this |
|---|---|---|
| `docs/429-Story-Continuity.md`, section 4 | Who captured the Fairy is unsettled | The owner named the evil pumpkin on 2026-11-25. Only when and where are open |
| `docs/429-Story-Continuity.md`, section 2 | The end title is "THE GREEN PROTECTOR" | The owner had the card removed on 2026-11-30. The words are still in the settings, but `endCard` is off, so don't quote them as on screen |
| `docs/429-Story-Continuity.md`, section 2 | Keep the recorded farewell | Her thank-you and talk lines are set. The goodbye line ("We will meet again very soooooooon") has an empty slot, `goodbyeVoice` |
| `Exports/Story/STORY.md`, 2026-11-23 | The chest comes first, then the Fairy | Fairy first, then the chest (2026-11-30) |
| `Exports/Story/STORY.md`, 2026-11-23 | Barrels are a seal, broken in two fights | Not on the short road. Planting the seed opens the ground now |
| Comment at the top of `Save/Checkpoints.cs` | A game over goes back to the last checkpoint | The first stage, as a new run (`GameOverCheckpoint`, 2026-12-23) |

### Still to check in Play
- The exact order from the end of the tree to the start of the final fight.
- Which short-road variants play the boss escape, and in which a target can still grow into the final boss.
- The Fairy's scenes and the ending under Halloween since the latest changes.
- All of it in a headset.

---

## 4. Proposals (not approved, not canon)

- **A bridge for question 1:** a wall puzzle showing a purple lock closing round a trail of green sparks.
- **Four wall pictures:** the Knight's oath (Storage), the Fairy guarding the Green (Bedroom), the winter invasion (Living Room), a clue to the prison (Playroom). No reading needed, and no hint at the secret win.
- **The Last Garden, the rest** (`plan/game/429-Last-Garden-Direction.md`, 2026-12-28, not built): a cockroach charges, a snowman rolls in spider barrels, a snowman throws snowballs you can catch.
- **From the 2026-11-26 idea list, never picked:** every clock stopped at 4:29, tally marks for each win, green sprouts that grow after each win, a trail of green scuffs.
- **The castle's courtyard** (`plan/game/429-Connected-Castle.md`, 2026-12-31, not built): each piece lights a wing and a channel of the clover fountain; at four pieces a green light reaches the rooftop. Giants answer a player who keeps hammering a locked door.

"The Knight swore an oath" appears only in the continuity plan's retelling. Treat it as a proposal until the owner confirms it.

---

## 5. Change history

| Date | Change | Source |
|---|---|---|
| 2026-12-24 | Note created: core canon, earlier owner decisions, events read from source, conflicts and open questions | Owner's canon through Codex; `docs/429-Story-Continuity.md`; `Exports/Story/STORY.md`; project source |
| 2026-12-24 | The Fairy stays free after the first victory; later runs defend the Green because evil keeps coming for its power. The question is closed, and the jar in the final fight is listed as a mismatch | The owner, in chat |
| 2026-12-24 | The game now matches: no Fairy, jar, lock or calls in the final fight once the slot has won, and nothing shatters after it. Checked in the Editor, not in Play | `Story/StoryFairyJar.cs` |
| 2026-12-25 | Retire all six legacy challenge routes. Retain the redesigned games. | Owner decision in chat, docs/429-All-Gates-and-Runner.md |
| 2026-12-25 | The gates part of this note now describes the new games, Clover Coins and the closed old roads. Checked in the Editor, not in a headset | `Adventure/RetiredGates.cs`, `docs/429-all-gates-progress.md` |
| 2026-12-25 | "Please... find me..." at a room's seed piece plays only until the slot's first victory; after it she is free and the piece is silent. Her words at the ending stay. The question is closed. Checked in Play in the Editor with the Storage room's real piece (Seed_Shield) on a slot that has won and one that hasn't, and the ending's own voice on the slot that has won; not in a headset | The owner, in chat, 2026-12-24 ("Yes, stop it"); `Story/StorySeedSettings.cs` |
| 2026-12-25 | Rooftop stage: the pumpkin gates are now stone gates with the clover shield, and minions break only the metal part. The opening has no gates, only the pine trees. Looks only; the times and the fight are as before. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-25 ("in tutorial stage, the pumpkin gates should not exit but the pine tree will show there to block the gates. In rooftop stage, 4 gates will appear, use the new Gate, when minions show up, just break the metal part for they to get in"); `Themes/Editor/ThemeNewGatesMenu.cs` |
| 2026-12-25 | Green path between rooms: a smoother, faster ride, pumpkin fish in the clouds, and one candy at most to catch on each crossing. A game event, not lore. Checked in Play in the Editor, not in a headset | `plan/game/429-Green-Path-Cloud-Fishing.md` |
| 2026-12-25 | Looks and fights only, no change to the story: the pine trees before the gates are bigger, their needles reach the ground and hide the trunk; the green path may leave a room or the start in any open direction, not only south, with the sea of clouds along all of it; the last boss is mean (its cute face shows rarely) and its purple gem burns with an evil glow; presents by the fires of its arena hold candies and a weapon to fight back with; candy boxes are closed presents; spider and cockroach mini bosses limp under 30% health; the palm beam goes through things and weakens with each; new boxing snowman; the big spider in the Storage is slower and weaker, for new players. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-25; `Story/GreenPathClouds.cs`, `Rooms/BossArenaPresents.cs`, `Enemies/SnowBossFace.cs`, `Enemies/SnowBossGem.cs`, `Enemies/SpiderBrain.Limp.cs` |
| 2026-12-25 | The rooftop tree at Christmas is a Snow Fruit Tree: a chestnut trunk with green sap, a snowy crown and a pale ball in its fork, lit green from below, with snowballs as fruit. Looks only: it grows, is defended, and breaks as before, and Halloween keeps the pumpkin tree. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-25; `plan/art/Pumpkin-Tree/Snow-Fruit/README.md`, `Themes/Editor/ThemeSnowFruitTreeMenu.cs`, `Tools/Art/Snow_Fruit_Tree/NOTES.md` |
| 2026-12-26 | Every wooden barrel is remodelled as a castle barrel: oak planks with slate iron hoops and brass studs, the cursed ones dark red with glowing cracks. New small ambush, looks and fights only: in the Bedroom and the Living Room a barrel may stand up on spider legs, charge once and burst, leaving one dizzy spider. No change to the story. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-26; `plan/art/Furniture/Barrels/README.md`, `plan/game/429-Spider-Barrels.md`, `docs/429-spider-barrels-progress.md` |
| 2026-12-26 | The furniture and the Jenga blocks are repainted in the castle style, whole and broken, with pumpkin cloths every day and snowflake cloths at Christmas. The rooms' dark furniture gets the same look in darker colours, so a room still feels like a lair. Looks only: same shapes, sizes, health and drops. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-26 ("Yes, do the rest", "New look, darker"); `plan/art/Furniture/README.md`, `Rooms/Editor/CastleFurnitureMenu.cs` |
| 2026-12-26 | The six room doors have new castle models with a clue for what is behind them: a flipping coin (coin toss), warm light and answering knocks (secret room), down arrows and wind (a fall). They crack before they break, and two of the pieces can be thrown. The four skull-and-candle doors get the same style, but the game does not show them today. No change to the story: every door leads where it led before, with the same coin toss, secret rooms and falls. Checked in Play in the Editor, not in a headset | `plan/art/Doors/README.md`, `docs/429-castle-doors-progress.md` |
| 2026-12-26 | The Back Road has riddle gates: now and then a castle wall with three doors asks a small sum, count or pattern in pictures and numbers, and the player runs through the door with the answer. A game event, not lore: no word on the wall, nobody is said to have built it, and the giant, the catch, coins and saves are as before. Checked in Play in the Editor, not in a headset | `plan/game/429-Runner-Riddle-Gates.md`, `docs/429-riddle-gates-progress.md` |
| 2026-12-26 | The Knight protects the Green, part 1. New Bedroom challenge Take Cover (a green shoot to shield from three shadow shots), and on the rooftop the living tree makes the same movement before it takes the giants' blow. No new lore: the tree already gave its life for the Knight, now the player sees it choose to. The times, damage and road are as before. Checked in Play in the Editor in both looks, not in a headset | The owner, 2026-12-26 ("Remember the Knight lives to protect and never gives up. Tell our story through gameplay and visual interactions"); `plan/game/429-Knight-Protects-the-Green.md`, `docs/429-knight-protects-progress.md` |
| 2026-12-26 | The Knight protects the Green, part 2. Three more room challenges: Under The Crates (Storage), Return To Sender (Living Room), Build It Back (Playroom). No new lore: the shoots are only a sign of the Green, not seed pieces, and the laughing one still holds the real piece. Checked in Play in the Editor in both looks, not in a headset | As above |
| 2026-12-26 | The Knight protects the Green, part 3: after a victory. The four protection rooms come back harder, one a run after the first win and two after the second; the player may pick a calmer level on the Fairy's card. Small signs: a shoot answers a taken seed piece, a flattened leaf stands up after a defeat, and the free Fairy watches the way they come from. She stays free, says nothing new and is never taken again. A run that was already going is not changed. Checked in Play in the Editor in both looks, not in a headset | The owner, 2026-12-24 ("the evil has no holiday") and 2026-12-26 ("never gives up"); the plan and progress note above |
| 2026-12-26 | The Knight protects the Green, part 4: the last boss after a victory learns one move more instead of growing 10% with each win. This stands in for the rule of 2026-11-30 (`Boss Win Power`: bigger, harder, up to five bugs a punch), which is kept and comes back with one switch. No change to who it is or how it ends. Checked in Play in the Editor in both looks, not in a headset | The plan above, section 7. The owner, in chat, 2026-12-26: "Keep new moves", so it replaces the 2026-11-30 rule |
| 2026-12-26 | The Back Road is a secret for players who wander. The entrance sign with the running Knight and the candy trail are off (`backRoad.invite` in `Assets/Resources/Gate Games.asset`, one switch). The road, its giant, scores and coins are as before. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-26 ("Don't show the back road endless runner") |
| 2026-12-27 | Looks and fights only, no change to the story. At Christmas the snowball in the seed tree now grows with the tree: a small seed in the soil, lifted and wrapped by the branches, full size just before it cracks. The Christmas roaches' ice fangs no longer cover their eyes. The last boss lets his first slam come down, and on him only the first 3 points of the weapon bonus are multiplied by a hard hit, the rest counts once (the owner had the Boong Gun's shots follow the same rule, and the second of two swords only taps him when one is legendary); his health, moves and ending are as before. Checked in Play in the Editor, not in a headset | GPT's plans `plan/art/Pumpkin-Tree/Snow-Fruit/Growth-Fix.md`, `plan/art/Roach-Fangs/README.md` and `plan/game/429-Final-Boss-Balance.md`, handed over by the owner 2026-12-26 |
| 2026-12-27 | Runs after a victory (Defence I to III) are harder to match a strong Knight: tougher and quicker bugs that work together, more harder rooms, more Wraps, and a last boss with more health whose learned moves add up. The Knight keeps everything he has earned. No new lore: it is the same evil that has no holiday, now better prepared. Calm runs are as before. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-27 ("Keep the player's powerful upgrades. Give enemies a fair chance to fight back"). `plan/game/429-Defence-Rebalance.md`, `docs/429-defence-rebalance-progress.md` |
| 2026-12-27 | Looks only, no change to the story. At Christmas the seed tree holds its snowball like a fruit: a green stem out of the glowing pool in its fork, eight snow-tipped leaves under the ball that open when it cracks and stay as a cup ("Greenheart", a name for the work only, never shown to players). Growth, timing, health and what follows are as before, and the Halloween tree is untouched. Checked in Play in the Editor, not in a headset | The owner in chat, 2026-12-27; GPT's plan `plan/art/Pumpkin-Tree/Snow-Fruit/Greenheart/Claude-Implementation.md` |
| 2026-12-27 | A reward, no change to the story. Knight's Endurance: every 1,000 metres really played on the Back Road, all runs together, make the Knight 1% faster on foot in the Adventure for good, up to 25%. It belongs to the save slot and stays after a death, a new run and a victory. Runs on the Back Road and the gates' games go at the normal speed, so they stay fair. As secret as the road: it shows only on a run's own results, never in the trailer, on the store page or in tips. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-27 ("implement Knight's Endurance completely"). `plan/game/429-Knight-Endurance.md`, `docs/429-knight-endurance-progress.md` |
| 2026-12-27 | Gate 1 has a third game, Knight's Arsenal, open after Bronze in Archery and in Infinity Hammer. A side game like the others: no story, no seed, no achievement. The sword and shield are lent and stay in the game. Its first win pays 3 Clover Coins like every other game, so there are 24 first-win coins in all. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-27 ("Build it"); `plan/game/429-Knights-Arsenal-Game.md` |
| 2026-12-28 | Rooms, no change to the lore. Snowball War takes the place of Return To Sender in the Living Room: the laughing one's gang throws snowballs from behind the furniture, and the Knight knocks them out with anything at hand. No seals and no shoot in this one; the other three protection rooms stay. One of the two hats is now always hide and seek, which pays as much as a challenge (20 Wraps). Midnight Reading is a new Bedroom for it: he escapes and hides again before the last find. After a victory the challenges are bigger. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-28 ("Snowball War replaces Return to Sender. Work through the overnight queue"); `plan/game/429-Hunt-Plan-Final.md`, `plan/game/429-Morning-Report.md` |
| 2026-12-28 | Looks only, no change to the story. All castle skulls have new models: the two hat skulls are told apart (square eyes and a blue diamond, uneven eyes and a jagged purple stone), Chip and Grump on the shelves, the candle skull, the enemies' masks, the playground's giant and mini, and the broken pieces. Flames, rewards, triggers and places are as before | The owner, in chat, 2026-12-28 ("The full Castle Skull remodel is mandatory tonight"); `plan/art/Skulls/README.md`, `docs/429-Castle-Skulls-progress.md` |
| 2026-12-28 | Looks only, no change to the story. At Christmas the portrait in the Storage shows the crowned snowman with the Fairy's jar, and the pumpkin king's crown as his shadow: the same one who took her, in his winter look. Like the old portrait it tells what happened before the first victory, and it hangs after a victory too. Halloween keeps the old portrait. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-28 ("Hang it"); `Themes/Editor/ThemeWinterPicturesMenu.cs` |
| 2026-12-28 | Looks only, no change to the story. The skull painted on the spiders' backs is new, also on the spider card in the Storage (everyday and Christmas): a broad chipped dome, big round eyes, a clover nose, three short teeth and a cheeky grin. The old one looked too much like another brand's. The cockroach and the bees got it later the same day, in their old everyday look and in Paint Bees. The pumpkin and snow bugs have no skull, as before. Checked in the Editor, not in a headset | The owner, in chat, 2026-12-28 ("make the new spider skull from GPT's review"; then "Yes, do them" for the cockroach and the bees); `Tools/Art/Spider_Skull/README.md`, `plan/game/429-After-Overnight-Review.md` |
| 2026-12-28 | Rewards and rules of a bonus, no change to the story. The boxing bonus after the Living Room: on Expert the fifth knockdown of a bout is a K.O. too, and on every level the candies from hits after the first 120 count one for four. Gate 2, Free Play, the Knight's own numbers and the last boss are as before. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-28 ("build the rest from GPT's review"); `plan/game/429-After-Overnight-Review.md`, `docs/429-review-rest-progress.md` |
| 2026-12-28 | Built but switched off, so not in the game yet: seven more rooms for the laughing one's hide and seek (two each in the Storage, the Living Room and the Playroom, one in the Bedroom). He hides, is found and escapes as in Midnight Reading. They wait until the owner has played Midnight Reading in the headset | As above; `plan/game/429-Room-Layouts-Measured.md` |
| 2026-12-29 | Those seven rooms are in the game now: Book Lanes and Moving Day (Storage), Pillow Fort (Bedroom), Reading Nook and Dinner Party (Living Room), Twin Forts and Crooked Castle (Playroom). No change to the lore. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-29 ("Turn them on"); `docs/429-review-rest-progress.md`, part 4 |
| 2026-12-28 | The rooftop, The Last Garden's first part. **The Knight stays on the ground when the tree saves them:** no launch, no landing damage, no shake of the view, for both giants. A tree that is gone already saves nobody, as before. New: the Knight can water the tree (a snowball or a pumpkin through a warm bowl gives a drop), and a tree that saved the Knight leaves its last twelve fruits for the boss fight. At Christmas the tree's ball stays a tiny bud until its branches open. The last boss himself is as before. Checked in Play in the Editor, not in a headset | The owner's file, 2026-12-28 (`plan/game/429-Last-Garden-Direction.md`, "Owner requirement: The Knight stays grounded when the tree saves them"); `docs/429-last-garden-progress.md` |
| 2026-12-28 | The rooftop, the tree's leaf shield. As the tree bends over the Knight, light runs up from its roots into a see-through clover over them. It ripples under the first fist and breaks outward with the tree. It shows what was so already (the tree takes the blow for the Knight) and changes no rule: a tree that dies before the blow saves nobody, and its light fades. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-28 ("The leaf shield"); `plan/game/429-Last-Garden-Direction.md`; `docs/429-last-garden-progress.md` |
| 2026-12-28 | The rooftop, the enemies' first two surprises: a bee that steals a fruit off the tree and a spider that webs a branch. They come in the place of ordinary bugs, so there are never more. No rule changes: the tree, its last fruits, the song and the last boss are as before. Checked in Play in the Editor, not in a headset | The owner, in chat, 2026-12-28 ("Bees and spiders"); `plan/game/429-Last-Garden-Direction.md`, `docs/429-last-garden-progress.md` |
| 2026-12-28 | Small ambush, looks and fights only, no change to the story: the spider barrels come as a group now. In the usual Bedroom and the usual Living Room a corner of barrels stands, and most times two or three of them hide a spider. Their spiders count for nothing: not for the wave, the boss, the exit or the seed. Checked in Play in the Editor, not in a headset | The owner's file `plan/game/429-Spider-Barrel-Packs.md`, 2026-12-28; `docs/429-spider-barrel-packs-progress.md` |
| 2026-12-28 | Gate 1 gets a fourth game on trial, The Last Tower: hold a small tower against slimes from all sides, then fight on foot when it falls. A side game like the others: no lore, no seed, no achievement, and nothing in it is the Adventure's Snow Fruit Tree or its four gates. Checked in the Editor, not in a headset | Owner's brief `plan/game/429-Gate1-Last-Tower.md`, `docs/429-last-tower-progress.md` |
| 2026-12-28 | The Knight's armor is permanent: a piece the player puts on in the Adventure belongs to that save slot for good, through deaths and new runs, until Reset Progress. A game rule, not lore: the armor still has no confirmed origin in the story | The owner, 2026-12-28 ("the armor piece after pick up does not stay with the knight, I want them to be permanent items"); `docs/429-Permanent-Armor.md`, `docs/429-permanent-armor-progress.md` |
| 2026-12-29 | Rewards and rooms, no change to the story. On trial: missing armor pieces come more slowly (seed chest 5%, mini boss 5%, last boss 10%, secret room 25%; furniture and the fat snowman as before). The Playroom's Twin Forts and Crooked Castle are furnished anew, a siege and a toppled banquet: only how the rooms look, not an event in the lore. Checked in the Editor, not in a headset | GPT's review `plan/game/429-Evening-Build-Review-2026-12-29.md`, sent by the owner to be built, 2026-12-29; `docs/429-permanent-armor-progress.md`, `docs/429-review-rest-progress.md` |
| 2026-12-29 | Decided, not built: after the first victory the Fairy often comes to save a Knight about to die in the last boss fight. Added under "After the first victory" | The owner, 2026-12-29 ("give a high chance for Fairy to come and give life for the Player"); `plan/game/429-Playtest-2026-12-29-for-GPT.md` |
| 2026-12-30 | Built: the Fairy's last chance (the row above). Only in the last boss's own fight, once she is free in that save slot; a clover comes first and leaves her chance alone; the second death is a game over as always. Chance 75% and half the health are on trial. Checked in Play in the Editor, both themes, not in a headset | GPT's plan `plan/game/429-Playtest-2026-12-29-Action-Plan.md`, part 5; `docs/429-playtest-12-29-progress.md` |
| 2026-12-30 | The Fairy's last chance is stronger, no change to the story: 85% (was 75%), 85% of the health (was half), and for 7 seconds after the Knight can move again their attacks do 1.35 times the damage. A clover gives none of that. Small hits of 1 point count too (every third one does 2). Still a trial, checked in the Editor, not in a headset | GPT's plans `plan/game/429-Claude-Intro-Fairy-Grips-2026-12-30.md` and `plan/game/429-Grips-Fairy-Pass-2.md`, sent by the owner to be built, 2026-12-30; results in the two `-for-GPT.md` notes beside them |
| 2026-12-30 | Game rules, no change to the story. The Knight puts armor on by walking over it, not by eating it. A game over takes every Candy Wrap that wasn't spent (it took half); a revive, the Fairy's rescue and a victory take none. The six magic candies are stronger. Checked in Play in the Editor, not in a headset | The owner's brief `plan/game/429-Armor-Wraps-and-Magic-Candies.md`, sent to be built, 2026-12-30 |
| 2026-12-30 | The last fight at Christmas, on trial (Editor and test builds only): the giant snowman has three ice attacks in his last form, a line of ice, rolling snowballs and a ring with gaps. How he fights, not who he is: no new lore, the same victory, and the Halloween giant is as before. More attacks are built and switched off. Checked in Play in the Editor, not in a headset | The owner's brief `plan/game/429-Snowman-Ice-Attacks.md`, sent to be built, 2026-12-30 |
| 2026-12-31 | Game rules and looks, no change to the story. The good runaway heads (3, 5 and 7) can be hit with any weapon, not only caught by walking close; a kill pays at least three sweets, one or two more for a clever one. A roach whose back is broken takes off and flies. The Knight's palm light wears the colour of the sweet eaten most in this run, white before the first; the Fairy's own light and the Green stay green. Web shots and cocoons have a new look. Checked in Play in the Editor with both looks, not in a headset | The owner's request of 2026-12-30; `plan/game/429-Candy-Chase-Snow-Heads-for-GPT.md`, `plan/game/429-Roach-Wings-and-Candy-Power-for-GPT.md`, `plan/game/Web-Ball-Evidence/README.md` |
| 2026-12-31 | Looks and one game rule, no change to the story. The Knight's armor has a new look, the owner's own model: clean emerald with gold edges and a four-leaf clover on the helmet and the chest, over the same brown body. The pieces you find, the Knight in the pause menu, the guide Knight and the four Knights of the opening wear it (the four in red, green, blue and purple as before). The armor still has no confirmed origin. A roach's back breaks best from direct hits: an explosion does half, Chain Zap a quarter. Checked in Play in the Editor, not in a headset | The owner, 2026-12-31 ("I've done edit the knight armour, check and get them in"); `plan/game/429-Followup-2026-12-31.md`, sent to be built the same day |
| 2026-12-31 | New Adventure direction noted: one connected castle. Two open questions added (7, 8), the courtyard listed as a proposal. Nothing in the shipped story changed | The owner, handed over by another session on 2026-12-31; `plan/game/429-Connected-Castle.md` |
