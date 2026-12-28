> [Current project source](../../TIPS_TO_EDIT.md)

# Every tip in the game, and where to change it

There are two places with tips.

## 1. The Knight's tip board (33 tips)

**Where:** `Assets/Prefabs/Player/Knight.prefab`, component **Tip Board**.

**How to edit:**
1. In the Project window, double-click `Assets/Prefabs/Player/Knight.prefab` to open it.
2. In the Hierarchy search box, type `t:TipBoard` and click the object that shows up.
3. In the Inspector, under **Tip Board**, you'll find:
   - **First Tip** and **First Tip Hint**: shown first, every time the game starts.
   - **Tips**: one is picked at random after that. A hard hit on the board shows the next one.
   - **Hints**: Hint 1 goes with Tip 1, Hint 2 with Tip 2, and so on. A hint stays hidden until the player touches the board. Leave a hint empty for no hint.
4. Press Ctrl+S to save the prefab.

Running *Tools > 429 Game > Menu > Set Up Knight Tip Board* again won't overwrite your edits.

In the tables below, **Now** is what the game shows today. **Funny idea** is only a suggestion; use it, change it, or ignore it. A short tip with the "how" hidden in the hint lets players figure things out.

### First tip

| | Now | Funny idea |
|---|---|---|
| First Tip | High Recommended | High Recommended |
| First Tip Hint | Not this high? You can change your height in the menu. | Feeling short? The menu fixes that. |

### Tips and hints

