> Reference copy • [Open current project source](../../../docs/clover-choices/429-Knight-UI.md). If the files differ, use the current source.

# 429 • Clover Knight choices and skills

Claude Code, implement the following in the current Unity project. Work through all phases, test each, and report any checks that need a headset. This is a visual and readability pass. Preserve game rules, rewards, saves, input and timing.

![Magic candy selection and two room plaques](../../../docs/clover-choices/Knight-Choices.png)

## 1. Start with the existing Knight UI

Open the adjacent PNG at full size. It shows two separate moments. The upper section is an interactive board. The lower signs describe physical hats. Never present both menus together just to match the image. Use the image as art direction only. Build real text, models and controls.

- Read the project instructions and check the working tree. Preserve concurrent edits. Check the active game scene, current adventure feature switches, and prefab overrides. Do not change which flow ships in the PC build.
- Read [Clover progress](../../../docs/429-clover-progress.md) and compare the [pause menu](../../../docs/clover-review/screenshots/02_clover_home_eye.png). Reuse Assets/Clover429/CloverPlate.cs and the bevel, leaf and text treatment in CloverNoticeSkin.cs. Inspect CloverKey.cs for interaction conventions. Existing notice helpers are private. Extract reusable drawing functions or add a small companion builder in Assets/Clover429. Keep the notice lifecycle separate. Avoid cloning the pause menu or spawning another Knight.
- Use deep green #073A27, enamel #0B4A33, shadow #04301F, raised emerald #0D664C, highlight #14805F, gold #FFD34D with #A8781A shadow and #FFE9A0 highlight, ivory #FFF3D4 and leaf #5CC93B. Use warm peach with a warning icon for room risk. Keep red for destructive actions. Use existing Knight fonts and fallback glyphs.
- One small clover centered on each outer panel. Gold cut corners and a thin dark inner step. Start with a 6–8 unit outer rim and 3–4 unit card edge at current board scale. Reserve header space for the crest. Use thicker bright gold on hover, inset edge on press, dim text and face when disabled, and a distinct confirmation prompt. Selected, disabled, warning and capped states all need cues beyond color.
- Keep the original panel pivot, UI layer, world scale, event camera, sorting and tracked-device raycaster. Decorative graphics must have raycastTarget disabled. Preserve the original full rectangular hit area even at clipped corners. No extra camera, live lights, postprocessing, per-frame sprite generation or material copies per card. Build once per panel and refresh on state changes. Support the existing reduced-motion preference. Provide an opt-out for the new surfaces so the old look can be compared safely.

## 2. Shared choice board and candy powers

Start in Assets/Scripts/Adventure/ChoiceBoard.cs. Build one board and inspect it with three candy powers before expanding to every layout. WorldUI.CreatePanel creates a child named Background when alpha is positive. Replace or hide that layer locally. Avoid global changes to Assets/Scripts/Common/WorldUI.cs.

1. In Build, preserve padding and eye placement. Size the header for the actual line count and crest. Preserve Say updates. Test zero cards with buttons only, 1–3 cards, four in a 2 by 2 grid, multirow lists and short last rows. Keep the existing compact text-only case and the model-free fallback.
2. In Pressable and Note, preserve button IDs, listeners and the full frame as the XR target. The current button tints its Image, and Press, Calm and Allow modify labels and colors. If plates cover those Images, explicitly forward normal, hover, selected, pressed, disabled and confirmation states to the visible plates. Retain custom colors as small accents and preserve high-contrast warnings. Keep the confirmation timeout, input delay, pause hiding, anchored mode, follow behavior and one accepted choice per press.
3. In Card, use the existing ModelLook preview at the top, gold name below, ivory description, then a tag when needed. Keep previews clear of labels in both eyes. Keep meaningful icons when a model is missing. Avoid ellipses on action names, prices, risks and skill effects. Give the description another line before shrinking the font.
4. In RunPowers.cs, CandyChoice should display PICK A MAGIC CANDY and one shared subtitle, Both hands • Until this run ends. Remove only the repeated duration tag from these cards and reclaim its space. Preserve the exact effect data in Assets/Resources/Adventure Settings.asset. Keep PowerSigns.Of and the existing preview models. If a model lacks an emblem, show its sign as a legible inset badge. Keep each power identifiable without relying on candy color. Do not bake the screenshot into Unity.

| Power | Icon direction | Check |
| --- | --- | --- |
| Chain Zap | Lightning bolt | Nearby bug effect stays clear |
| Deep Freeze | Snowflake | Three quick hits remain visible |
| Big Shove | Outward arrows | Small bug restriction remains visible |
| Bubble | Shield bubble | One hit and recharge time remain visible |
| Candy Magnet | Magnet | Attraction range wording stays intact |
| Sweet Heart | Heart | Healing percentage remains visible |

