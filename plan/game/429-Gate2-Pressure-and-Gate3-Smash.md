# 429 | Gate 2 and Gate 3 • playtest direction
28 December 2026 • Claude Code handoff for a separate pass after the current tests. Proposed trial values only. Keep a baseline. The owner has not played the current Gate 2 or Gate 3 in VR.

## Gate 2 • A real opponent for a returning player

Keep the full 180-second Fight Club, its per-rival records and existing two-card layout. No compulsory breaks. Boxing Arena keeps the five specialists and a three-down Champion. Leave the Living Room bonus, Free Play, drawn-face standalone fight, Adventure stats and unrelated difficulties unchanged. Preserve a selected custom face in Gate 2.

### Reference and diagnosis

Review D:/Movie/StreamingHere/2026-12-28 00-07-35.mkv at 13:19–13:46 and 31:41–32:13. These are two Living Room Expert bouts. The owner closes on the head, sends follow-up punches and re-engages as soon as the boxer is upright. Claude's report gives 20 and 23 hits in roughly 24 seconds each. That is 0.83–0.96 landed hits per elapsed second including down time. This is a lower bound on throwing pace. Do not treat landed hits as attempts or as a measured hand velocity. The drawn face fight on the shorter recording is another ruleset.

Assets/Scripts/Bonus/SparringRound.Club.cs applies club.tougher only before the final rival. Assets/Resources/Gate Games.asset has arenaTougher 1.5. The first five get it, the Champion and the only Fight Club rival do not. The Champion does have three downs. Keep his total health in mind. The precision counter rules in PumpkinBoxer.LivingRoom.cs are scoped to the Living Room. Inspect actual Gate 2 hit logs before assuming those rules apply.

### A. First prototype • Expert Fight Club versus the Brawler

1. Log both sides for three full baseline bouts. Count committed punches, landed punches, clean counters, guard contacts, canceled wind-ups, time to get a punch out after standing up, time between knockdowns and player-only streaks. Exclude greetings, rebuilds, pauses, out-of-range intervals and duplicate glove contact. Use separate counters for pressure and accuracy. Capture 10-second windows. Save a real owner baseline in the same mode before declaring parity.
2. Add a Gate 2 Expert policy separate from Living Room Terms. Try 1.50× the base Expert daze threshold on the solo rival, 1.65× on Arena specialists and 1.25× per Champion down. These are replacement factors after DazeTimesFor, never multiplied by the existing 1.5 again. Compare isolated changes with the same opponent. Keep normal damage to the Knight initially.
3. Reward precise hits. Double daze once during a real wind-up, throw or successful parry window. Ordinary open, greeting, stepping, recovery and taunt states give normal daze. Preserve the Clown's deliberate laugh opening. Count a single physical punch once. Check how frequently counter hits currently interrupt every wind-up.
4. After two same-line head attempts in quick succession, raise guard and offer a body opening. On a blocked follow-up respond with a readable short jab or a step-and-hook. When pressured against the edge slip laterally into clear space. Never cancel an already earned knockdown. Avoid perfect blocking, unavoidable counters, input reading and forced damage. Use only observed previous actions. Keep established minimum telegraphs and hit recovery. Alternate hands and target heights. Do not chain stagger on the player.
5. Start aggressive in minute one. Minute two adds learned guard changes. Minute three adds mixed combinations and feints. After a rebuild get back into stance promptly. Let a player with a good parry interrupt. Preserve the existing Clown, Wall, Rabbit, Brawler, Trickster and Champion manners in PumpkinBoxer.Manners.cs. The Rabbit can lead with quick pairs, the Wall answers blocks, the Brawler pressures through short combinations. Rotate the Champion as implemented.
6. Test for an Expert who initiates about as many committed attacks as the owner over the same in-range active time. For the Brawler aim for parity or slightly above over a full fight, with enough separation to read each blow. Slower specialists can force defensive decisions through feints and movement. No live matching of missed frantic swings. Watch for long stretches where the player free-hits without defending. Compare rates alongside KO counts. A durable opponent still has to swing back.
7. Keep the 180-second KO result and the two-second rebuild as the baseline. Check whether stronger opposition makes existing Clover Coin tiers or personal records unattainable. Preserve legacy records. Report before changing rewards. Do not use the Living Room 55–75 second match goal here.

### B. Metal bucket

