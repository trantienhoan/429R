# 429 | Make everything play back

Claude Code handoff • Unity PC VR • Both holiday themes

**Goal.** Every reachable thing a player can point to should reward at least one deliberate action. Loose objects should usually be grabbable and throwable. Fixed objects can sing, recoil, bend, reveal a secret, change state or break. Test what the player sees, hears and feels. A collider that merely stops the hand does not count. Keep optional play short enough to enjoy between fights without tiring the player.

## 1. What was checked

429-Prefab-Sample.csv covers 58 selected serialized prefab files from trantienhoan/429R. 16 have direct XR Grab and throw-on-detach markers, 41 have a Health FSM name, and 14 have no directly serialized collider. Groups overlap. This is a sample, not a count of working interactions. A disabled grab, unused FSM, nested prefab, runtime spawner or parent listener can change the answer. Verify current local files before edits. No headset verification yet.

- LairWebsMenu builds visual-only webs and sacs. LairDecor builds vines, holes, scratches and nests. The assembled roach pile has five capsule colliders and PurpleHoleFood. LairSolidRoachEggsMenu documents that solidity was the goal. These are the first places to add reactions.
- The sampled pictures have WallHungProp, a body and Health. WallHungProp.Drop releases constraints and can enable an existing grab. It does not create a missing grab. Check hanging, falling and floor states separately.
- PlaylistPlayer already supports punch-to-skip. Wood_Box includes BoxBomb. Check the armed state before adding any joke or throwable behavior. DecorGiftBoxes and BreakableDecor already give Christmas props real interactions. Test them first.
- BreakableFurnitureMenu, SmallPropsBalanceMenu and ThrowWeightMenu establish differentiated weight and durability. Reusing their settings protects the feel of throws and furniture. Avoid batch-running them over local edits.

## 2. First implementation • Five musical eggs

Included Assets/Fun429 contains prototype code and an original mono bloop. No existing asset has been edited. First use a separate test scene or disposable instance. Preserve the active developer's changes. Read project instructions, branch and diff. Ensure Game.Combat is accessible to these scripts. Use Unity-generated .meta files and commit them alongside the assets only if the project owner asks for a commit.

1. Copy Assets/Fun429 into the local project's Assets folder as Assets/Fun429. Compile in the project's current editor. Instantiate Assets/Prefabs/Lair/Lair_Roach_Eggs.prefab in a test scene with the game's player rig and combat dependencies. Leave the shared Lair_Egg_Sac source alone.
2. Add EggNotes429 to the pile root only. Assign Bloop429.wav to Bloop. EggNoteContact429 is added automatically to the five capsule children at runtime. No new Rigidbody or collision layer. The script skips an unexpected layout and logs a warning. Investigate instead of forcing attachment.
3. A valid Fist.Landed contact, or HeldThings.ByPlayer collision at 2.5 m/s or above, hides the contacted egg renderers and disables its collider. Five rising pitches reward finishing in any order. The single voice deliberately replaces its previous note. Multiple contacts can pop adjacent eggs. Each egg pops once. No XP, candy, damage, enemy spawn or campaign flags.
4. Test fists, both hands, a gently dropped book, a deliberately thrown book, a swung tool, an enemy bump and an untouched pile. Confirm the correct egg disappears and an inactive egg cannot be hit again. Test whether one throw sweeps the whole pile too easily. Check for duplicate haptics, overlapping hit sounds and static batching. Confirm the room's purple hole cleans up an intact, partially popped and invisible empty root.
5. Test pause and resume after two pops. Three must remain. New instances start fresh. If the game pools this pile, wire ResetForNewSpawn() once on a genuine new spawn. Do not call it every OnEnable. Check Christmas swaps cannot restore popped renderers. Verify the pile is reachable without leaning down to the real floor. Include a table-height example or allow a ranged hit.
6. After passing tests, apply only to the pile prefab and make its local builder preserve the component and clip on refresh. Test twice. To remove, revert that addition and any spawn hook before removing Assets/Fun429. The runtime helper components disappear when Play Mode ends.

## 3. Complete the local audit

- [ ] Inspect the active game scene, room kits, both themes, adventure variants, gates, special stages, Dreamland if present, prompts and runtime spawned decorations. Scan nested prefab instances with Unity APIs, then inspect actual play states. Group by visible object, not by screw, collider or mesh. Check the same object in different states.
- [ ] Record prefab GUID, room, theme, owner, active interaction, visible response, grab and release states, cleanup, test result and suggested fix in docs/429-object-coverage.csv. Mark each as verified, missing, blocked or unreachable scenery. Resolve every reachable missing item. Record any deliberate exceptions with a reason.
- [ ] For every visible surface test tap, grip, pull, throw at it and strike. At least one reasonable gesture must work. A handle promises a pull. A ball promises a throw. A button promises a press. Give feedback on the first successful contact. Never require repeated hard swings to discover a joke.
- [ ] Verify no behavior is supplied elsewhere before adding scripts. Trace PlayMaker events, tags, XR interaction masks, subcolliders, attached bodies, hand ownership, layer matrix and theme replacement. Preserve existing health, drop and room-complete owners. Use Unity APIs for serialized changes. Do not bulk-add XR grabs.

