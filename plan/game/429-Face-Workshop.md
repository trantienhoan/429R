> Reference copy • [Open current project source](../../docs/429-Face-Workshop.md). If the files differ, use the current source.

# 429 • Face Workshop
## Claude Code implementation brief

You are implementing this feature in the local 429R Unity repository. Build it, integrate it, test it and document it. This brief covers every pass. The first playable version is a milestone, not the stopping point. Continue through the remaining passes without asking for approval of routine engineering choices. If context runs low, checkpoint your work and resume at the first unfinished item.

**Player promise** — Draw a ridiculous face, watch it wrap onto a snowman, then put on your gloves and fight the character you just made. Return to the same drawing, give it angry eyebrows and challenge it again. Saved drawings can also appear on compatible enemies.

**First acceptance test** — From the starting rooftop, make a one-eyed opponent with an off-center smile. Save, fight, land a hook, exit, restart the game and fight the same face again. The asymmetric smile must remain on the same side at every step. No story progress, lost health or duplicate rewards.

## 1 • Start here

- [ ] Read local instructions, check git status and Unity version, preserve unrelated work. Review the local versions of the files below before editing. GitHub reference reviewed at 74c6b17f. The local project is authoritative. Do not run broad theme regeneration as a shortcut.
- [ ] Create docs/face-workshop-progress.md. Keep it compact. For each pass record status, files touched, editor steps, tests actually run, pending headset checks, blockers and exact next action. Mark source inspection, compilation, Play Mode and headset verification separately. Never claim a headset result from code alone.
- [ ] Check whether Dreamland or standalone sparring practice exists locally. Reuse compatible code if present. This feature must work independently of those projects. No dependency on a new arcade hub, paid plugin or network service.
- [ ] Capture before-state screenshots or observations of one ordinary random snowball, all seven boxer states and the Halloween boxer. Inspect the active build scene, prefab overrides, shader properties and XR input configuration. Confirm which objects actually spawn.

### Repository map

Paths starting with Scripts are relative to Assets.

| Inspect | What to preserve |
|---|---|
| Scripts/Themes/Editor/ThemeSnowFacesMenu.cs | Editor builds curved mesh patches, removes old features on selected snow models, and registers theme swaps. Its Patch method maps UVs to one of 16 cells. Keep this editor code out of player builds. |
| Scripts/Themes/RandomFace.cs | OnEnable assigns MeshFilter.sharedMesh and avoids repeating the last atlas pick. A custom binding must have one clear owner and survive pooling. Original mode must follow the existing behavior. |
| Themes/Christmas/Textures/Faces/Snow_Faces.png, Themes/Christmas/Materials/Snow_Face_Mat.mat, Themes/Christmas/Models/Faces/Snow_Face_Patches.asset | Stock 4×4 sheet, shared cutout material and meshes. Preserve assets and GUIDs. Source uses _BaseMap, conditionally _MainTex and a cutout threshold of 0.5. |
| Prefabs/Bonus/Sparring/Pumpkin_Man.prefab | Look under Body/Head/Jiggle/Faces/Face_*/Snow_Face_2D. Check all inactive children too. Ordinary snowballs use Snow_Face. |
| Scripts/Bonus/PumpkinBoxer.cs | ShowFace toggles Fight, Taunt, Hurt, Tired, Crazy, Scared and Dizzy. Keep FaceNow, hit detection, guard, animation, difficulty and existing head jiggle. |
| Scripts/Bonus/SparringRound.cs and Scripts/Steam/Achievements.cs | Regular fights may damage health, broadcast KnockOut, run CandyFountain and grant CandyHelmet. Practice cannot trigger those side effects. |
| Scripts/Story/StoryStart.cs, Scripts/Story/StoryFairyBoard.cs, Scripts/Menus/PauseMenu.cs | Keep first meeting, missing Fairy, free Fairy, gate selection, pause, quit and Re-Dream working. |
| Scripts/Save/SaveManager.cs and Scripts/Testing/Editor/PlayThroughBot.cs | Respect existing profile boundaries and isolated test saves. Face PNGs stay outside checkpoint JSON. |

## 2 • P0 — Prove the curved face first

