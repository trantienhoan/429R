> Reference copy • [Open current project source](../../docs/429-Hands-and-Tips.md). If the files differ, use the current source.

# 429 | Give the Knight better hands and better hints

Claude Code implementation plan • 24 December 2026

Start after the current Unity test session finishes. Read the working diff and docs/429-Power-Audit.md. Preserve concurrent work, existing controller bindings, save slots, optional pause, tutorial history, themes and Adventure flow. Keep the beam secret. No new compulsory lesson, rest prompt, combat text, currency, skill tree or boss stun. Use existing sounds only. Only actual damage dealt should produce new controller buzz. Leave unrelated haptics alone.

## 1. Fix the discrepancy first

Assets/Scenes/2 Game Scene.unity serializes HotHands on the XR Origin at **7 qualifying hits in 3 s**. Assets/Scripts/Combat/HotHands.cs defaults to **5 in 3.5 s**. A default change alone leaves the saved component untouched. Inspect the resolved instance and any runtime writes, record the values at Play start, then trial 5 and 3.5 on that component with a narrow serialized edit. Save, reload and verify a development build. Keep 7 and 3 available for comparison. Preserve the existing 2.5 m/s threshold, both-hands shared count, three-second refresh, +1 damage and size settings.

Five evenly spaced hits allow 0.875 s between contacts compared with 0.5 s for seven. That gives the Knight time to aim and change targets. Keep the existing warm glow. Make the last qualifying step easy to see with one bright gold seam on the glove, red embers only when hot. Fade with the actual timer. A new valid hit while hot already refreshes it before the strong-speed check. Preserve that easier maintenance. Verify one swing hitting several colliders cannot ignite both hands instantly. Keep intentional prop hits fun. Do not encourage punching walls.

## 2. Gesture and art briefs

Use Combat/Fist, FistBump, Gloves, HotHands, GuardShield, FairyHand, FairyShape, FairyBeam and SeedPower under Assets/Scripts. Read Assets/Resources/Fairy Hands Settings.asset and Guard Shield Settings.asset. Values below come from source and serialized data. Validate against the live rig. Give each enhancement an independent off switch restoring its prior behavior. Reuse existing enable flags. Never disable basic grabbing, fist input or access to level-up when turning feedback off.

| Action and picture | Recognition and timing | Cancel, rearm and conflict checks |
|---|---|---|
| Fist • empty gauntlet closes, Grip and Trigger highlighted | Existing made-fist input, immediate. Show one short jab with an outgoing glove only when unlocked. Jab, Swing and Uppercut at Fist Size 1, 3 and 5. Read effective unlocks including gloves. | Release to open. Retain existing move cooldowns and hit deduplication. Held item uses its own attack. Walking and turning alone never launch punches. |
| Guard • two raised fists, clover shield between them | Both fists in the face-relative zone for 0.35 s. Keep shield at 10 + 2 per effective Toughness. Add a thin rim completing during the hold and one visible crack below half capacity. | Early lowering cancels formation. Existing shield persists. After break lower and raise to reform, no timer added. Keep clear of the eyes. No shield refill by hovering. |
| Level up • wide to centre, then a much smaller second motion | Existing first spread 0.4 m each side, close in front within 1.5 s. Separate 0.2 m and meet again within 3 s. Both fists move. Use two small clover marks on the existing notice, filling one on first success. | Clear on timeout, menu, tracking loss or success. Use the in-game contact threshold. Never require physical controllers to collide. No second wide stretch. Check crossing punches cannot open it accidentally. |
| Hot Hands • three progressive gauntlet silhouettes | Shared qualifying contacts, trial above. Use existing warm tint plus seam. | Count actual new contacts. Expire cold progress by rolling time. Clear transient state on run reset. No extra cooldown. |
| Finger drawing • pointing finger, curved stroke, closed fist through stroke | Empty Grip only, squeeze at least 0.6 and Trigger at most 0.25. Light at 0.4 s, ink at 1.5 s. Release after drawing at least 8 cm. Punch with either fist at 1.5 m/s within 3 s. | Keep arm-swing suppression, face painting Quiet mode, grab priority and ink limit 1.5 m. Release to rearm. A tiny stroke should fade quietly. Show a white glint on a usable line and a fading tail in its final 0.6 s. |
| Two-hand beam • internal QA only, no player-facing card | Empty Trigger only on both hands. Palms within 0.20 m, full charge 2 s, minimum 35% or about 0.7 s. Hands stay still, open fingers to release. Retain 0.35 s stagger grace. | Charging breaks beyond 0.32 m, firing beyond 0.45 m. Retain aim rays, range and duration. No new cooldown, tutorial, name, buzz or single-palm charge. Test loss of one controller immediately stops damage. |