## 4. Build these toys in order

| Priority and object | First response | What players discover |
|---|---|---|
| P1 • Lair_Web_Strand, Sheet, Round and Corner | Flick a strand to pluck a note and bend its visible mesh | Different lengths play different pitches. A deliberate pull or strike snaps it into a short puff. Use a small hit target that never blocks teleport |
| P1 • Lair_Bug_Hole and Claw_Scratches | Knock and hear something knock back. Trace a gouge to leave a brief glow | A second knock makes two eyes peek out. Throw a book at the hole and the eyes duck. No real enemy |
| P1 • Lair_Wall_Vine and Growth_Chart | Tug a leaf and it springs back. Tap a height mark to slide a pumpkin marker | The vine sneezes leaves on release. The chart makes a squeak that changes pitch with height |
| P1 • Nests, egg sacs and jar huddle | Pluck a loose egg or lift the glow jar | Nearby sipping pumpkins lean after the jar, then fall over. Use a dedicated prop egg, keep combat eggs separate |
| P1 • Pictures and banners | Tap to tilt the frame or flap cloth. Pull a loose corner to detach with the existing drop path | Catch and throw the frame. Preserve its existing break, puzzle, texture, holiday and wall-removal behavior. Test pictures 9 and 10 individually |
| P1 • Books, cups, chairs, boxes | Keep current grabs. Open a book with its use action or tap a cup with a tool | A hard book hit makes a paper burst. Hit a cup with a tossed book for a bell note. Let players stack chairs without wobbling the physics root |
| P2 • Radios, clocks and mats | Retain punch-to-skip. Make the radio face dance for one beat. Tap the clock to spin its hands | A thrown clock rings on landing. Tap the whale mat to hear it sing. Never move the player, teleport plane or floor collider |
| P2 • Sofa, bed and fireplace | Cushions compress under a hit. Toss a loose prop onto the seat | Bounce the prop gently once per landing with a speed cap. A fireplace coughs soot when hit. Exclude players, enemies, held items and quest objects |
| P2 • Rooftop, new crests and gates | Knock a stone for a hollow note. Cauldron bubbles, gloves spar, valley snowball spins | Hit the three crests to play a tiny chord. Locked gates respond without unlocking. Knock the seal for a pulse without planting. Mark route edges with brief local light ripples |
| P2 • Seasonal trim and special stages | Ring bells, shake stockings, swat hanging lights, tap ropes and spin signs | Snow falls off struck trim. Ropes twang at different pitches. Keep snowman faces, score targets, jigsaw pieces, challenge timers and stage triggers under their current owners |

**Three combinations worth keeping.** Throw a book through a web and into an egg for a pluck followed by a pop. Knock a picture loose and catch it before it lands. Toss a cup onto a sofa and try to land it in a basket. Make each possible with a gentle movement. No extra menus, scores or mandatory rounds.

## 5. Rules for implementation

- Give architectural surfaces local feedback through an existing hit point, surface material or short sound. Never detach structural floors, cliffs, teleport anchors or load-bearing gates. Let distant clouds react to a thrown object crossing the edge with a tiny ripple at the boundary. Avoid simulated physics across the sky.
- Favor existing Fist.Landed, HeldThings.ByPlayer, EnemyHitDamage, weapon handling, WallHungProp and Health routes. One owner per action. Deduplicate simultaneous fist and collision events. Separate a resting object, player throw, enemy projectile and pickup. BreakOnThrownHit already illustrates how to preserve damage ownership.
- Keep story items recoverable, prevent a held object being destroyed under an XR selector, and handle hand swaps, wall removal, purple-hole cleanup, theme reload, death, replay and checkpoint restoration. Restore a prop only at its intended lifetime boundary. No reward duplication or farmable decor.
- No forced head or camera motion. Use soft haptics only for the initiating hand. Keep sound local with cooldowns and a voice limit. Favor simple hit proxies, sleeping physics, event-driven reactions, pooled debris and existing effects. Leave static architecture static. No new always-on lights or per-object polling.
- Compare the same headset build before and after with many props, both themes, rapid throws, gate return and a room teardown. Record CPU/GPU p95, physics time, active bodies, allocations, dropped frames and peak audio voices. Look for orphan colliders, drifting held objects, stuck doors and duplicate subscriptions after ten resets.
- Test with new players for 60 seconds without instructions. Record the first five objects each tries, every unanswered gesture and anything they choose to repeat for fun. Fix the most frequently ignored gesture first. Keep a joke if players repeat it voluntarily.

**Deliver** a playable first room, coverage log, remaining rooms in priority order, files changed, before/after clips, measurements, rollback and outstanding headset tests. Preserve other developers' changes. Do not publish or push.