**Do this before spending time on the painting booth.** A successful flat canvas does not prove that a face will fit the existing curved patch.

- [ ] Make a development-only test with a transparent square, different left and right eyes, a colored dot near the top and a lopsided mouth. Use one stock snowball and one real sparring snowman. Validate front, oblique, close-up and both-eye views.
- [ ] Keep the existing renderer, shape, triangle winding, bounds, lift, normals and cutout. Replace only its shared mesh/material references at runtime on opted-in instances. Capture stock references before overriding. Never write to the imported textures, shared source meshes or material assets.
- [ ] Add an editor baker for full-face UV variants if source meshes are unreadable in builds. Generate assets in a workshop-owned folder. Use the actual cell ID from the setup mapping, never the random array index. Reuse the same geometry per compatible head shape. Do not add a second coplanar face.
- [ ] Use a single shared custom material for one selected face during the first pass. Clone the source material once for the workshop, retain compatible shader settings and bind the custom texture. Avoid Renderer.material and new meshes per enemy. Keep this path for Selected mode.
- [ ] Resolve all seven boxer face patches once, including inactive states. Bind the same custom art for the whole fight. ShowFace must still change state. A reaction must never flash a stock face. Do not replace difficulty-selection icons globally. Test a second fight after pooling or respawn.

### UV reference

The existing atlas numbers cells from the upper left. Unity mesh V increases upward. For a known source cell, use this conversion per vertex when baking from an already mapped patch.

```text
col = cell % 4
row = floor(cell / 4)
localU = 4 * oldU - col
localV = 4 * oldV - (3 - row)
```

The inspected ordinary face IDs are 0–7, 14 and 15. The boxer mapping in enum order is 8, 1, 9, 10, 11, 12 and 13. Verify locally. Do not use fractional wrapping at the cell borders. If generating directly from the original parametric grid, use its local coordinates. Keep transparency outside the ink. Test orientation before adding any vertical flip.

**Exit check** — With the test face active, cycle all seven expressions, disable and re-enable the character, swap back to stock, then verify a clean Halloween load. No floating features, black square, second mouth, clipping, mirrored art or asset changes.

## 3 • P0 — Drawing, preview and local save

- [ ] Build a small workshop prefab with a real flat drawing surface, marker, eraser, undo, redo, clear, save and a live 3D snowman bust. Use a visible white snow background for the board, excluded from exported pixels. Add a subtle removable safe-area guide covering roughly the central 70%. Let users rotate the preview without moving the camera.
- [ ] Start at 512×512 transparent RGBA32, one active canvas shared by board and preview. Keep a reusable CPU pixel buffer or a measured GPU equivalent. For CPU drawing, stamp round dabs along each segment at spacing no greater than half the brush radius. Clip safely. A tap makes a dot. Update only while dirty and upload at most once per rendered frame. Never encode a PNG per frame.
- [ ] Use the existing XR grab and interaction setup. Let either hand grab the marker. Map the tip to local board coordinates, normalize against the actual drawing rectangle and draw only within a shallow contact band. Support a trigger-operated ray for seated or distant use. Let a single pointer own a stroke. Break the stroke on tracking loss, leaving the rectangle, release, pause, losing focus or changing tools. Re-entry starts a fresh dot. Touching UI must not draw through it.
- [ ] Include 12 colors and three diameters, initially 6, 16 and 32 pixels. Favor solid ink that survives the cutout threshold. Erase to alpha zero. Clear is undoable. Start with 12 undoable edits using bounded stroke history or changed-region snapshots. Count one gesture as one edit. A new stroke after undo clears redo. Clear history on switching documents. Warn before discarding unsaved work.
- [ ] Save only on request. Keep drawing responsive and display Saving / Saved / Retry. Freeze the current revision for the write. If a later stroke occurs, leave the document dirty. Keep Unity object access on the main thread. Defer expensive work outside combat. Keep a recoverable draft on failure.

### Local file contract

Use one local gallery per active 429 profile, shared between its three slots by default. Explain this in the UI. Prefer a sibling directory under Application.persistentDataPath, for example FaceWorkshop/<stable-safe-profile-id>/. Resolve identity after profile selection. Use a separate disposable root for editor tests. Check current save synchronization rules and keep artwork local. Do not add any upload, sharing or Steam integration.