Check the transitions between two-fist guard, level-up and beam using the actual resolved poses. Grabbing, UI selection, disabled hands, tracking loss and face painting must not leave a stored attack or fire one on recovery. Require a fresh valid gesture after interrupted input. Do not suppress intentional gameplay in special modes. Keep the single-palm setting off. Preserve the existing pointing fingertip light.

**Why drawing deserves attention.** A short hook is faster to draw than a large symbol. The current length formula yields 1, 2, 3 and 4 base damage at 0.08, 0.40, 0.80 and 1.20 m. The nominal cap of 5 needs 1.6 m, beyond the 1.5 m ink budget. Test a separate trial of 0.35 m per tier, reaching 5 at 1.4 m. Keep minimum length, seed bonus and damage cap unchanged. This rewards a compact spiral without demanding a broad arm swing. Use a small sparkle at each tier, no shape recognition, no extra physics objects. Compare against feedback alone before retaining the buff.

**Seed power.** Six pieces cap the bonus. A 0.40 m drawing gives 2, 5 and 8 raw damage at 0, 3 and 6 seeds. At full charge the beam's nominal range goes from 15 to 21 m and duration from 3 to 4.5 s. Keep the existing rings and per-cast snapshot. Preserve revive, checkpoint load, spending and game-over rules. Never advertise the secret attack as a reward.

## 3. Balance worksheet

Illustrative arithmetic only. No headset or room measurements were made for this plan. Use effective Fist Size worth 0, 3 and 9 and Toughness 0, 3 and 6. Assume base normal/hard 1/2, one bonus per three effective points, no other modifiers, 120 starting HP, stationary 12 HP target, two landed hard punches per second starting at time zero. Keep the target and damage integers. Exclude free projectiles, crits, armor, mitigation, knockback, blasts and double hits from this isolated comparison.

| Profile | Normal / hard | Hot hard | Guard | Cold hits / seconds | Already hot hits / seconds |
|---|---|---|---|---|---|
| Bare | 1 / 2 | 3 | 10 | 6 / 2.5 | 4 / 1.5 |
| Mid | 2 / 3 | 4 | 16 | 4 / 1.5 | 3 / 1.0 |
| Strong | 4 / 5 | 6 | 22 | 3 / 1.0 | 2 / 0.5 |

Example room for comparison only. Three consecutive 12 HP enemies, no travel, continuous 0.5 s hit spacing. Assume heat applies to the hit after activation. At 7 vs 5 hits the bare Knight takes 15 vs 14 contacts (7.0 vs 6.5 s), mid takes 11 in both cases (5.0 s), strong takes 9 vs 8 (4.0 vs 3.5 s). For an illustrative 4 HP incoming hit every 2 s strictly before clear, no guard, the respective losses are 12 vs 12, 8 vs 8 and 4 vs 4. One 4 HP hit absorbed by guard saves 4 HP. The main gain may be getting hot at a relaxed cadence. Repeat at 0.75 s per contact where seven hits take 4.5 s and five take 3 s.

Measure actual first spider room, Living Room, Playroom and barrel bees when present. Run identical seeds, gear and routes across both settings, five paired runs per profile. Log actual damage, activation time, hot uptime, first-hit-to-kill time, clear time, damage to health before healing, shield absorption, deaths and timed-out rooms separately. Include a mixed weapon run. Record glove, candy, armor, seed, difficulty and active enemy switches. Flag accidental activation, permanent heat from one contact, or median clear times over 15% faster. Tune frequency before changing damage. Do not stack this trial with the drawing change until measured separately.

## 4. Replace stale tips safely

Audited Assets/Prefabs/Player/Knight.prefab (opening card, 34 pairs), the five PauseMenu entries in 2 Game Scene and all five numbered tutorial pictures. The Knight uses parallel arrays. Menus/Editor/TipBoardSetup.cs matches exact strings and fills empty hints. BonusRoundTipMenu.cs appends by text. Editing a default or changing only a title can leave old hints or duplicate cards.

