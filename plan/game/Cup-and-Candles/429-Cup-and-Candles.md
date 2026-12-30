# 429 | Knight's cup and candle set

Claude Code implementation brief • 30 December 2026

Work in `K:\Repository\429R`. Place this brief and the accompanying PNG together under `plan\game\Cup-and-Candles\`. Read the project's current instructions and inspect the live assets before editing. The inventory came from an earlier export. All dimensions, costs and gameplay thresholds below are starting targets for testing.

![Approved visual direction](429-Cup-and-Candles.png)

The upper row defines the four silhouettes and materials. The lower row demonstrates colour and lighting. Keep existing room layouts and prop counts. Do not add all four to every table, or modify the books, tablecloth or rooftop.

## 1. Protect current work and establish a baseline

1. Record current branch, HEAD, dirty files and Unity version from ProjectVersion.txt. Respect ongoing grip work, especially HandOnHandle, GentleFarGrab and Grip Trials. Use the active project's normal Unity workflow. Avoid a second Editor on the same checkout. Never reset someone else's changes.
2. Resolve these paths by GUID and confirm which objects the rooftop actually spawns. Inspect nested prefabs, variants, scene overrides, runtime spawners, pooling and PlayMaker object references. Check raw FBX instances as well. Screenshot the current rooftop from the player's eye and above.
3. For each asset record root path, visual child, renderer bounds in root space, floor contact or hanging anchor, pivot, scale, material slots, collision shapes, rigidbody settings, both hand poses, pickup mode, sockets, layers, break callbacks, flame and light transforms, fire tags, sound and pool reset. Record which properties the animation or FSM drives. Identify shared mesh users before making a copy.
4. Locate other uses in both seasons. Keep unrelated props untouched. If any target is missing, trace its replacement by references and document the mapping. Skip only an unresolved target.

| Prefab from inventory | Source hint | Key invariant |
|---|---|---|
| `Assets/Prefabs/BedRoom/Wood_Cup.prefab` | Confirm mesh in Editor | Existing table footprint, open top, natural palm hold |
| `Assets/Prefabs/Light/Candle_Land.prefab` | Candle_Land.fbx | Short table candle, base on tabletop |
| `Assets/Prefabs/Light/Candle_Land_2.prefab` | Candle_Land_2.fbx | Tall stem, safe clearance under shelves |
| `Assets/Prefabs/Light/Candle_Hang.prefab` | Candle_Hang.fbx | Existing upper attachment and lowest clearance |

Inspect `Assets/Prefabs/PlayGround/House_Pieces/House_Candle_Land.prefab` and `House_Candle_Hang.prefab` in that folder. Allow correct inheritance. Update duplicate visuals only if they represent the same props. Check Lair_Candle_Green, Lair_Candle_Hang_Green, Bat_Candle_Holder, pumpkin and skull candles for shared dependencies. Protect their special colours, puzzles and scripting. Do not globally replace an FBX or material.

## 2. Model the family in Blender

Work from copies of the project's own assets. Keep editable source outside Unity's Assets import tree using the existing art convention. Export four clean static meshes into the project's normal prop folder. Match source units, axes, local origin, object names, UV requirements and export settings. Apply transforms only on working copies. Preserve existing UVs when repainting. For new topology author compatible UVs on the new mesh, retaining any required lightmap channel. Check normals, coincident faces, underside and interior from a VR hand's distance.

Use flat-shaded facets, one bevel segment on important edges, no grain or scratches. Prefer one opaque shared atlas or existing vertex-colour material. Reuse the existing clover artwork unchanged. Bake small accents into colour or UVs. No floating decals, fine engraving, glass or bespoke shader unless already supported. Use the same family in both seasons.

| Colour | Suggested sRGB | Use |
|---|---|---|
| Honey / toast | #C47A32 / #8C4924 | Wood faces and recesses |
| Emerald / shadow | #126044 / #093C31 | Foot band, saucer, stem, cap |
| Brass / highlight | #E9A535 / #FFD474 | Lips, collars and bevels |
| Ink navy / edge | #242539 / #414158 | Iron bases and straps |
| Ivory / melted wax | #FFE7B2 / #EFB978 | Wax and drips |
| Amber / core | #FF8528 / #FFF19A | Flame only |

Match the actual Knight palette if it differs slightly. Ratios below describe each prop individually. Fit within measured bounds. Keep the visual height distinction where the existing placements allow it. Preserve base contact or top anchor within 2 mm as an initial check.

### Wood_Cup • target 120–220 triangles

- Build a handleless 8- or 10-sided barrel tumbler with a broad belly. Use approximately 80% of maximum width at the foot, full width halfway up, 85% at the rim. Keep a stable flat bottom.
- Give the mouth a visible gold lip and dark recessed inner wall with a capped inside base. Check the view from overhead and when tilted towards the face. Alternate subtle honey tones across facets.
- Narrow emerald foot band around the bottom tenth. Centre one dark green clover about 25% of body width on the visible front. Rotate the artwork in UV space to face the player in the original placement.
- Grip around the belly. Keep fingers off the lip. Reuse an existing breakable wood setup where available. For a new broken state use 3–4 pre-cut chunky pieces with visible inner faces, no runtime fracturing.

### Candle_Land • target 160–280 triangles

- Stepped octagonal navy base, slim brass bevel, shallow green saucer with gold rim. Keep the silhouette low and stable. Aim for base and saucer together around half of the unlit height.
- A fat ivory pillar with two broad unequal drips, a short dark wick and a small flame. Avoid fine wax ridges. Centre the saucer directly over the foot.
- Check the old grab pose first. Pass 2 logged roughly 7 mm but placed the fist at the candle. Make sure the fingers clear the flame. If needed adjust a local visual hand pose around the lower holder, then retest both hands.

### Candle_Land_2 • target 220–360 triangles

- Reuse the octagonal foot. Add an emerald stem narrowing gently in the middle with broad shoulders, restrained brass collars, a shallow scalloped gold dish and a single taller ivory candle.
- Reserve the middle third of the unlit assembly for the graspable stem. Leave room for the glove between collars. If the live object has height constraints, shorten the stem before moving any room furniture.
- Pass 2 logged 8 mm right and 4 mm left. Recheck visually before changing either grip. A hand must never sit inside the dish.

### Candle_Hang • target 260–440 triangles

- Build from the top anchor down. Use a chunky brass ring with 8–10 segments and a simple four-sided cross-section, emerald cap and two curved navy straps joining a shallow dark bowl with a gold lip.
- Keep the centre open for the short candle. Verify the flame is visible from the main approach and side view. Leave air above it. No glass shell or simulated chain.
- Use the existing mount and keep the ring attached at rest. If detached, the carried object includes the bowl and straps. Fix the break seam at the mount. Do not duplicate the ring on release.

## 3. Integrate visuals first

Start with the cup and short candle in the actual rooftop scene. Check a screenshot before repeating the technique on the tall and hanging versions. Keep the original prefab GUIDs, roots, hierarchy paths, gameplay components, serialized fields and save IDs. Swap MeshFilter and shared material references locally. Keep existing renderer references and overrides valid. Preserve original files for rollback.

- Keep collider geometry where it fits. If necessary use a simple local box, capsule or small compound for the solid parts. Keep the flame outside physical colliders. Avoid concave dynamic mesh colliders.
- Keep original mass, throw scale, layers, grab mode and handedness unless a specific test shows a problem. Do not change shared weapon scripts for these props. Check near pickup, 30 cm and any existing far pickup, cancellation, handoff, release and regrab.
- Align wick, flame, glow and existing light to the new wax top. Reuse existing lit/unlit events. For a new flame use one small faceted emissive mesh with a warm core. Animate gently around the wick using existing shared animation or shader support. No new per-candle realtime lights, shadows, permanent particle emitters or material instances.
- Verify existing unlit candles remain unlit and special lights retain their original meaning. Save an independently reversible visual change before adding behavior.

## 4. Gameplay pass • isolate from the visual swap

Reuse existing behavior first. Where missing, introduce small local opt-ins that can be switched off independently. Enable new behavior in a test setup first. Keep release defaults unchanged for unverified mechanics. Do not create new progression requirements or a second water system.

| Prop | Proposed response | Guard against |
|---|---|---|
| Cup | Grab, throw, break on a hard impact. Start near 3.5 m/s normal impact speed if no shared threshold exists. Play a short wooden crack. | Routine placement, repeated callbacks, duplicate damage or loot. Pool fragments after about 2 seconds. |
| Standing candles | While released, extinguish after leaning over 65° from upright for 0.25 s. One soft puff and at most four brief sparks. | Flicker near threshold, spawn settling, forced ignition on grab, disruption of puzzle states. |
| Hanging candle | Small hits produce a damped swing up to about 15°. A deliberate hard strike can detach an eligible lantern. | Repeated detachment, a permanently active joint on every lantern, clipping into walls, breaking a required room light. |

For hanging swing, reuse the existing pivot or a sleeping local animation, moving visible parts and collision together. On detachment restore ordinary dynamic pickup and throw behavior. Do not change active hand ownership unexpectedly. Reset pendulum, mount, collider, flame, velocity and event subscriptions when pooled. Do not save transient debris or tilt state.

### Rooftop snowball interaction

1. Trace the actual Tree defense fire source, snowball eligibility, droplet lifetime, healing and phase gates. If the existing system is missing, record the dependency and leave this integration disabled.
2. Only register eligible lit candles during Tree defense. Reuse the existing melt radius and timing. If a local test radius is needed, start around 0.2 m from the flame. A held candle must not melt a snowball still held in the other hand.
3. On entry of a valid released player snowball, use the existing conversion call exactly once. Protect against overlapping flames and multiple colliders. Exclude the giant tree fruit, enemy projectiles, quest targets and boss ammunition.
4. Reuse the existing wobbling droplet, pickup, expiry and Tree healing limits. Disable the heat source immediately on extinguish, despawn and phase exit. Confirm zero extra healing from expired or double-hit drops.
5. Preserve an existing reliable fire source even if all decorative candles are knocked over. Keep the Tree barrier, fruit payout and boss transition intact. No new tips, menus or rewards.

## 5. Acceptance and handoff

- [ ] Capture the four items together, front, side, top and held in each hand. Include the original rooftop camera before and after, one dim room at 3 m, and a hanging close-up showing the mount. Confirm no hover, buried foot, wall clipping, missing faces or floating flames.
- [ ] Test each applicable prop in both seasons and representative nested variants. Check both hands, seated reach, quick throw, gentle placement, drop and reuse. Verify the hanging object remains anchored through light hits and detaches once under a strong strike if enabled.
- [ ] Run ten pool or room reload cycles. Check broken cup, fresh cup, tipped candle, relit candle, detached lantern and restored mount. No ghost light, stale grab, missing collider, duplicate event or leftover debris.
- [ ] Test lit versus unlit, two overlapping sources, a held and a thrown snowball, Tree dead and phase end. Check one conversion and one heal at most per valid snowball.
- [ ] Compare identical views before and after for triangles, material count, batches, realtime lights, CPU/GPU frame time and steady-state allocations. Check a dense room and simultaneous break effects. Target no new continuous allocations and no new realtime lights. Explain deviations from budgets. Report actual PC VR and standalone Quest tests separately from compilation and Editor simulation.
- [ ] Inspect the final diff for incidental prefab overrides, global material edits, trial changes and unrelated saves. Keep the visual swaps and new mechanics separately reversible. No release build or publishing required.

Write `plan\game\Cup-and-Candles\429-Cup-and-Candles-for-GPT.md` and a matching evidence ZIP. Include exact changed paths, old/new screenshots, triangle and material counts, grip and anchor measurements, interaction flags and defaults, test matrix with failures and untested devices, and rollback steps. Mark every prop separately as modeled, integrated and tested. Report any missing feature explicitly.