| Relative path | Purpose |
|---|---|
| Faces/<generated-id>.png | Normalized 512×512 transparent image |
| gallery.json | Schema version, stable IDs, short display names, modified times, favorite flag, enabled pool, mode and selected ID |
| Import/ | Player-owned source images. Never modify or remove these. |
| Thumbs/ | Optional disposable previews, rebuilt from valid originals |

- [ ] Use generated IDs for filenames. Validate all loaded IDs. Write to a temporary sibling and replace only after success. Keep the previous good version on failure. Recover a missing or corrupt index from valid image files. Ignore partial files. An invalid selected face falls back to the original. Do not rewrite campaign saves.
- [ ] Save As creates a new drawing. Explicit overwrite updates the intended ID only. Confirm deletion, clear stale references and restore originals if deleting the last enabled face. Never delete the original imported source. Tests must include a full disk or simulated write failure, interrupted save, profile change and app restart.

## 4 • P1 — Gallery and compatible enemies

- [ ] Build a paged thumbnail gallery with New, Edit, Save As, Favorite, Select, Delete and an obvious Restore Original control. Keep the current drawing separate from the face chosen for combat. Provide a per-fight preview and a separate opt-in for campaign use. Default campaign setting is Original.
- [ ] Implement Original, Mixed, Custom Only and Selected. Original preserves native random behavior. Mixed chooses a source per spawn, initially 50% custom. Custom Only picks from enabled art. Selected uses the pinned ID. Avoid immediate custom repeats where possible. Empty, invalid or loading pools fall back cleanly. Never randomize again on Hurt or Taunt.
- [ ] For random snowballs integrate with RandomFace.OnEnable at one decision point. Restore the stock shared material and mesh before native selection on pooled reuse. Do not leave two competing OnEnable writers. A boxer owns one choice per opponent. Never use an expression child's lifetime as the opponent lifetime.
- [ ] Audit regular breakable snowballs, Whack heads, Totem floors, bowling targets and enemy snowballs. Build a small compatibility table in the progress file with prefab, renderer path, theme, tested status and exclusion reason. Enable verified patches only. Keep coal, gifts, timers, special rewards and danger markers distinguishable. Exclude models with sculpted eyes or no suitable surface until deliberately adapted. Never globally change unrelated sprites, Halloween pumpkins or difficulty cues.
- [ ] For a small number of faces, reuse bounded texture/material entries and measure first. If many simultaneous unique drawings hurt batching, pack up to 16 enabled faces into a separate 2048² atlas with inner padding and matching UVs. Bake or cache patch variants by shape and slot. Rebuild between sessions or upon explicit Apply, never on every spawn. Keep gallery size independent of active atlas size. If over capacity show the active selection clearly. Confirm near and distant filtering, seam protection and stable frame time before adopting this optimization.

**Exit check** — Test all modes with zero, one, two and sixteen enabled faces, a broken file, a deleted selection and repeated respawns. In Original mode compare against the baseline. Custom drawings must never obscure a gameplay-critical cue.

## 5 • P2 — Draw Your Opponent

