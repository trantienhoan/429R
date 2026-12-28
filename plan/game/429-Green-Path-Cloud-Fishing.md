# 429 • Green Path | Catch a candy on the way

Claude Code implementation brief · 25 December 2026

Keep the 36 m transition. A pumpkin fish swims through the clouds, leaps beside the bridge and tosses the Knight a wrapped candy. Grip it in time or watch it sink. The player can ignore everything and reach the next room normally. No score, gates, warnings, extra menus, penalties or waiting. No need to catch the fish itself.

## 1. Protect the transition

Read CLAUDE.md and docs/429-Story.md first. Check current changes and Unity ownership. This is a design proposal for ordinary adventure exit hallways only. Preserve the in-room trail, story, ending, gate games, Dreamland, save schema, existing comfort options and all normal rewards. No changes to the Fairy's story state. Keep new behaviors independently switchable with a fallback to the original ride.

Local inspection at 67392891 plus working files

- Assets/Resources/Green Path Settings.asset has hallwayMin and hallwayMax at 36, roomReach 12, roomChangeAt 0.7 and readyAnyway 90. Assets/Resources/Adventure Settings.asset has directGreenPath off. GreenPathSettings.cs supports a shorter direct route. Leave both configurations intact.
- Assets/Scripts/Story/GreenPathRun.cs builds a 36.35 m hallway for a 36 m setting. GreenHallway.PortalBack is 1 m. WalkedShare includes the in-room path in both numerator and denominator. PlayerOut also requires a formed hall, player on it and sufficient distance from room centre. Never schedule encounters assuming the room always changes at 25.2 m.
- Trace StoryGreenPath.cs and StoryGreenPathWait.cs under Assets/PlayMaker Custom Actions/Story. Preserve Release, PlayerOut, RoomReady, teleport locks, exceptional recovery and watchdog. Never set RoomReady yourself. The new component cannot block completion.
- Assets/Prefabs/Story/Green_Hallway.prefab is 1.6 m wide. Arrows begin at 0.8 m. Carry can start at local z 0.4 m once Formed. Inspect GreenHallway.cs, GreenPathMenu.cs and GreenPathDarkness.cs. Keep the new art visible as part of the existing hallway darkness treatment. Verify visibility during BlackOutBehind. Respect fade and cleanup. Avoid global lighting changes.

## 2. First build a faster hands-free ride

Measure the current and proposed times on the same route. Keep formation speed at 8 m/s initially. Change only automatic forward carry. Preserve the existing XR origin, CharacterController, vignette, manual input and pause paths. Never move the tracked camera, steer the player's gaze or use a moving collision platform.

| Parameter | Reviewed baseline | First trial |
|---|---:|---:|
| Entry | 1.1 m/s immediately | Ease from 0 to 1.35 m/s in 0.5 s |
| Ramp | Quadratic over 10 s | Smoothstep over the next 7.5 s |
| Top automatic speed | 5 m/s | 5 m/s |
| Approach | Brake mainly over last 2.5 m, floor 1.1 m/s | Start about 4.2 m out at top speed, taper to zero |

Let S be smoothstep from zero to one with clamped input. Trial target speed in m/s is 1.35 × S(t / 0.5) + 3.65 × S((t − 0.5) / 7.5). Limit it to sqrt(2 × 3 × remainingForwardMetres) with remaining clamped nonnegative. Clamp travel per frame to remaining distance. End automatic carry inside arrival tolerance. Preserve the zone's own detection and recovery. Disable reverse tugging on overshoot only after confirming players cannot get stranded, including lateral offsets. Keep a smooth lateral dead zone, narrowing gradually near the end, and never centre the player against a deliberate reach. Avoid flickering the comfort vignette with head sway. Preserve the off-path reset. Do not stack a second mover on top of Carry.

Simple forward-only simulation at 72 and 90 Hz gave approximately 12.9 s baseline and 10.8 s trial, starting at z 0.4 and ending within 3 cm of z 35.35. Excludes bridge formation, stick input, room loading, portal trigger and fade. These are estimates. Verify actual values and runtime prefab overrides. Log formed, carry start, PlayerOut, RoomReady, zone entry and teleport start in development builds. If faster travel exposes visible waits or loading hitches, tune the ramp back first. Leave room cleanup order and safety checks intact.

## 3. Give the clouds life

Reuse the visual mesh, colours, fins and tail from Assets/Dreamland/Prefabs/Dream_Catch_Pumpkin_Fish.prefab. Inspect Assets/Scripts/Dreamland/DreamFish.cs. Its DreamCatch dependency handles pond and hand behavior. Use a lightweight visual-only instance for the bridge. Do not bring fishing gameplay, pond logic, rigidbodies or island managers into the hallway. Use the current cloud surface as the reference. Check it is actually visible here, because the room cloud sea may disappear on teardown. If needed, use two small local opaque cloud tufts below the outer edge, faded with the hall. Never instantiate the whole island or a second full cloud sea.

Example 36 m trip, using hall-local forward progress toward the portal

