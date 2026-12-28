> Reference copy • [Open current project source](../../docs/429-Runner-Rescue.md). If the files differ, use the current source.

# 429 | Keep the laughing snowball in play

Claude Code, fix accidental advancement when the laughing room objective spawns outside, falls or gets stuck. The same gameplay prefabs wear Halloween and Christmas models. Preserve both. This supersedes the old instruction to kill a lost stage pumpkin. Scope the change to active room objectives, excluding other pumpkins, thrown snowball ammo, playground, minigames, bosses and ordinary fall damage.

## What the source shows

Paths below are relative to Assets/Scripts. Reproduce with development logging before edits. This is a static audit, not a captured failure.

- Assets/Prefabs/Items/Breakable/Pumpkin_0, 1, 2, 4 and 6 use PlayGround/RunAwayPumpkin.cs. They already try to get back inside. A failed blink can reach FallEdge.RunOut. Pumpkin_3, 5 and 7 use Locomotion/LostOutOfRoom.cs. It checks roughly every 0.25 s for a 2.5 m drop, edge coverage or time behind a wall. Failed rescue sets done and calls RunOut.
- Rooms/StagePumpkinRescue.cs refuses after 17 s, four saves, a grab within 3 s, current holding, missing safe spot or HP below its sampled baseline. Even one earlier hit can remove protection. A failed search is treated like permission to kill.
- Locomotion/FallEdge.cs can fall through from TrySave to Lose and RunOutOfHealth, setting health to zero. Suppressing EXP does not protect stage progress. Check the earlier Kept name branch too.
- Adventure/Encounter.MakePumpkin instantiates at the requested point plus 0.1 m and disables RunAwayPumpkin for a caught target. Awake installs rescue but its normal runner correction no longer ticks. Preserve that stationary state. Trace both this path and classic room spawns, including PlayMaker.
- Adventure/RoomSets.cs currently treats a missing pumpkinBool as success in the room action's OnUpdate and OnExit. Audit live bindings and intentional exceptions. This is a separate risk, not proof of the reported incident. Trace the Health FSM, break flag, GAMESTAGES transition, wave, seed and payout independently.

## Recommended rule

**Getting lost costs zero HP and grants zero progress.** Return the same living target at its remaining HP, even if the Knight hit or threw it earlier. Only the normal valid destruction of this room's objective advances the chase. Preserve genuine player damage including fists, weapons, throws, explosions and intended chain reactions. A legal lethal hit before the fall counts once. Mere contact, age, lost tracking, timeout, out-of-bounds cleanup and destruction on scene unload never count. Keep the existing puzzle timeout that reveals the target separate from defeating it.

## Implementation order

1. Identify the objective by room ownership and instance generation, never by mesh or name alone. Bind before the first physics step. Record requested and actual spawn, room, variant, reason, age, held state, HP, recovery result and break event once per transition in development builds.
2. Validate spawns before enabling interaction and physics. Keep authored hiding spots that are valid and accessible. Check active room footprint, floor support, collider clearance, walls, edge volumes and reachable approach from the playable area. NavMesh.SamplePosition alone can land across a wall. Respect valid puzzle heights and stationary reveals. Cache one tested fallback near the room's playable centre plus alternates clear of furniture. Refresh after layout changes.
3. Replace the ambiguous rescue bool for protected targets with explicit outcomes such as NotObjective, Returned, Pending and AlreadyDefeated. Only NotObjective may fall through to generic loss. Route all three callers and any other direct kill paths through the same decision. Do this before setting done, hiding, dropping, destroying, zeroing HP or emitting break events. Exclude held targets from relocation until released. Deduplicate overlapping edge callbacks and deferred cleanup. Remove age, hit history, recent grab and save count as reasons to kill.
4. For walking runners with a valid path keep existing walk-back. Immediately relocate if spawned outside, falling or unreachable. Maintain an independent lightweight check for caught targets even when movement is disabled. Reuse the safe landing calculation, clear velocity, obsolete path and outside timers, update height baseline, preserve HP, objective ID, theme and original movement state. Never instantiate another live copy or reset the puzzle.
5. If no random spot works, use a revalidated authored anchor. If all fail, suspend the fall safely and retry at bounded intervals while the room finishes building. After 2 s use a reserved clear recovery pad on supported floor, independent of NavMesh for a stationary target. Validate a reachable pad for every layout before enabling that layout. If the entire room is invalid, rebuild only the current objective area with the same HP and progress, log the fault and retain a retry path. No infinite hidden wait or automatic success.
6. Reuse the smoke puff and a small visible wobble. After a second escape within 10 s, put it in a visible safe spot, briefly stop escape movement for 1.5 s and allow immediate hits. Keep a caught target caught. Avoid a laugh on every rescue. Aim for 2 m from tracked player when space permits. Never teleport into hands, head or scenery.
7. Verify only the bound room's genuine break is accepted once. Validate required PlayMaker bool names in Editor. For missing bindings use a verified objective break callback or repair the mapping before play. Keep quit, restart, death and intentionally objective-free stages separate. Do not grant rewards from cleanup or skip a required wave.

## Acceptance tests

Run classic and shortened Adventure, both themes, mobile and caught variants. Force spawn behind a wall, above an edge, below the floor, inside furniture and on an isolated NavMesh island. Repeat at age 25 s, after one hit, immediately after release, and for six consecutive escapes. Block the first anchor and simulate delayed NavMesh. Check two overlapping edge triggers, lethal hit on the edge, quit during recovery, room restart and old callbacks after the next room loads.

Pass when a hands-off player cannot advance the chase, HP never changes from rescue, exactly one target remains reachable, legal final hits progress once, rewards and seed timing remain unchanged, and unrelated objects still fall normally. Run at least 20 seeded spawn checks per affected room and log any invalid initial placements. Return before/after traces and one clip of a damaged snowball returning and then being finished by the Knight. Report any untested cases.
