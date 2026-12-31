# 429 | What makes this game ours

28 December 2026 · Internal design guide for Four Twenty Knight · Quest and PC VR

**Be the little Knight who never gives up. Follow the laugh, make a glorious mess, and protect the Green.**

Imagine hearing a giggle behind a bed. You grab a pillow, find a snow head peeking out, and throw. It bolts. A barrel sprouts legs. You grab the nearest book and suddenly you're fighting for your life. Later, the tree you kept alive takes a giant's blow for you. That is the range of feelings we want in 429.

That scene illustrates the direction. Individual features have their own implementation status. [The story reference](../../docs/429-Story.md) owns canon. This guide records what we want play to feel like. Check the current project and dated test reports for what works today.

## Five principles to keep when the game grows

1. **Curiosity starts the fight.** Let players hear the trouble, look around and decide when to act. Reward a good guess with a quick find. Give a lost player a better clue. A timer or a target sitting in the doorway can ruin the hunt.
2. **Hands are the main attraction.** If it looks reachable, give it a believable response. A book can become ammunition, a pillow can catch a blow, a box can hide a surprise. Stable architecture can react with sound or a wobble. Keep the useful things easy to grab, throw and recover.
3. **Make protection visible.** Show what is threatened, let the Knight intervene, then let the world answer. A shoot straightening after a save teaches more than another tip board. A missed save can cost a bonus while leaving a way to fight on.
4. **Be funny until it gets dangerous.** A grinning enemy should make someone smile. Its wind-up should make them move. Give every dangerous action a readable tell, a counter and a short recovery. Let a well-aimed hit interrupt it.
5. **Make growth feel physical.** An upgraded slash travels farther, lightning leaps across a crowd, a charged shield clears space. Keep the weapon recognisable in the hand. A player should notice an upgrade even with the numbers hidden.

## Adventure has a rhythm

**Listen → search → disturb something → fight → enjoy the reward → choose to push on.** Leave space for quiet and mischief. Bring in heroic music as danger arrives, let it fall away when the room is safe, and give the boss room to laugh before the music peaks. Keep one music owner in control.

- Keep the compact route through Storage, Bedroom, Living Room and Playroom, with the rooftop, Green Paths, planting, defence and finale framing the journey. Preserve shortcuts and the secret early victory. Add variety inside the route before adding another mandatory stop.
- Change furniture, hiding places and enemy behaviour so a familiar room invites a fresh search. The laughing head must stay reachable. A spawn mistake or an off-screen break must never solve the hunt. Let players touch, smash, snack and explore without constant prompts.
- Let the scenery carry part of the story. Keep the centre snow fruit for the final beat of growth, after the branches open. In the proposed [Last Garden](429-Last-Garden-Direction.md), a saved tree shields the Knight, prevents the sky launch and leaves bonus fruit in the boss arena. A lost tree means facing the blow and losing that bonus. The fight continues either way.
- Offer healing and natural pauses. Avoid repeated rest questions. On a run-ending defeat, return to the opening rooftop and respect completed tutorials. Preserve valid revives. After victory the Fairy stays free on that save. The Knight returns to protect what was saved. Raise pressure through combinations and tactics. Keep strong builds rewarding and bosses able to answer them.

## Give each optional game its own reason to return

The gates are independent playgrounds. Keep them optional and reward them with Clover Coins where applicable. Reserve seed pieces for Adventure. Protect save-slot boundaries and separate personal records by meaningful rules. Keep the hidden Back Road out of trailers, store copy, public screenshots and tips.

**Dreamland is the quiet surprise for trying all three** (owner, 29 December 2026, [brief](429-Dreamland-Unlock.md)). One finished round at each gate opens it for good on that save, won or lost. Nothing hints at it before. It asks for no medals and pays nothing.