- [ ] Place a small illuminated painting booth off the starting rooftop's main route. Available after the intro releases control in every story state. Avoid the south Runner trigger, portal volumes, seed interactions and story triggers. Use a physical brush icon and short labels. A local editor shortcut should launch the workshop directly in an isolated profile.
- [ ] Flow — Draw or choose → inspect rotating head → choose Small / Normal / Big and Easy / Hard / Expert → Let's Fight → glove touch or existing ready cue → bout → Rematch / Edit Face / Back to Rooftop. Accept a temporary unsaved face without silently saving it. Retain the current draft until the user exits or discards it.
- [ ] Show the face already applied as the snowman stacks itself and raises its gloves. Use existing boxer's construction and fight logic. If the active season is Halloween, use a dedicated local snowman preview and practice variant. Never switch the global theme. Keep the campaign's native Halloween appearances unchanged.
- [ ] Begin with Normal. For the two other sizes, test modest visual variants around 0.9× and 1.1×. Validate hit colliders, head reach, glove targets, guard, ring bounds, seated reach and floor contact. Do not scale the XR rig. If the fighter assumes fixed dimensions, implement supported size presets with aligned anchors. Disable unsafe variants pending validation and record the gap.
- [ ] Prefer a small practice controller around existing PumpkinBoxer behavior or an explicit practice context set before initialization. Reuse prior replay isolation if actually implemented. Trace all event subscribers, including SparringRound.KnockOut. Branch at the producers of campaign effects. Never fake completion of the Living Room or enter the normal bonus reward route.
- [ ] Start with one short 28-second practice round, the existing K.O. rules where compatible and optional rematch. Show local hits and knockdowns only. Preserve punches, blocking, dodging and haptics. Disable campaign damage, inventory changes, buffs, EXP, payout, achievements, leaderboards, wear, seed changes and progression. Keep counters in memory. Test pause and quit mid-fight because saves may occur before exit.
- [ ] Make exit reliable from the booth, countdown, bout and results. Cancel callbacks, release workshop grabs, destroy owned clones, release cache handles, restore prior input, gameplay state, audio and locomotion. Restore the player at a clear point away from the entrance. Do not roll back a save file to undo side effects. Handle scene unload and Re-Dream without duplicate rig, listener or static subscriptions.

**Exit check** — Fight the same saved face three times and edit between bouts. Test abort and K.O. Compare campaign fields before, during, after and after reload. Then run ordinary sparring and Gate 2 to verify normal damage, rewards, AI, score and achievement behavior. Use isolated test accounts or mocks for external achievements.

## 6 • P3 — Import, stickers and symmetry

- [ ] Add horizontal mirror mode with a dotted center guide. Mirror the brush center with x' = width − 1 − x. Treat both sides as one undo step. Avoid doubling opacity at the center. Apply symmetry to the eraser too. Add adjustable eye pairs, brows, mouths, cheeks and silly accessories. Preview placement, move, rotate and resize before stamping. Use original or project-owned artwork with transparent backgrounds.
- [ ] Provide Open Import Folder on PC and Refresh in VR. Read only explicit local PNG/JPG/JPEG files in the designated folder. Skip links and unexpected entries. Start with a 5 MiB file limit, maximum side 4096 and maximum 4,194,304 pixels. Validate file signature and dimensions before expensive decode. Handle unsupported, malformed, truncated or oversized images with a clear per-file message. Process one full source at a time. No network or automatic desktop scanning.
- [ ] Preview crop, rotate, pan and zoom against the curved snowman. Preserve alpha for PNG. For opaque pictures offer a soft oval or user mask and an optional white-background removal preview. Never erase white eyes by default. Fit to the safe area and resample once to 512² on confirmation. Import as a new ID. Keep source files untouched. Release full-resolution textures immediately after use.
- [ ] Explain where drawings are saved and that they remain on this device. Provide a single switch for stock faces before streaming or sharing a headset. Decide explicitly how to treat guest profiles and show the active gallery name.

**Exit check** — Test a transparent doodle, a portrait JPEG, an upside-down source, opaque white artwork, an unreadable file and an oversized image. Original sources survive edit/delete. No visible square on the head unless explicitly chosen in preview.

## 7 • P4 — Reactions that keep the drawing recognizable

Use the original face state as the timing source. No automatic landmark detection is required. Make one selected image expressive through subtle visual changes. Keep reactions optional and localized to the practice boxer first.

| Event | Proposed effect |
|---|---|
| Fight or idle | Neutral drawing with an occasional tiny bounce |
| Taunt or Crazy | Small tilt and cheeky wobble |
| Left or right hit | Brief squash away from contact in head-local space |
| Uppercut | Small upward stretch and settle |
| Heavy hit | Stronger flatten and spring back |
| Tired or Scared | Soft droop or quick tremble |
| Dizzy | Pooled stars above the head |
| Knockout | Face slips down within the visible patch and settles |
| Recovery | Boxer mimics straightening the face, then art centers |

