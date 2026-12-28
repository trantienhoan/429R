# Knight's Arsenal lock and the legendary grips: what is built and what was measured

2026-12-27. Plan: [429-Arsenal-and-Grips.md](../plan/game/429-Arsenal-and-Grips.md).
Tested in the Unity Editor only. **Nobody has held the sword or the shield in a headset since the change.** The numbers below say where the hand is, not whether it feels right.

## In short

| Part | State |
|---|---|
| Sword and shield grips, both hands | In the game |
| Second hand on the sword | Fixed: it turned the sword upside down |
| Knight's Arsenal lock (Bronze in Archery and in Infinity Hammer) | Built and tested. Visible now that there is a game to open |
| The Arsenal game itself | In the game: [design](../plan/game/429-Knights-Arsenal-Game.md), [results and questions for GPT](../plan/game/429-Knights-Arsenal-for-GPT.md) |
| Medals of a deleted save slot | Fixed: they stayed and went to the next save in that slot |

## The grips

Before, neither item was in the fist. It was the same in both hands, and the owner's headset recording of 26 December shows it too.

| | Sword before | Sword now | Shield before | Shield now |
|---|---|---|---|---|
| Grip to the palm | 78 to 81 mm in front of the fist | 0.0 mm | 140 mm between hand and plate | 0.0 mm |
| What the fingers close on | nothing | the handle, y 0.321 to 0.414 (free handle: 0.321 to 0.419) | nothing, there was no handle | a new bar, 23 mm between knuckles and plate |
| Fist's line to the handle | 31 degrees off level | 1 degree off the blade | | 0 degrees |
| Hand inside the guard or pommel | | none | | none |

Final values, the same for the right and the left hand:

| | Attach position | Attach turn |
|---|---|---|
| `Pie_Knight_Sword_Legendary` | (0.008, 0.372, 0) (was 0.009, 0.354, -0.010) | 10.2 degrees forward, as before |
| `Pie_Knight_Shield_Legendary` | (0.0573, 0.0265, 0.0060) (was 0.0885, 0.0265, 0.0060) | Y 270, as before: clover to the front, crown up |