| Place | What the player came for | Design test |
|---|---|---|
| Gate 1 · Archery, Infinity Hammer, Knight's Arsenal | Master a favourite weapon on a playful slime field | Does the bow reward aim, the hammer reward rhythm and the sword and shield reward timing? Keep Arsenal behind wins in both base games. |
| Gate 1 · The Last Tower, on Trial | Build outrageous power and survive one more wave | Can I see a crowd approaching, choose which support to save, then keep fighting on foot when it falls? |
| Gate 2 · Boxing Arena and Fight Club | Choose a hard physical fight | Arena builds through rivals to a boss. Fight Club gives one opponent three minutes and counts KOs. Expert should pressure, defend, counter and withstand an aggressive player. |
| Gate 3 · Ball Valley and Snow Bowling | Move fast, crash into things and laugh | Can the first collision be fun before I understand scoring? Reward chains and show a personal best to chase. |

### The Tower shows how to expand without losing focus

Use slimes only for this mode. Keep bugs in Adventure. Reuse one family of bouncy shapes with distinct jobs. A Hopper swarms, a Ram compresses before charging, a Flyer threatens from above. Under crowd pressure, wounded Hoppers can merge into a Jelly Stack with exactly their remaining health and reward identities. Keep the crowned Slime King distinct.

The player still aims and acts. A few elements grow visibly, then compatible pairs evolve into something spectacular. Keep those powers within the attempt. Preserve the danger of losing the tower without forcing the camera to fall. The [tower brief](429-Gate1-Last-Tower.md) and [skills and hordes brief](429-Tower-Skills-and-Hordes.md) hold the proposed recipes, wave counts and prototype budgets. Tune them through play.

## How it should look and feel in the headset

- Chunky low-poly silhouettes, clean colours, soft gradients, bright expressive eyes and the Knight's jade, gold and clover details. Use the wrapped candies and witch hats as style references. Everyday pumpkins and Christmas snow share one identity. Check the shape at three metres in a dark room and against bright snow.
- Give boards a common Knight style, a clear action and a visible result. Show where a reward went. Keep cues legible through shape, sound and motion as well as colour.
- Respect tracked head and hand positions, seated reach and comfortable swings. Keep the viewpoint stable. Preserve a clean sightline through big effects. Make danger audible from outside the player's view.
- Spend performance on what the player can feel. Share meshes and materials, pool frequent effects and simplify distant movement. Every visible combat target should be hittable. Lower cosmetic cost before sacrificing hit accuracy or attack cues. Profile busy moments on Quest and PC VR separately.

## Before adding another feature

Ask **what will the player actually do with their hands, what changes because they did it, and why would they want to do it again?** Name the mode and the feeling it serves. If the best part fits an existing room, enemy or weapon, try it there first.

Prototype one memorable interaction. Watch a fresh player without coaching. Can they find the target, explain what hit them and recognise the reward? Watch a returning player too. Did they try something different? Record where they laughed, got lost, tired out or wanted another round. Label Editor checks and headset observations separately.

## Keep this note useful

Update this page when an owner decision changes the direction. Add the date, reason and affected brief. Keep exact stats and task lists in their own plans. Update the story reference separately for confirmed lore changes. If an old plan conflicts with a newer decision, flag the conflict and correct the affected plan before building. Never mark a proposal as shipped from this page alone.

**31 December 2026, the Connected Castle** · Owner: "This is our new Adventure direction." So **the four rooms become one castle floor round a courtyard** ([brief](429-Connected-Castle.md), [audit](Connected-Castle-Audit.md), [prototype](Connected-Castle/README.md)). The Knight walks from room to room with both hands full. A door opens only when that room's Seed Piece is picked up, and it seals behind the Knight. Storage to Bedroom comes first, behind a developer switch; the Adventure as it is today stays as the fallback. It changes earlier choices, and these are **the owner's to settle, not settled here**: the 36 m Green Path stays only from the rooftop to the castle and back (22 December: walk it every run, today it is between all rooms), its cloud fishing loses those walks, the walls stay up in a fight, and "preserve shortcuts and the secret early victory" above meets "exactly one forward exit".

**31 December 2026, one single door, and an empty room first** · Owner, on the castle's doors: "we don't need double doors like that, and 2 doors are put next together instead of a set of two door". On the Bedroom: "The next room should be empty when Player comes in, then the runner snowball head (3 5 7) should come first, then the hat table." So **every castle door is one single door in one frame**. And **a castle room is empty as the player comes in: first the runner head (`Pumpkin_3`, `5` or `7`), then the hat table, and the furniture only with the hat**, as in today's Adventure. This replaces two lines of the [brief](429-Connected-Castle.md): the furnished dark room, and hats before any head. Built for the Bedroom (`Pumpkin_5`); it holds for the castle's next rooms too.