Give Expert opponents a dented steel bucket tipped back above the eyebrows. Broad folded rim, two chunky rivets, simple painted stripe matching the gloves and a tiny embossed clover. Flat blue-grey metal and warm highlights. Champion gets a gold rim and keeps the crown silhouette. Fit on Body/Head, check each rival at both eye heights, body sway and extreme head knock poses. Preserve eyes, face drawings, attack tells and hitbox. Reuse existing accessory slots where compatible. Build a lightweight visual from project art if the paint bucket reads like plastic.

On clean head contact give the rim a short kick and existing metal sound. Add one dent at medium daze and another before knockdown, then pop the bucket off on a KO. Refit on rebuild. Keep the effect pooled and non-damaging. The helmet communicates the new toughness. No extra invisible armour multiplier or second health bar.

## Gate 3 • Fast, easy-to-understand destruction

Focus on Ball Valley. Leave Snow Bowling intact. Prototype the changes inside Peaceful behind a setting, preserve its original precision setup and records for rollback. Keep the two Gate 3 cards. Do not add a rules board or mandatory gesture. Keep Battle available.

### What is already there

BallValleyGate.Club.cs clears tree and rock counts for Peaceful and uses six balls with no clock. Its pocket logic can return uncredited balls. BallValleyPlayer.cs already supports a charged two-fist dash, ball knockback and prop damage. Props.cs has breakable trees and boulders. Check runtime settings and confirm which contacts actually call damage for the XR player. The code defaults for dash are 12 m/s for 0.35 s, about 4.2 m per dash. Measure live values before increasing speed.

### First ten seconds

Start facing a wide loose cluster of colourful balls and a thin line of stacked gift boxes beyond them. Give the player a clear run-up. A direct rush scatters the balls. One smashes a wooden fence, another knocks a snowman apart, a third disappears into a cheering cave. A trail of breakables curves toward the next crash. No need to stop and line up a shot.

1. Restore selected field props for the new Peaceful variant. Add lightweight smashable walls, barrel rows and giant snowmen in two or three broad curved lanes with visible gaps. Keep the central spawn, six cave mouths and sightlines clear. Use seeded layouts and change arrangements on replay.
2. Make ordinary forward movement sufficient to smash soft props at speed. A dash should plough through a row rather than stop at the first prop. Retain the existing fist dash as an optional power move. Test an accessible single input for boost only if free in this context. Start by improving momentum retention before increasing top speed. Disable hostile damage, forced launches and aggressive pursuit for this variant. Do not force acceleration, camera spin or artificial shake. Respect locomotion settings and stop safely at rims.
3. Use a simple objective. Clear six balls by any means. In this variant credit direct hits and player-caused chains without an expiry puzzle. In the hands-on prototype accept every ball that enters a cave after play begins. No spit-back here. Prevent idle auto-clears with stable spawns and require meaningful player action for rewards. Show a fun smash count as a secondary stat. No penalties for extra strokes. Preserve original Battle and legacy bests. Keep payment once per valid completion.
4. Give the next crash a payoff. Try a short dash cooldown refund on the first smash per dash, no automatic acceleration. A big chain triggers an existing celebratory effect. Spawn replacement props only beyond the current play area of the player, never directly in their route. Pool visual fragments and limit moving debris. Avoid dozens of physical colliders per break.
5. Playtest whether players discover the fun in the first ten seconds without reading anything. Measure time to first crash, chained breaks, forced stops, accidental falls and voluntary replays. Test seated and standing, both themes, repeated restarts, comfort and performance. Verify no change to campaign valley, Gate 1, boxing, saves or other modes.

## Order

Finish current tests. Record the existing settings and gate-only baselines. Prototype Expert Brawler first and one Valley crash lane second. Compare in headset before expanding to all rivals or the full field. Report actual findings separately from these trial values.

## Gate 3 local scores • source update on 28 December

The current source implements live points and a TOP 3 toggle at results. Preserve this when adding breakable lanes. FreePlayBests.WinterRanks reads one best per valid slot within the current profile. The RESULTS toggle returns to the same receipt. Battle uses fastest win, with assisted wins separate. Bowling uses points by lane count. Peaceful retains fewest strokes and adds points stored outside the sport.valley time keys. Each credited pocket earns 100 plus 50 per consecutive pocket within 4 seconds. Six singles give 600. One chain of six gives 1,350. The first suggested target is 750. No time limit, new currency or external uploads.

Unity compiler and isolated score/rank logic checked. Still test in Play Mode and headset. Complete Peaceful, press TOP 3 and RESULTS repeatedly, confirm no repeat payout, check AGAIN, slot switching and deletion, both Battle variants and all lane counts. Check text fit from seated and standing positions. Future destruction bonuses should use a separate versioned key if the maximum score changes.
