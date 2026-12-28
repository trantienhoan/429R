> Reference copy • [Open current project source](../../../docs/hands-and-tips/AUDIT.md). If the files differ, use the current source.

# Hands and tips: what the check found

24 December 2026. Checked by reading the code, the prefabs and the scene. Nothing here was tried in the headset.

## The plan's claims

| Claim | Result |
|---|---|
| 34 tip pairs on the Knight, 5 lines on Pause | Right |
| The scene saves Hot Hands at 7 hits in 3 s, the code says 5 in 3.5 s | Right |
| Fairy hand and guard shield numbers | Right |
| A drawing cannot reach 5 damage (needs 1.6 m, ink is 1.5 m) | Right |
| "LET GO!" is cropped on the Teleport picture | **Wrong.** It is whole, but only 7.6 % from the edge (the rule is 8 %) |
| The Enemy picture is one of the five shown | **Wrong.** No page shows Tutorial_1_Enemy. The first page is a title above the pumpkin |
| The hands need a warm glow on the way to hot | Already there (Warm Glow) |
| A drawing fades in its last 0.6 s | Already there, for the whole line at once |

Also found: the old Move and Teleport pictures had the controllers swapped. The left stick was drawn on a right controller, and the right stick on a left one.

## Tip cards that did not match the game

| Card | In the game | What the new card says |
|---|---|---|
| 13 Lollipop | Nothing can be sucked at the mouth any more | Archived, never shown |
| 16 Light a Boong | It must also be at your mouth | "Hold it upright at your mouth. Touch a lit candle to the bowl." |
| 18 Bone Boong | +7 Toughness, but being high makes hits hurt more | "More Toughness, but slower feet." |
| 25 A witch's recipe | In the junkyard you hit the pot, not the hat | "Hit the pot to reveal the recipe." |
| 28 Arm swing | Hold X, no button, or off, as set in Pause | Follows the setting, hidden when off |
| 29 Gunslinger | The shop calls it Boong Gun | "Space out Boong Gun shots or it may burst." |
| 32 Watch the giant | He is a snowman on Christmas and spins too | "Back away when the giant starts spinning." in both themes |
| Your prize | The chest is only for show. The candies float beside it | "Eat the candies floating beside the chest." |

## Other guidance in the game

| Where | Says | Problem |
|---|---|---|
| Level-up cards (level 1, 3, 10) and Cooking Master | "Do it twice" | Sounds like two wide stretches. The second bump only needs a small gap |
| Cooking Master footer | "Bump your fists twice to spend it" | The game is paused then, so the bump does nothing until the notice closes |
| Paint Bees card | "Dip the swatter" | There is no swatter. You dip your hands |
| Runner pumpkin and gloves notices | "Pull a trigger to FIGHT!" | Only the default footer |
| Adventure cards, bonus boards, gate boards | "Pumpkin" words | They keep saying pumpkin on Christmas (only the notices and the tip board swap words) |
| Boxing and sparring | "FISTS UP!" | The guard is not explained anywhere else |
| Bag, shop, pause, arm swing | - | Taught only by the tips |

Checked and fine: move, teleport and fist instructions, room cards, magic candies, path stones, plant the seed, face workshop, saving and loading, the health warning. `StoryGiantHints` stays silent.

Where each text lives:

| Text | Source | When |
|---|---|---|
| Start pumpkin pages | `StartGamePumpkin.prefab`, FSM Health, state End 1 | It lands and laughs, once a slot |
| Runner pumpkin pages | `Pumpkin_0.prefab`, FSM Tutorial, state Jump Out | It jumps out, once a slot |
| Gloves notice | `Knight.prefab`, `Gloves_From_Fairy.prefab` | First gloves, once a slot |
| Move and Teleport signs | `2 Game Scene`, Walk Tutorial Signs | The walk to the Fairy, once a slot |
| Level and unlock cards | `2 Game Scene`, `LevelUpNotice.cs` | Level 1, 3, 10 and new powers |
| Gate notices | `2 Game Scene` Path 1/2/3 ON, `Play_Ground_Z`, `Bowling_Arena`, `Ball_Valley`, `Boxing_Gate` | Every visit |
| Back Road notice | `Rooftop_Base_Z.prefab` | First time on the road |
| Road end notice | `Rooftop_Base_Z.prefab` | End of the road's arm (may no longer be reachable) |
| Room, bonus and magic candy cards | `Adventure Settings.asset`, `RunPowers.cs`, `BonusOffer.cs` | Their boards |
| Cooking steps | `Cauldron.cs`, `Fire_Woods_n_Cauldron.prefab` | Each step |
| Saving and loading | `2 Game Scene` | Checkpoints, slot load |

## Teleport

There is no option to turn it off. The game turns it off for a while on the Back Road, Snowman Bridge, Shooting Slimes, the Ball Valley watch spot, part of the pot defence, the Paint Bees stun, when webbed or slowed, and on death. The Teleport sign stands only at the start, where it works.
There is no button remapping and no left-handed option in the game. The new labels still read the real binding, so they follow if one is added.
