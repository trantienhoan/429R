# Knight's Arsenal | Gate 1's third game

**Since then changed** by the first balance pass (smaller shield, snowballs from second 8, more points for a bash) and by the owner on 27 December 2026: five ordinary snowballs a minute, the last four from rows, and the slimes come from every side and out of the sky. [Results](429-Arsenal-Balance-Pass-1-Results.md).

**Built on 27 December 2026** after the owner's "Build it", with the three picks below. Tested in the Editor, not in a headset. What was measured and what is weak: [summary for GPT](429-Knights-Arsenal-for-GPT.md). Changed while building: medals are Bronze 10, Silver 20, Gold 32 (set from bot rounds, not from real ones), and sword and shield hang lower, beside the player, so the field stays free. The lock and the grips are done: [brief](429-Arsenal-and-Grips.md), [progress](../../docs/429-arsenal-and-grips-progress.md). It is a side game like the other two: no story, no seed, no achievement.

## The idea in one line

In Archery and Infinity Hammer you attack the slimes. **Here they fight back**, and you answer with the legendary sword and shield: cut, block, send it back.

One minute on the same snow field. You stand on one spot, and they come from every side and out of the sky (the owner, 27 December 2026; first built with everything from the front).

## What you do

| Move | What you see | What happens |
|---|---|---|
| **Wide cut** | Three small slimes side by side | One sideways cut throws an air blade that pops all three |
| **Down cut** | Three small slimes stacked in a wobbling tower | One cut from above pops the tower. A sideways cut takes one, the rest tumble down and laugh |
| **Block** | A slime puffs its cheeks and lobs a slow snowball at your chest | Hold the shield in its way: it bounces back and pops the slime that threw it |
| **Go big** | The giant throws a giant snowball | Hold the trigger: the big shield sends it back, or the big sword cuts it in two |

The shape of the group tells you which way to cut. No arrows and no words needed.

## The minute

Hit the ring in the middle to start, as in the other two games. Practise before it as long as you like.

| Seconds | What comes |
|---|---|
| 0 to 20 | Rows and towers, one group at a time |
| 20 to 40 | The same, and now and then a snowball |
| 40 to 60 | The giant joins in, and a flying slime crosses |

- Only one snowball is in the air at a time, about 2 seconds on its way. The one that throws waits up to 1.6 s until you look at it, and a small gold arrow points there.
- **A snowball that gets through does no harm.** It bursts in front of you and the slime laughs. No health lost, no shaking, nothing over your eyes.
- Miss everything and the round still goes on. Groups that wait too long hop away and new ones come.

## Sword and shield

- The sword hangs on your right, the shield on your left, at chest height. Either hand can take either one.
- Let go, and it is back in its place after about a second, like the bow.
- They are on loan: no 210-second countdown, no wear, no candies at the end, and they stay in the game when you leave. Your own weapons are untouched. You don't need to have found the legendary ones.
- Same grips as in the Adventure.
- **One hand is enough.** Sword only: cut the snowball. Shield only: send snowballs back. Two hands on the sword works too.

## Score, medals, coins

- **Points:** the field's own numbers. 10 a slime, 15 a flying one, 25 the giant or a slime popped by its own snowball, 5 more for each extra slime in one cut.
- **Medals go by slimes popped**, as in the other two. First guess: Bronze 6, Silver 14, Gold 22. That is higher than their 3, 7 and 11, because one cut can pop three. To be set after about ten real rounds.
- **Clover Coins:** the same 4, 5 or 6 a round, and 3 for the first win.
- **Results:** slimes popped, best cut, snowballs sent back. Then Rematch, Other Games or Home.

## Looks and sounds

Christmas and Halloween use the field that is already there. Slimes are the owner's two models only. Sounds are the ones in the game: the sword's whoosh, the shield's clang, the slimes' squelch and laugh. No new effect words. The hand buzzes only for a hit that counts, and for the shield's block as it does today.

## Three questions for the owner

| Question | My pick |
|---|---|
| Can a snowball ever hurt you? | No. Gate 1 stays a place to relax |
| Pushing the shield forward as the ball lands sends it back faster, through a whole row. This would be the game's first Shield Bash. Only here, or in the Adventure too? | Only here. The Adventure was balanced this week |
| A first win here makes it 24 first-win coins in all, not the 21 of the gates plan. Fine? | Yes |

---

## For whoever builds it

### Already there

The lock, the third card and "Knight's Arsenal unlocked!" (`Adventure/Arsenal.cs`). The field, the slimes, the start ring, the minute, medals, results and coins (`SlimeFieldGame`, `WinterField`, `RangeSlime`). Things that hang and come back (`FreeSupply`, one of each). Slow balls (`SlowBall`, 2.1 s in Return To Sender). What a slime tosses, for each theme (`Dress.ball`).

### New

1. `FieldArsenalGame : SlimeFieldGame`, an activity of `Kind.Arsenal` in gate 1's list (id `range.arsenal`), registered in `FreeGame.More`.
2. Groups: a row and a tower of three hoppers, 2.5 to 5.5 m away.
3. A blade for this game only: goes through a whole group, and one cut counts each slime once.
4. Snowballs at the player, and the way back off the shield.
5. A card picture for both themes, its own entry in `CoinGame`, its numbers in `Winter Range Settings`.

### Traps found in the code

| Trap | What to do |
|---|---|
| The air blade helps its aim only towards enemies (`EnemyHitDamage`). The field's slimes aren't enemies | Give it the field's slimes to aim at, less help than the Adventure's 35 degrees, or the direction of the cut stops mattering |
| It stops at the first thing it hits | The copy for this game goes on through slimes. The Adventure's sword must not change |
| It flies 6 m (12 m/s for 0.5 s). The giant stands 8 m away or more | The giant comes to 5.5 m here |
| No blade while the player walks by swinging the arms. Free Play doesn't switch that off | Rest it during the round, put it back on every way out |
| Legendary gear counts down 210 s from the first grab and then bursts | Loan copies with Life Seconds 0 (then it never starts) |
| The shield's block asks where the shield is, not how it is turned. Edge-on counts | Here only a real touch of the plate counts, and the ball leaves along the plate's front. The Adventure's rule stays |
| A cut across your own shield knocks both aside | Sword and shield ignore each other in this game |
| First wins are kept by name, so a new game needs no new save version | Still test an old file, and a file read by the build before |

### Order

1. One row, one tower, one ball with grey shapes. Go on only if the cut's direction reads and the ball comes back to its thrower.
2. The whole minute with a bot: sword only, shield only, both, nothing at all.
3. Card, pictures, medals, coins. Then the lock's and the coins' own tests again.
4. Both themes, both hands, leaving in the middle with things in the hands, 20 rematches without leftovers.
5. Frame time with 6 slimes out at once (the field has 5 today).
6. Checklist lines for the headset.

### Only the headset can tell

Whether a cut goes where you mean, whether 2 seconds is enough to raise the shield, whether a minute of cutting tires the arm, and whether the shield hides too much of the field.

### Left out on purpose

Bugs instead of slimes (that is the Adventure). Waves with health (Defend the Pot was retired). Buying or keeping the weapons.