**31 December 2026, the castle's hallway, red light and door frames** · Owner: "I want a hallway connect 2 rooms together and door frame for each door. When enemies come and battle song starts, I want the light goes red, dangerous atmosphere. The hallway that connects 2 rooms, make it dark with a few lights hanging on the wall to lead player to go to the next room." And: "Use the hallway as loading and breaking place, when Player walks in the hallway, close the previous room doors, as Player getting closed to the next room, clean all the previous room's stuffs and bring stuffs of the new room out and start, when Player get in the next room, close the door." So **a dark hallway with wall lanterns lies between two castle rooms**, and all loading and clearing happens there. It replaces two lines of the [brief](429-Connected-Castle.md): "No long empty corridors", and looking straight into the dark next room through the open door. **In a fight the room's light is red**, from the first bug to the last. **Every castle door has a frame.** Built for the first two rooms ([prototype](Connected-Castle/README.md)); for now only in the castle.

**31 December 2026, the logo film** · Owner: "I want the Four Twenty Knight come late, after the Knight comes out then the text Four Twenty Knight comes one by one, text by text slam into the screen." So **the title isn't there at the start**. When the Knight is out and smiling, FOUR, TWENTY and KNIGHT slam in word by word ([second version of the film](Knight-Reveal/Final-2/README.md)). The owner confirmed: word by word, not letter by letter.

**31 December 2026, later** · Owner edited the Knight's armor in Blender (shorter ears on the helmet, higher shoulders) and wants it in the game: "I've done edit the knight armour, check and get them in." So the **clean emerald armor with gold edges** is what the pickups, the pause menu's Knight, the guide Knight and the opening's four Knights wear now. The body stays brown, the paint in the game stays matte, and only the logo film gets a shinier copy. From GPT's follow-up, handed over by the owner ([brief](429-Followup-2026-12-31.md), [results](429-Followup-2026-12-31-for-GPT.md), headset test left): direct hits stay the best way to break a roach's shell (an explosion does half, Chain Zap a quarter); red, red orange, orange and coral palms must be easy to tell apart; sacs, threads and shreds wear the same white silk; the Halloween heads look shocked too.

**31 December 2026** · Owner sent four more briefs by GPT to be built, headset test left. **The candy chase heads (3, 5 and 7) take every weapon now**, react, and pay for a clever kill; walking close still works ([brief](429-Candy-Chase-Snow-Heads.md), [results](429-Candy-Chase-Snow-Heads-for-GPT.md)). **A roach whose back breaks flies**: a readable warning, a dive, a moment to hit back ([brief](429-Roach-Wings-and-Candy-Power.md), [results](429-Roach-Wings-and-Candy-Power-for-GPT.md)). **The palm power wears the colour of the sweet eaten most in the run**, white before the first one (same brief and results). **Web shots and cocoons are painted silk**: white from spiders, violet from bees, eyes only on a cocoon with something inside ([brief](429-Web-Ball-Implementation.md), [results](Web-Ball-Evidence/README.md)). Each has its own switch. The 420 logo and its reveal are Blender art only ([brief](Knight-Reveal/Claude-Art-Brief.md)); the armor came into the game later that day (above).

**30 December 2026, evening** · Owner sent four briefs by GPT to be built, headset test left. **The giant snowman gets ice attacks** at Christmas ([brief](429-Snowman-Ice-Attacks.md), [results](429-Snowman-Ice-Attacks-for-GPT.md)): a line of ice, an avalanche that hands the Knight snowballs to throw, a ring with gaps. The owner wants more and more of it, as awesome as it can be; the first three are a trial, the other attacks wait behind switches. **Armor goes on by walking over it, a game over takes every Wrap that wasn't spent, and the six Magic Candies are stronger** ([brief](429-Armor-Wraps-and-Magic-Candies.md), [results](429-Armor-Wraps-and-Magic-Candies-for-GPT.md)). Taking a candy again for a higher rank, and candies from bugs, the Candy Thief, a mini boss, the secret room and the tree, are trials and off. **The cup, two candles and the wall lantern have new models** ([brief](Cup-and-Candles/429-Cup-and-Candles.md), [results](Cup-and-Candles/429-Cup-and-Candles-for-GPT.md)); breaking cups, tipping candles and swinging lanterns are off. **Pass 5** ([results](429-Grips-Pass-5-for-GPT.md)): small pumpkins no longer make new pumpkins without an end, the metal chair is held where it is touched, and no more grip changes for many things at once until the owner has played.