## 3. Room options

Update HatOffer.Card and Hold in Assets/Scripts/Adventure/RoomSets.cs. This route creates its own world-space panels. **Lifting a hat remains the only selection action.** Add no buttons, raycasters, automatic selection or confirmation step.

- Keep every sign paired with its own h.at, including a single previously committed choice. Retain the camera-facing and height behavior. Check actual spacing before changing the current 300 by 262 units. Use the mockup's model-left and text-right arrangement when it fits. Fall back to a stacked preview above text where two signs would overlap. Keep the hat brim and grab area visible.
- Read v.look, v.title, v.line, v.candies and v.risk. Keep the existing ModelLook path. Use representative models for each variant. For Chaos Bedroom, rotate only an isolated preview if needed. Never change the real room or shared prefab. Center text if no preview exists.
- Use a gold title, ivory action, green candy symbol and amount, then a warning triangle and readable risk. Hide the reward if zero or AdventureRun.IsSettled already covers this room. Omit empty risks and reclaim the space. Do not invent risk ratings or payouts.
- Exercise all configured variants across rooms 1–4, including safe, risky, missing-preview, single-choice and already-paid cases. Preserve the skull mapping, selection save, cleanup and return after death. Confirm that choosing one hat never commits the other.

## 4. Level Up and Bonus Stats

Inspect Assets/Scripts/Level/LevelUpMenu.cs, LevelUpStatRow.cs, Editor/LevelSetupMenu.cs and the serialized references in Assets/Scenes/2 Game Scene.unity. Check how the rows are cloned. Use an idempotent runtime skin or update the setup path so rebuilding does not erase it. Preserve serialized references and add each listener only once.

- Main panel uses the same clover frame. Show level, current and required EXP, a gold progress fill and unspent points above six aligned stat rows. Keep names, enabled current and next effect text, values and a large plus key. Keep full-length labels legible with Show Effects and Show Next both enabled.
- Bonus panel uses a matching narrower frame alongside the main panel. Preserve the unlock threshold, bonus point balance, arrow indicator, Fist Size, Power and Extra Revive. Keep the arrow reachable with either hand. On reduced motion use a steady emphasis.
- Reapply row visuals through Set and Highlight. Differentiate available, no points and maxed out. Verify one press spends exactly one appropriate point. Preserve fist-bump open and close, click outside, walk away, pause dismissal and live gameplay.

## 5. Check every consumer before finishing

At review time there were 13 calls to ChoiceBoard.Open. Search again before sign-off. Reuse the same component across calls. Keep all button labels and choice IDs driven by the owning feature.

| Owner under Assets/Scripts/Adventure | Required checks |
| --- | --- |
| RunPowers | All six powers, one selection, shared duration |
| BonusOffer, two calls | Bonus versus prize and existing heal or continue choices. Add no extra rest prompts |
| RooftopRest | Anchored Last Seed, heal availability, planting and changing subheading |
| GatePicker, two calls | Gate, challenge, last game, Free Play pages, back, disabled choices |
| GateEnd and FreePlay | Results, rewards, retry, home and confirmations |
| FreeGamesBoxing and FreeGamesRange | Repeated option changes on boards that stay open |
| FreeGamesFun, FreeGamesGates and FreeYard | Anchored side controls, buttons only, blank spacer lines and Done |

Inspect GateLobby.cs separately for its floating label. Match the plaque typography and enamel if visible beside these boards. Leave unrelated world UI, gate blockers, gameplay settings and combat HUD alone.

## 6. Prove the result

1. Compile runtime and Editor assemblies. Verify no new console errors, missing references or duplicate skins after opening, closing and rebuilding. Record any pre-existing blockers separately.
2. Use existing project test tools and disposable saves. Exercise mouse simulation where available, then XR ray and poke with either hand. Check seated and standing views, sideways movement, pause over a choice, rapid double input, disabled buttons and confirmation expiry. Verify selected powers, points, room choices and settled rewards after reload.
3. Capture actual game views for candy idle and hover, two hats and a single settled hat, level-up main and bonus panels, gate picker, bonus offer, Last Seed and results. Include a dark and bright room. Save under docs/clover-choices/review with a short test log. Verify both eyes for clipping, card overlap, small fonts and preview depth. Mark headset tests pending when hardware is unavailable.
4. Compare open-board CPU and GPU time, draw calls and steady-state allocations against the previous UI in the same scene. Check repeated opens for orphaned models, materials or canvases. Avoid new steady-state allocations from styling.
5. Return a changed-file list, screenshots, test results and any remaining risks. Document how to toggle the skin back. Do not publish or alter player progression for testing.