| Position | Player experience |
|---|---|
| 0–4 m | Clear view of the arrows and exit. No pickups yet. |
| 4–7 m | A little orange fin cuts through the cloud beside the bridge. A soft directional plop announces the side. |
| 7–13 m | The fish leaps outside the rail. One candy arcs gently inward and glides alongside the free hand. |
| 16–23 m | A second fish swims on the opposite side. It offers a second chance only if the first candy was missed. |
| Final 7 m | Keep the view clear for braking, loading and teleport. No new pickups. |

Jitter the first side and timing slightly between trips. Use a low rolling dive, occasional paired leap or small golden fish as cosmetic variations. Keep paths below the horizon, never across the face. Avoid flashing and loud failure sounds. Fish have no collisions or damage. No automatic rotation or mandatory reaching. If a short route is enabled, skip pickups when there is insufficient runway. Use actual remaining distance and speed, not only clock time. Skip a late window rather than spawning two at once.

## 4. Make a fast grab fair

- Aim for one normal candy maximum per eligible crossing, at most two attempts. Preview its colour for about 0.8 s before it reaches the catch region. During a roughly 1.2–1.5 s window, let it travel almost at player speed. At 5 m/s a stationary item crosses a 0.5 m grab zone in only 0.1 s. Use a bounded glide trajectory anchored to the hallway, with forward speed based on measured progress, and a firm timeout. Never glue it to the hand or follow a missed grab.
- Start tuning at 25–35 cm to one side of the player's projected centre and 30–45 cm ahead, about 35–45 cm below tracked eye height. Capture a comfortable seated or standing target just before the toss. Constrain it inside the bridge and outside mouth reach. No need to lean over a rail or lunge, even with one hand. Prefer the free side. If both hands are occupied, let the fish swim by and try again later. Never unequip anything.
- Require deliberate local XR selection with a free hand. Do not grant for overlap, head contact, ray selection, a nearby held weapon or passive candy collection. Test both hold and toggle grab settings. Give a brief haptic response and small chime after successful selection. On timeout the candy dips back into the clouds. No loss message. Pause freezes the timer.
- Use a single lightweight moving pickup proxy with no reward scripts, collision damage or world physics. On a valid grip transfer exactly one real existing candy through the game's normal XR selection flow. Confirm the same hand owns it before committing the catch. If handoff fails, remove any unowned item and release the reservation safely. An alternative is a real candy with consumption, stash and break interactions suppressed until a valid grip. Never run both approaches. Ensure no handoff can auto-eat or duplicate the item.
- Inspect Assets/Scripts/Inventory/CandyKinds.cs, the real XRGrabInteractable and EatCandyBuff on Assets/Prefabs/Items/Breakable/Candy_1.prefab, mouth handling and StashableItem. Use CandyKinds.Numbers (1, 2, 4, 5, 7, 8 at review) and the existing colours and effects. Exclude retired 3 and 6. Use one rolled type for both attempts. Let the player eat or stash it normally. The catch itself grants no buff, heal, wrap, coin or seed. Do not award permanent upgrades. Check how often extra candy changes run strength before widening rollout.
- Track per-transition pending, claimed, expired and highest progress on the live exit run. Carry the state across a reroute or hallway recreation. Reset only on a genuinely new transition. Guard simultaneous hands and repeated events. Once claimed, dropping the candy does not grant another chance. No farming by walking backward, pausing, switching slots or repeatedly stepping on the arrows.

## 5. Loading, ownership and Quest budget

Use one small controller owned by the exit run. Prewarm at most two visual fish and one offer proxy outside the busiest room swap. Reuse materials and existing effects. No new real-time lights, water simulation, per-frame scene searches, per-frame allocations or physics fish. If profiling shows contention, skip the second fish or effects before compromising loading. Keep gameplay audio and portal cues audible.

Unclaimed items belong to the transition. Cancel them on teleport, abort, death, slot switch, teardown or lost hall. A successful grab belongs to the normal player item lifecycle. Verify it survives old-room cleanup and teleport, can be eaten or stashed once, and does not persist into another save. Do not parent held items under the departing room or the fish. Verify the cleanup path for dropped real candy. If held-item transfer is unreliable, ship the cosmetic fish and speed separately with candy disabled until fixed.

## 6. Acceptance and rollout

1. Capture baseline, implement carry only, then fish only, then the pickup behind a separate toggle. Checkpoint each pass. Verify setup menu regeneration on a copy.
2. Test both exits, every eligible room, route changes, short configuration, slow loads, paused loads, walking backwards, manual sprint, overshoot and stepping off. No locked portal, blank next room, surprise backwards pull or lost progression.
3. Miss both, catch first, catch second, grab with two hands at once, enter with both occupied, release immediately, eat, stash, cross while holding and restart mid-offer. Check one real candy maximum and no effects on miss. Confirm no menu, economy or tutorial changes.
4. Compare 10 normal transitions before and after. Record travel time, time waiting for RoomReady, peak CPU/GPU frame time, GC, dropped frames, active objects and candy count. Check native Quest and PC VR when available. Mark untested devices pending. Ask the owner to assess comfort and catch reach with both hands and seated play. Widen the glide window before making the player reach further.