**30 December 2026, fourth pass** · Owner sent [GPT's fourth plan](429-Grips-Pass-4.md) to be built ([results](429-Grips-Pass-4-for-GPT.md), headset test left): what the player takes comes into the hand and is solid at once, also from 10 to 40 cm away (bow, legendary sword, metal furniture, balls, candles, pumpkins). Bat, wooden sword, pillow and candy cane stay where they are when one of two hands lets go. The glove sits on the metal chair's post. The shield's bash was only measured. Waiting for the owner: slim handles for the tool hammer and the broom, now to compare side by side in Play, and whether Bus and Elon car shoot straight.

**30 December 2026, third pass** · Owner sent [GPT's third plan](429-Grips-Pass-3.md) to be built ([results](429-Grips-Pass-3-for-GPT.md), headset test left): a weapon stays where it is when one of two hands lets go (legendary sword, wooden shield, frying pan). The skull gun has a slimmer grip. A weapon pulled in from far is solid as soon as it sits in the hand. Waiting for the owner: slim handles for the tool hammer and the broom, the glove on the metal chair's rail, and whether Bus and Elon car shoot straight. Trials stay out of a release: Grip Trials > Trials Off.

**30 December 2026, second pass** · Owner sent [GPT's second plan](429-Grips-Fairy-Pass-2.md) to be built ([results](429-Grips-Fairy-Pass-2-for-GPT.md), headset test left): the hand that is seen goes to the handle, and the weapon stays where the controller holds it. So no weapon loses reach. This replaces the first pass on the bat, the frying pan, the wooden sword and the wooden shield, and holds for the bow, the Whack mallet, the Infinity Hammer and the skull gun too. Hits of 1 point get their share of the Fairy's strength. Waiting for the owner: slim handles for the tool hammer and the broom, and whether Bus and Elon car shoot straight.

**30 December 2026** · Owner sent [GPT's plan](429-Claude-Intro-Fairy-Grips-2026-12-30.md) to be built ([results](429-Intro-Fairy-Grips-for-GPT.md), headset test left): the snowman in the opening stands on the ground; the Fairy's help at the last boss is stronger (85%, 85% of the health, 7 seconds of 1.35 times the damage); a weapon's handle belongs in the fist that is seen. Changed so far on the bat, the frying pan, the wooden sword and the wooden shield. The other grips wait for the owner.

**29 December 2026, evening** · Owner, after a playtest ([findings](429-Playtest-2026-12-29-for-GPT.md), [built that night](../../docs/429-playtest-12-29-progress.md), headset test left): respect the player. Far fewer boards, never one that says what the player can see, and leave things to discover. The laughing head must really want to hide and be harder to find. No tall shelves in the middle of a room. Whack-a-Snowman needs contact, a bomb that reads as a bomb (no coal) and a smaller stool. The fights and the last boss's challenge are right. After the first victory the Fairy will often save a Knight about to fall in the last boss fight.

**28 December 2026, night** · Owner: the Knight's armor pieces are permanent items of the save slot. Dying and new runs keep them; their armor is whole again in a new Adventure ([brief](../../docs/429-Permanent-Armor.md)).

**28 December 2026, evening** · Owner: in Ball Valley a ball that can't move by itself has no eyes (Peaceful and the crash lane; the balls of Battle keep theirs). The Last Tower is built with slimes from all sides and is on Trial.

**28 December 2026** · Consolidated the owner's Adventure, gate, VR and art direction. The Last Tower now uses slimes to fit Gate 1 and support dense crowds. Actual device savings still need measurement.