| # | Tip now | Hint now | Funny tip idea | Funny hint idea |
|---|---|---|---|---|
| 1 | Eat as much candies as you want, this is a game | Candy heals. Its wrap pays the Candy Shop. | Candy heals. Dentists hate it. | Wraps pay the shop. Don't die rich. *(wraps are now lost when you die)* |
| 2 | Nothing to throw? Make a fist and start punching | Squeeze grip and trigger with an empty hand. | No weapon? You have two. | Empty hand: grip + trigger. Punch! |
| 3 | Clean your room and watch out for the bug bite | Smash the bugs before they bite. | Mom says: clean your room. | Squish the bugs. Bites slow you down. |
| 4 | DONT RUN / DONT FEAR / DONT GIVE UP | Okay, dodging is allowed. | *(keep yours)* | Dodging is not running. Technically. |
| 5 | Drink Water | For real. Take a break now and then. | *(keep yours)* | Not a game tip. A life tip. |
| 6 | Bump your fists together twice to spend your level-up points | Beat bugs to earn points. | Fist bump yourself. Twice. | Bugs give points. Bumps spend them. |
| 7 | Shake a bottle before you throw it. Careful though! | Needs 1 Throw Power. Too long: boom in your hand. | Shake well before throwing. | Not too long. You like your hand. |
| 8 | Hold B to open the Candy Shop | Pay with candy wraps. It restocks often. | Hold B for retail therapy. | Wraps in, goodies out. Restocks fast. |
| 9 | Touch me for a hint | Hit me hard for the next tip. | Poke me. I'm ticklish. | Smack me hard for a new tip. |
| 10 | Fist Size unlocks flying punches | 1 point: jab. More points hit harder. 10: triple! | Big fists can fly. | Fist Size 1, 3, 10. Surprise! |
| 11 | Hold Y to open your bag | Hold a thing to your chest to put it in. | Hold Y. Bag of holding. | Hug stuff to pack it. |
| 12 | Press A to pause | Height, volume and more are in there. | Press A. Time stops. | Height, volume and boring stuff. |
| 13 | Lollipop? Hold it at your mouth | Keep it there for 3 seconds. | Lollipops are not for chewing. | Hold it at your mouth. Count to 3. |
| 14 | Squeeze the trigger on a hammer | Its head grows and hits harder. | Hammer feeling small? Squeeze it. | Trigger. Bigger head. Bigger bonk. |
| 15 | Two hands on a broom hit harder | Pillow and sword too. They wear out faster. | Two hands on a broom. Oomph! | Pillow and sword too. Wears faster. |
| 16 | Smoke a boong: 60 s power-up | Hold it upright at your mouth, lit candle on the bowl. | Boong + candle + mouth = ? | Bowl up, flame on, breathe in. |
| 17 | Elon Boong: exploding punches | Punches reach further and blow up on hit. | Elon Boong: punch like a rocket. | Longer reach. Boom on hit. Shop has it. *(it's in the shop now)* |
| 18 | Bone Boong: tough as bone | +7 Toughness for 60 seconds. | Bone Boong: bad to the bone. | +7 Toughness. Sticks and stones... |
| 19 | Green Boong: grow taller | Flying punches go 5 m further too. | Green Boong: get high. Literally. | Taller you. Flying punches +5 m. |
| 20 | Bus Boong: move faster | +7 Move Speed for 60 seconds. | Bus Boong: never miss the bus. | +7 Move Speed. Beep beep! |
| 21 | Candle out? Shake it | 3 quick shakes light it again. | Candle died? Shake it awake. | Three quick shakes. Don't ask how. |
| 22 | The game saves at checkpoints | Pick your save slot to go on from there. | Checkpoints save your butt. | Pick your slot to carry on. |
| 23 | Mind the edge | Falling off costs health. | Mind the edge. Knights can't fly. | Falling off hurts. A lot. |
| 24 | Revive coins can save you | Clover: get back up. All skulls: game over. | Died? Let the coin decide. | Clover: get up. All skulls: bye-bye. |
| 25 | Hit the magic hat for a recipe | Cook it in the cauldron for a laughing pumpkin. | Slap the hat. Feed the pot. | Follow the recipe. Or else... |
| 26 | Stone dice block the path | Hit one to see its price. Pay with seeds. | Dice in the way? Bribe it. | Hit it for the price. Seeds only. |
| 27 | Hit a chest to open it | Touch the seed inside to take it. | Chests open with violence. | Touch the seed inside. Finders keepers. |
| 28 | Swing your arms to run | Hold X and jog with your arms. | Run with your arms. Yes, really. | Hold X and jog. Look silly, go fast. |
| 29 | Skull Gun: Don't do it too fast | Too many quick shots and it blows up. | Skull Gun: easy, cowboy. | Too trigger-happy? Kaboom. |
| 30 | Explosions hurt you too | Throw them far, not at your feet. | Explosions don't pick sides. | Throw far. Not at your feet. |
| 31 | Weapons wear out | Weapon Efficiency makes them last longer. | Weapons get tired too. | It cracks before it breaks. *(new crack sound warns you now)* |
| 32 | Don't hug the Pumpkin Boss | Too close and he spins. Dodge his pumpkins. | Pumpkin Boss hates hugs. | Too close? He spins. Too far? Pumpkins. |

### New things from this batch you might want a tip for (optional)

| Funny tip idea | Funny hint idea | What it teaches |
|---|---|---|
| Furniture has tenants. | Break a shelf, meet the family. | Broken furniture can let out a few bugs |
| Ouch makes you slow. | Bigger ouch, slower you. | Getting hurt slows you for a moment |
| Pumpkins are shy runners. | Corner them. They get tired. | Some pumpkins run away until they're tired |
| Gold sparkles? That's you, growing. | Every bug you squish feeds you. | Gold EXP orbs fly from beaten bugs into you |

To add one, press **+** under Tips. The hint list grows with it.

## 2. The Pause Menu tips (5 tips)

**Where:** the scene `2 Game Scene`, object **Pause Menu**, component **Pause Menu**, list **Tips**. One is picked at random every time the menu opens.

**How to edit:** click **Pause Menu** in the Hierarchy, edit **Tips** in the Inspector, then save the scene (Ctrl+S).

| # | Now | Funny idea |
|---|---|---|
| 1 | Hold Y on your left controller to see your inventory. | Left Y: your bag. Hug stuff in. |
| 2 | Hold B on your right controller to open the Candy Shop. | Right B: candy shop. Wraps only. |
| 3 | Every candy you eat heals you and candy's wrap is kept in your inventory. | Eat candy, keep the wrap. Die, lose the wraps. |
| 4 | Trade your candy wrap for weapons in the Candy Shop. | Wraps buy weapons. Spend them before you die! |
| 5 | Press the menu button any time to pause. | A or the menu button: pause. You found it! |
