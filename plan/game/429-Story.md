> Reference copy • [Open current project source](../../docs/429-Story.md). If the files differ, use the current source.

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
| Fairy free | `Story_Boss_Beaten` | The Fairy, with no cage. Touch her for "Choose your path": The Path, any gates bought, Dreamland while it is open. She sends you off and teleports | You freed her, and you choose to go again | `StoryFairyBoard`, `StoryFairyActs` |

- `Story_Met_Fairy` is saved when the first attacker drops. `Story_Boss_Beaten` is saved in the state `Thank For Playing`.
- **Going on from a checkpoint** skips the opening and continues the same run (`Save/Checkpoints.cs`, `Resume`).
- **Quitting at the final boss** (`CP Boss`) starts the next session as a new run (`NoResume`).

### The four rooms

Order: Storage, Bedroom, Living Room, Playroom (`Adventure/RoomPlan.cs`, `Rooms`). Challenges vary; the player picks the Bedroom's and the Living Room's by hitting a hat.

| Room | Variants (`Adventure Settings.asset`, `rooms`) | Mini boss (from `Exports/Story/STORY.md`, 2026-11-25) |
|---|---|---|
| Storage | The Storage, Box Mountain, Barrel Surprise | `Spider_Boss` |
| Bedroom | The Bedroom, Chaos Bedroom, Pumpkin Party, Pillow Fight, The Imposter | `Spider_Boss_PumpkinButt` |
| Living Room | The Living Room, Chaos Living Room, The Giant, Barrel Ambush | `Cockroach_Boss` |
| Playroom | The Tower, Toy Fortress, Paint Panic | `Cockroach_Boss_PumpkinButt` |

| Beat | Trigger | The player sees | They learn | Evidence |
|---|---|---|---|---|
| The laugh | The room's target laughs from hiding | The lamp stutters, the room turns colder, a giant's shadow shakes on the wall. Its own green glow grows as it absorbs its piece | The laugh is dangerous, and it will become something bigger | `LaughChill`, `StoryGiantHints`, `StoryPumpkinGlow` |
| The escape | The player breaks the target (in rooms that play it) | A look-only copy of the mini boss pops out, runs and vanishes in black smoke. The real one arrives later, in smoke | Something was hiding inside | `StoryBossEscape`, `Assets/Resources/Story Boss Escape Settings.asset` (`escape: 2`, `seedOnBoss: 0`) |
| The fight | Straight after the escape | The walls go, the bugs come, the mini boss is last | The laugh called them | States `Mini Enemy`, `Enemy1 - Wait`, `Enemy2 - Wait`, `Enemy 3 Stuffs` |
| The seed piece | The player takes the room's seed | A green smoke puff and the Fairy's voice | She is still calling you | `StorySeed`, `Assets/Resources/Story Seed Settings.asset` |
| The lost target | It falls, gets stuck or leaves the room | The same one comes back with the same health | Nothing. It is a rescue, not a story event | `Rooms/StagePumpkinRescue.cs`, `docs/runner-rescue/TESTS.md` |

### Rooftop, tree and final fight

| Beat | Trigger | The player sees | They learn | Evidence |
|---|---|---|---|---|
| Planting | The player presses PLANT THE SEED. Nothing starts by itself | The last seed on a pedestal with the pieces round it. The pieces fly out, circle, join into one seed and drill into the dirt | Everything you collected was for this | `Adventure/RooftopRest.cs`, `StorySeedsFlight` |
| The tree | The seed is in the ground | A tree grows and bugs attack it. More pieces make it stronger: 5 pieces are 100%, each one more or less is 20% | Your care in the rooms protects it now | `SeedTreeHealth`, `SeedTreeLeaves`, `treeSeconds: 120` |
| The four gates | Closed from the seed's stop on; one opens every 31 seconds of the tree fight | Four stone gates with the clover shield close the rooftop's four ways in. When the minions come, only the metal part breaks and they run in through it; the stone stays, with purple fire on top. In the opening there are no such gates: pine trees block the ways | The evil breaks in for the tree | `Stone_Pumpkin_Gate.000`-`.003` on `Assets/Prefabs/Bases/Rooftop_Base_Z.prefab`; menu 40 New Rooftop Gates |
| The giants | The tree phase ends | Giants arrive. If the tree still stands, it takes the great smash instead of the player **(check in Play)** | The tree gives its life for you | `Info` FSM on `Assets/Prefabs/Bases/Rooftop_Base_Z.prefab` (`GiantSmash`, sets `BOSSPUNCH`); `docs/429-flow-progress.md` |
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
| All skulls, or no coin left | Game over. A new run starts at the opening rooftop | "Fairy gone", or "Fairy free" if this slot has won before | `Checkpoints.GameOverCheckpoint` (always `""`) |
| Victory | A new run starts | "Fairy free" | `StoryStart.BossBeaten` |

### The gates (optional)

The gates are side games for relaxing. They are not part of the story: no tree, no seed, no ending and no achievement comes from them, and the player always comes home to the opening rooftop as they left it. A pine tree stands before each gate and still costs one Boss Seed the first time.

| Gate | Games (since 25 December 2026) | Evidence |
|---|---|---|
| 1 | Archery, Infinity Hammer | `Adventure/FreeGamesField.cs` |
| 2 | Boxing Arena (five rivals, then the Champion), Fight Club | `Adventure/ClubGames.cs` |
| 3 | Ball Valley (Peaceful or Battle), Snow Bowling | `Adventure/WinterGames.cs` |
| None | The Back Road, an endless run from the south arm. The giant snowman catches the player for fun: no damage, no game over | `Runner/BackRoadRunner.Solo.cs` |

They pay **Clover Coins**, a purse of its own for the Knight's future gear. Clover Coins are not the clover coins of a revive, not Boss Seeds and not Candy Wraps.

**Retired on 25 December 2026** (owner's decision, not moved anywhere): Defend the Pot, the old Shooting Slimes, the old Pumpkin Boxing challenge, Snowman Bridge, the old Run and Snooker with its bowling extra, and the way from a won gate to the tree and the ending. `Adventure/RetiredGates.cs` closes the three old roads. Their records, unlocks and achievements stay in the save. With gate 1's old challenge, the secret early win there is gone too: it now happens only in rooms.

Free Play, Dreamland, bonus rounds and medals don't change the story either.

### Themes

`Assets/Resources/Theme State.asset` says which theme is on (now `Christmas`). The swaps are in `Assets/Data/Themes/Christmas Theme.asset`. Object names keep saying "Pumpkin" in both themes.

| Role | Halloween | Christmas |
|---|---|---|
| First attacker, room target | Laughing pumpkin | Laughing snowball |
| Final giant | Giant pumpkin | Giant snowman (`Snowman_Boss_Z`) |
| Bugs | Part pumpkin | Snowy bugs |
| The tree | Pumpkin tree | Snowy pine with cones |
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
- **From the 2026-11-26 idea list, never picked:** every clock stopped at 4:29, tally marks for each win, green sprouts that grow after each win, a trail of green scuffs.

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