- One centred pose serves both hands. No negative scale and no left or right version was needed.
- `HandOnHandle` (new, only on these two) puts the grip in the palm and turns the hand that is seen so that its thumb points along the handle. Controllers, fists and every other weapon are as they were: tool hammer, broom, bat, wooden sword and wooden shield were measured again and are unchanged.
- The shield had nothing to hold on its back. It has a bar now (14 faces, the sword handle's leather, no collider).
- 5 degree steps of the blade's lean changed nothing for the hand, so the lean the player is used to stays. 5 mm down the handle took the fingers off the guard's collar and was kept.

### In motion

- (Right hand, measured before the last 5 mm step.) Cuts of 0.60 s: the sword trails the hand by 17 to 20 mm on average (23 to 26 before). Cuts of 0.25 s: 42 to 56 mm (58 to 72 before). This is the physics, and it is together again within 0.03 s. The hand that is seen stays on the handle all the time.
- Growing and shrinking with the trigger: the grip leaves the palm by 10 mm at most (sword) or 1.5 mm (shield), and 0 mm after it.
- Air blade: always flies forward, at most 7 degrees out of the edge's plane, one a cut, in both hands.
- Second hand: with it under the first hand the sword turned by 180 degrees, before this work too. The cause: the toolkit moved the second hold onto the nearest collider, and the handle has none. Now it turns by 0 degrees when the second hand takes hold, steers from there, and either hand may let go.
- Dropped, taken up with the other hand, thrown, broken in the hand, switched off in the hand: the hand goes back to its own place each time.
- Sword against the shield in the other hand: a cut that crosses the shield still knocks both aside (sword 363 mm, shield 187 mm; before 405 and 273). They are back in the palms after it.

### Not changed, for the owner to decide

- **Edge-on blocks.** The guard asks where the shield is, not how it is turned. Held in front of the head or the chest it stops an attack from straight ahead even edge-on or lying flat, when the plate is not in the way. Hanging at the side it stops nothing, which is right. This is an old rule of the defence and was only measured.
- **Shield Bash.** There is no such move in the game, only the damage of touching something with the shield.
- **View.** Raised in front of the face the shield covers half of the view. It is not fixed to the head, so lowering the arm clears it.

## The game

`Adventure/FieldArsenalGame.cs`, activity `range.arsenal`, numbers in `Winter Range Settings` under "Knight's Arsenal", coins in `Clover Coins`. All checks and the bot's rounds are in the [summary for GPT](../plan/game/429-Knights-Arsenal-for-GPT.md).

- Archery and Infinity Hammer share the field's code. Both were started, hit 17 times and left again: they start, count and clean up.
- Leaving in the middle with both hands full, and 20 rematches ended by DONE: hands empty, no slimes, no blades, arm swing as the player had it.
- Two faults found and fixed while testing: the sword's own sparkles hid the field, and a sword resting against the shield threw blades by itself.
- **First balance pass, 2026-12-27** ([plan](../plan/game/429-Arsenal-Balance-Pass-1.md), [results](../plan/game/429-Arsenal-Balance-Pass-1-Results.md)): smaller shield on loan, 5 cm lower on its handle; throws from second 8, mostly from rows; signs without words for the push and the trigger; 25 points for each small slime of a bash; the minute starts with only the shield too. 100 bot rounds, old against new. Not in a headset.
- **From every side and the sky, 2026-12-27** (the owner: "I want to fight slime in everything directions, even sky"; and "lower the snowballs to five a minute"): groups, throwers and the giant come from all around, rows of three flying ones overhead; five ordinary snowballs; a gold arrow shows who isn't in view. Only this game; Archery and Infinity Hammer are as they were. Fixed on the way: the Fairy got one more light for every side game played before she is freed, which darkened the field after about ten (`StoryDarkWalk.cs`). Later that evening (the owner: "make the fifth snowball come from a row too"): only the first snowball comes from a slime alone, the other four from rows; with only the shield the bot earns Bronze in 7 of 10 rounds (before 5). Switch: `allAround`. [Results](../plan/game/429-Arsenal-Balance-Pass-1-Results.md). Not in a headset.
- **The Adventure still has that second fault.** Sword in one hand and shield in the other: after one swing 7 blades flew within 4 seconds, 6 of them without a move. The cause: the cut looks at the speed the physics asks for, not at how far the blade really went. Not changed there, because it takes damage away from the player. The owner, 2026-12-27: leave it.

## The lock

- Open when this save slot has a Bronze or better (3 slimes) in both `range.bow` and `range.hammer`, each in a whole round, in any order. Practice, a round left early, many points with too few slimes, and the retired Archery do not count.
- One rule (`Arsenal`) answers for everything: both ways into the gate, the board, the pan, the last game, OTHER GAMES, the switch button, and the start itself.
- Closed: a strip under the two cards with a lock, "Earn Bronze in both games." and a place for each medal in its colour.
- Won: "Knight's Arsenal unlocked!" once on the results. Nothing starts by itself. The third card is there from then on.
- With no Arsenal game installed, switched off, or in the demo: gate 1 looks as before.
- To put the game in: an activity of `Kind.Arsenal` in the gates' list, and its class in `FreeGame.More`.

## Tests

- Tools > 429 Game > Adventure > Test The Arsenal's Lock: 51 good, 0 bad (none, one, both orders, every medal, partial and practice rounds, reload, slots, deleted slot, a direct start while closed).
- Clover Coins tests: 183 good, 0 bad.
- In Play with a stand-in game: the board closed with no, one bronze and one silver medal, open with three cards, both looks; a real Infinity Hammer round ended with 2 slimes (stays closed) and with 3 (opens, said once); a later Archery round doesn't say it again; the third card starts from OTHER GAMES.
- Grips measured in Play on the real rig with the real interactors, both hands, Christmas and Halloween.

## Left for the headset

1. Pick up the sword and the shield with each hand, seated and standing. Is the handle where your fist is?
2. Guard, then point at the middle ring. Does the wrist stay straight?
3. Three cuts across and three down. Do they go where you mean?
4. Raise the shield, make it big and small, change hands. Can you see past it?
5. Second hand on the sword, under the first.