1. Export the current pairs and overrides before touching them. Give each a stable ID, title, hint, optional glyph, theme, eligible context, completion event and surfaces. Use one shared catalog or adapter for TipBoard and PauseMenu. Map known old pairs once, preserve custom entries and their order, report conflicts. Update setup, inspector, pause defaults and bonus installer together. Retain fallback arrays until tested. Run setup twice with a clean second diff.
2. Preserve existing first-show and reset handling in TipBoard, OncePerInstall and PauseMenu. Opening card **Your height, Knight** / **Too tall or short? Adjust Height in Pause.** Keep essential text visible. Touch reveals detail, firm hit advances. Add an optional small next control for seated players using existing UI input. No mandatory hit or automatic page turn while reading.
3. Choose only when a board already appears, the player asks for another, or Pause opens. Prioritize a relevant failed action, then a new unlock, then unseen basics, then flavor. Avoid the last five IDs across both surfaces when possible. If exhausted, relax recency only. Never relax eligibility. Keep history scoped to slot and clear transient state on switch. No added save writes per hit. Suppress automatic coaching after success. Leave learned cards available by manual browsing when relevant.
4. Use the existing Knight UI skin, dark green panel, gold edge, ivory text and one chunky icon. Keep one title and one short detail. Show real controller glyphs from current bindings, with action names as fallback. Avoid new per-frame searches, allocations or canvases. No text over live fights.

### Replacement deck in prefab order

The final column governs automatic display. Retired cards remain archived. Confirm each conditional item's live action and current theme before enabling it. Do not alter mechanics to match copy.

| # | Title | Detail | Show until |
|---|---|---|---|
| 01 | Keep the Wrap | Eat candy to heal and earn Wraps. | First qualifying candy eaten |
| 02 | Empty hands? | Hold Grip and Trigger to make a fist. | First fist hit |
| 03 | A book will do | Grab a loose book and throw it at a bug. | First thrown hit in a room with books |
| 04 | Fight on, Knight | Dodge the swing. Take your turn. | Once after defeat, then retire for the run |
| 05 | Water nearby? | A sip between rooms is fine. | Manual comfort page only, no random rest prompt |
| 06 | Spend your points | Arms wide. Bump fists, part slightly, bump again. | Level board opens or no points remain |
| 07 | Shake and throw | Toss the bottle before it bursts! | Throw Power unlocked, until successful toss |
| 08 | Candy Shop | Hold {Shop} to spend Wraps. | First shop open |
| 09 | Curious, Knight? | Touch for a hint. Tap Next for another. | First interaction, use firm-hit copy if Next absent |
| 10 | Send a jab | Unlock Jab with one point in Fist Size. | Jab available, including gear |
| 11 | Pack your bag | Hold {Bag} to see what you kept. | First bag open |
| 12 | Pause anytime | Press {Pause} for height and sound. | First pause |
| 13 | Lollipop | Hold it at your mouth for three seconds. | Item available, until consumed |
| 14 | Bigger hammer | Hold Trigger to grow the hammerhead. | Equipped, until activated |
| 15 | Two hands, more bite | Grip the broom with both hands for a harder hit. | Compatible item nearby, until used |
| 16 | Light a Boong | Hold it upright. Touch a lit candle to the bowl. | Item available, until used |
| 17 | Elon Boong | Your punches explode on impact. | That effect available, until triggered |
| 18 | Bone Boong | Toughness rises while it lasts. | That variant present, once |
| 19 | Green Boong | Grow taller and reach farther. | That variant present, once |
| 20 | Bus Boong | Move faster while it lasts. | That variant present, once |
| 21 | Candle out? | Give it three quick shakes. | Unlit candle held, until relit |
| 22 | Continue a save | Pick your slot to load its checkpoint. | Valid checkpoint exists, until loaded. Exclude game over |
| 23 | Watch the edge | Fight toward the centre of the roof. | Roof only, once per run |
| 24 | Lucky coin | A clover revives you. All skulls end the run. | Coin available, until first toss |
| 25 | A witch's recipe | Hit the hat to reveal the recipe. | Recipe room, until revealed |
| 26 | A sealed path | Hit the seal to check its seed cost. | Only a priced seed seal, never free gates |
| 27 | Crack it open | Hit the chest, then touch the seed. | Closed seed chest only, until collected |
| 28 | Arm swing | Hold {Run} and swing your arms. | Hold mode only, until first movement. Adapt for automatic or disabled |
| 29 | Easy, gunslinger | Space out Skull Gun shots or it may burst. | Weapon held, once |
| 30 | Mind the blast | Throw explosives clear of your feet. | After self-damage, once |
| 31 | Save your weapon | Weapon Efficiency slows wear. | First break, until purchase |
| 32 | Watch the giant | Back away when the pumpkin starts spinning. | Halloween boss only, before fight once |
| 33 | Explosive throws | With Throw Power, hurl a book for a blast. | Unlocked, until first eligible blast |
| 34 | Earn a bonus round | Clear every bug before taking the yellow seed. | Eligible wave only, until bonus earned |

### Missing cards