- [ ] Follow PumpkinBoxer.ShowFace and its accepted-hit logic in OnLanded. Emit one visual reaction after existing stroke deduplication. A single owner on the head should survive expression swaps. Keep reaction data separate from hitboxes, saved art and combat state.
- [ ] Use a dedicated visual material for the hero opponent or a small, tested URP-compatible UV effect. Deform around a local pivot, clamp displacement and make out-of-bounds UVs transparent. Avoid smearing edge pixels or sampling adjacent atlas cells. Preserve curved geometry. Check stereo and both themes. Do not add another full-screen pass, camera motion or per-frame texture baking.
- [ ] First trial duration 0.10–0.18 seconds for ordinary impacts. Tune against existing jiggle. Prioritize K.O. over Hurt over idle. Replace overlapping effects rather than stacking endlessly. Reset on disable, rematch or theme switch. Provide Reduced Motion. If glove realignment conflicts with AI, restrict the gesture to the noncombat recovery window.

## 8 • Tools, performance and sign-off

### Editor tooling

Under Tools > 429 Game > Face Workshop provide repeatable setup/refresh, validate bindings, preview test pattern, cycle every expression, test gallery, launch practice and remove integration. Use editor-only code for generation. Save only intended assets, preserve hand edits and support undo where practical. Never delete player artwork on uninstall. Build twice and confirm no duplicate objects, subscriptions or changed source atlas. Use Unity prefab and serialization APIs. Do not edit large scene YAML by hand.

### Performance budget

- One 512² RGBA32 pixel buffer occupies 1 MiB. Sixteen textures or one 2048² RGBA32 atlas occupy 16 MiB before mipmaps, readable copies and other overhead. A full mip chain adds about one third. Account separately for history, preview buffers, temporary decode memory and GPU storage.
- Keep one dirty drawing surface and a bounded undo history. Load thumbnails by page. Never decode the whole library or keep full-size imports. Reuse buffers, cap caches and dispose of runtime-created Unity objects only when no active renderer needs them. Test rapid edit/save/apply and repeated arena changes.
- No steady-state file access, encoding, decoding, new textures, new materials, mesh rebuilding or scene searches in combat. Aim for zero recurring managed allocations attributable to the workshop during fights. Avoid repeated uploads when idle. Confirm material sharing in the Frame Debugger instead of assuming it.
- Compare the same hardware, refresh rate, resolution and scene with stock and custom faces. Log CPU/GPU frame time, missed frames, managed allocations, draw calls and texture memory. Measure drawing continuously, saving, gallery scrolling, 16 distinct faces, quick successive hits and ten edit/fight/exit loops. At 90 Hz the whole frame is 11.1 ms. Use actual target refresh rate. Record spikes and memory after warm-up.

### Required evidence

| Check | Pass condition |
|---|---|
| UV and expression test | Asymmetric face is upright and stable on all seven state changes, no white rectangle |
| Stroke test | Continuous fast lines, dot taps and center mirror work. No bridge after tracking loss |
| File round trip | Transparent pixels, orientation, edits and IDs survive relaunch. Interrupted writes retain last good art |
| Compatibility | Original mode matches stock, unsupported heads stay stock, special targets remain legible |
| Isolation | No profile leakage or campaign side effects on win, pause, abort, rematch or quit |
| XR | Left/right hand, seated/standing, both eyes, ray and direct pen, no unexpected camera motion |
| Longevity | No unbounded memory, instances, listeners or repeated events across ten loops |
| Shipping | Player build compiles without UnityEditor references. Both themes and normal campaign sparring still work |

Automate coordinate mapping, clipping, stroke history, face choice, invalid IDs, fallback and file round trips with existing test infrastructure. Include Play Mode checks for pooled reuse and all expression toggles. If Unity cannot run, prepare tests and record their unexecuted status. Continue independent work. Keep unverified features behind a development toggle.

### Final handoff

Report completed passes, exact setup menu, player route, local storage location, Inspector controls, changed files, known issues, measured results, rollback and remaining human checks. Give the owner a 5-minute headset script covering draw → save → fight → rematch → edit → return → reopen. Keep community sharing, online galleries, AI facial recognition and multiplayer out of scope.