| Title | Detail | Show until |
|---|---|---|
| Guard up | Hold both fists near your cheeks. | First shield forms |
| Shield broken? | Lower both fists, then raise them again. | First successful rebuild |
| Hot Hands | Land a steady string of punches. Watch your gloves. | First activation |
| Draw in the air | Hold only Grip with an empty hand. Wait for the glow. | First valid stroke, if drawing enabled |
| Send it flying | Release Grip, then punch the glowing line. | First launch after a stroke expires unused |
| Sweep the crowd | Swing sideways to send a flying hook. | Swing unlocked, until first use |
| Lift them up | Punch upward for an uppercut. | Uppercut unlocked, until first use |
| Swat the web | Bat a white web away with a fist or weapon. | After first web hit, until swat |
| Still buzzing | A fallen bee can still walk and sting. | After wing loss, once |
| Snowball return | Grab a snowball and throw it at the giant. | Christmas giant with reachable ammo, until first throw |
| Your prize | Eat the candy from the open reward chest. | Actual candy reward, until collected |

**Pause replacements in scene order.** Reuse 11, 08, 01, then “Spend Wraps on weapons in the Candy Shop” until first purchase. Replace the redundant pause instruction with “Lower both fists after your shield breaks. Raise them to guard again” after a break. Use complete one-line sentences on Pause. Hide invalid actions and use a neutral fallback such as “Grip and Trigger make a fist with an empty hand.” Respect actual Wrap eligibility and use singular/plural from the wallet UI.

## 5. Tutorial pictures and other guidance

Assets/M_Textures/Tutorial has five numbered 16:9 cards. Keep the current pacing and once flags. Reuse art where practical. Safe margin 8% on every side, gold arrows and one action per frame. Separate labels from art for bindings. Keep Halloween and Christmas variants. Use existing assets as placeholders if production art is missing.

1. Enemy currently shows only a laughing pumpkin. Give the target a clear outline and show the corresponding snowman in Christmas. Keep a start pumpkin if that is literally the required object.
2. Throw shows a chair in flight. Add a release cue and clear target. Use a snowball in Christmas and an available throwable in Halloween.
3. Fist correctly shows Grip plus Trigger. Add an empty-hand silhouette and a plus sign. Keep it readable when mirrored.
4. Move shows the left stick. Match the active movement binding, using the same icon as Pause.
5. Teleport has “LET GO!” cropped at the bottom of the source. Move the landing ring and release label upward. Show aim then release. Hide when teleport is unavailable.

Before signing off, inventory scene overrides, PlayMaker strings and runtime-generated guidance with source path, trigger and screenshot. Check TutorialNotice, WalkTutorialSignsSetup, StartPumpkinTutorialSetup, RunnerPumpkinTutorialSetup, LevelUpNotice, SaveNotice, RoadEndNotice, gate and minigame instructions, shop, skill and room choices. Use the same gesture wording and icons. Keep local rules local, distinguish open reward chest from closed seed chest, and show actual payouts. Keep StoryGiantHints' visual foreshadowing silent. Preserve safety notices and tutorial completion on death. Flag any additional strings found in Play that were absent from this static audit.

## 6. Acceptance and return to owner

- Test seated and standing, each dominant hand, gloves on/off, low and high reach. Pass if guard and drawing work three times each without bending, controller contact or a large swing. Verify double bump first wide then small, including a failed second attempt. If unreachable, report measured reach before changing thresholds.
- Try 20 ordinary grabs, throws, arm swings and alternating punches each. Zero accidental level menus, beam shots or unintended drawings. Check face painting, held weapons and pause. No stuck glow, attack or duplicated damage after tracking loss, resume, death, revive, slot switch or scene reload.
- Test hot threshold just below, exactly at and beyond the time window, alternating and one-handed. Compare refresh from a light contact, simultaneous colliders and projectile hits. Verify shield capacity at 0, 3 and 6 Toughness, break, rearm and damage overflow. Check drawing at 0.08, 0.4 and 1.5 m and seed levels 0, 3, 6. Verify beam cancellation and no new boss stun loops.
- Force every eligible card in both themes. Check both eyes, seated reach, longest text, button remaps, disabled skills, repeated setup, custom tips and no secret spoilers. Confirm no new interruptions. Test an old save and a new one.
- Compare equal-length sessions at comfortable cadence. Record perceived arm effort from 0–10 and accidental activations. Prefer the trial if players activate heat more reliably with equal or lower effort. Compare PC VR CPU/GPU p95 against the headset refresh budget, no new steady per-frame allocation or extra dropped frames in the same encounter.
- Deliver changed files, independent rollback switches, baseline versus trial measurements, before/after captures of all five tutorial cards and representative Knight/Pause cards, and a list of tests still needing a headset. Keep tuning and copy migrations separately reversible. Do not commit, publish or overwrite the existing PC build as part of this handoff.
