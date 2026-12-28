> Reference copy • [Open current project source](../../../docs/clover-review/NOTES.md). If the files differ, use the current source.

# Clover Knight pause menu: implementation notes for review

Phase 1 of `429-Clover-Knight` (START-HERE.md): the pause menu. Master look: `Reference/Approved.png`.
Progress across all phases: `docs/429-clover-progress.md`.

**Verified** means seen in Unity (Play mode, numbers below). **Assumption** means not checked yet, mostly
because it needs the headset.

## 1. What changed in the project

| File | Change |
|---|---|
| `Assets/Clover429/CloverPause.cs` | new: the Clover screen, on Pause Menu Panel |
| `Assets/Clover429/CloverPlate.cs` | new: flat vector UI shapes (no textures, no new material); hits only inside the outline |
| `Assets/Clover429/Editor/CloverInstaller.cs` | new: Tools > 429 Game > Clover Knight > Check / Install / Remove |
| `Assets/Clover429/KnightFront.png`, `KnightBack.png` | new: from the handoff, unchanged pixels; import 512 max, sRGB, mipmaps, clamp |
| `Assets/Scripts/Combat/PlayerHealthHUD.cs` | 3 lines: the heart HUD and its particles hide while paused |
| `2 Game Scene.unity` | **not saved.** The installer adds one component in the open scene; the user saves after trying it |

Not touched: `PauseMenu.cs` (another session has uncommitted work in it), `PauseMenuSetup.cs`, saves, PlayerPrefs,
GAMESTAGES, release flags, the Halloween/Christmas themes, other scenes and prefabs.

## 2. How it works

- **PauseMenu stays the owner.** Opening (menu button, A, Esc, focus loss), closing, `Time.timeScale`,
  `AudioListener.pause`, holds, the options and both ways out are all the original code. Each Clover key calls the
  original control's own `onClick`, and only while that control is enabled and interactable. No new input actions or
  listeners on the menu button.
- **Built once**, the first time the panel opens, under the panel as `Clover UI` (first child, so the original
  dialogs draw over it). The original Background, Title, Tip, Buttons and Options are hidden while Clover shows,
  never deleted.
- **Pages:** Home (Knight, Resume, Settings, Rest & Exit), Settings (the 8 options as 10 keys), Help (the tip the
  original menu picked for this pause).
- **Dialogs:** Rest & Exit opens the original Quit box. While the Quit or Reset Progress box is open the shield
  hides; when it closes (Back, Cancel) the Home page comes back. At the boss the key says **Leave Run** and the box
  explains the consequence; Get a Rest is hidden there by the original code.
- **Reset Progress** stays the hidden 7 s hold on the title, as before. It is not offered as a visible button,
  because it runs `PlayerPrefs.DeleteAll` (every slot's settings, not one slot). Phase 3 splits that first.
- **Buttons others add** (`PauseMenu.ExtraButton`: Dreamland, Face Workshop, Free Play) each get a Clover key under
  Rest & Exit; with more than 3 keys the column packs tighter and stays inside the shield. The source buttons stay
  alive, see-through and not hit (a CanvasGroup), so their owners still show, hide and destroy them.
- **HUD:** `PlayerHealthHUD` hides the heart canvas (heart, armor, buff timers) and its particle renderers while
  `PauseMenu.IsPaused`; on Resume it is back the same frame, with the player's Health preference and low-health
  rules as before.
- **Place:** 0.85 m ahead, 4 cm under the eyes, turned with the head's yaw, world-stable. **Near** (Inspector):
  0.55 m and scaled down to look the same size, for poke. Height +/- moves it with the view, as before.
- **Size:** 0.78 x 0.54 m (780 x 540 units at 0.001). About 49 x 35 degrees at 0.85 m.
- **Sound:** a Kenney click (`click_003`, already in the project) on each press, played with `ignoreListenerPause`
  so it is heard while the game's sound is paused; it follows the game volume. Resume plays only the menu's own
  close sound; the volume keys only the original volume tick.
- **Cost:** about 140 UI objects built once; vector shapes (8-60 vertices each), no textures except the Knight.
  Nothing allocates per frame while open, and nothing runs while closed (the panel is inactive).

## 3. Starter scripts: what was wrong and what changed

| Starter | Problem | Now |
|---|---|---|
| No placement code | The 780-wide shield sat at the original 0.6 m offset: about 66 degrees wide | own `offset` (0, -0.04, 0.85), yaw-only, world-stable; Near option for poke |
| Reset Progress | The 7 s hold lived on the original Title, which Clover hid: unreachable. If opened, the shield stayed behind the box | hold kept on the Clover title; the shield steps aside for either box |
| Back from Quit | Only the Back button's onClick brought the shield back | any close of a box (Back, Cancel, a new pause) is noticed in `LateUpdate` |
| `ExtraButton` | Copies of Resume under the panel showed under the shield, unstyled (Dreamland, Face Workshop) | Clover keys for them, source veiled, red kept for danger |
| Heart HUD | Stayed on top of the menu | hidden while paused (HUD patch adapted: also the particles) |
| Tips | Hidden with the original Tip | Help page |
| Boss | Label only | label plus the boss message in the original box, restored afterwards |
| Failure | Bad bindings: nothing shown, no message; an exception retried every open | warns once and falls back to the original menu; an exception marks it broken once |
| Shapes | One `shield` flag; leaves made of shield shapes | 6 shapes, outline matched to Approved.png, hits only inside the outline |
| Installer | Selection only; a second Install changed nothing, so bindings went stale after the original Set Up Pause Menu rebuilt the panel; no import settings; no way back but Undo | finds the one PauseMenu if nothing is selected, binds the same component again, one Undo group, Remove menu, sets the texture import |
| Sounds | none | click on each press (see above) |

## 4. Test results (Play mode, `_claude_test` profile, Steam off)

Run 2026-12-23 11:33-11:40 in a hidden Unity 6000.3.10f1 on the real scene, with Clover installed in memory (never
saved). No headset: the head stays at y 0.95 on the start rooftop, and XR input was driven with UI events and the panel's
own `TrackedDeviceGraphicRaycaster`.

| Check | Result |
|---|---|
| Compile (offline csc and Unity) | 0 errors in Assembly-CSharp (1878 files) and Assembly-CSharp-Editor (497) |
| Installer: Check, Install, Install again | 1 component; all 26 fields bound; second run "bound again", no duplicate |
| Knight PNG import | Default, alpha is transparency, sRGB, mipmaps, Clamp, 512 max (512 x 512 DXT5) |
| Opening | Pause: Clover page on, the 5 original parts off; `IsPaused` true, `timeScale` 0, `AudioListener.pause` true, 1 PauseChanged |
| Placement | 0.850 m ahead, 0.040 m under the eyes, facing the head; 0.794 x 0.554 m, about 50 x 36 degrees |
| Text size (front shot) | Paused 82 mm em (94 dmm), Resume 37 mm (42 dmm), Settings / Rest & Exit 35 mm (40 dmm), My Knight 25 mm (29 dmm). Original menu: 24-26 mm at 0.61 m (37-39 dmm) |
| Show Clover off | the original menu shows unchanged (all 5 parts on); on again: Clover |
| XR ray hits (Home) | Resume, Settings, Rest & Exit, My Knight, the Knight, the title: each hits its own key. Rim at the far left, far right and bottom tip: the Rim. 4 points outside the outline (corners, beside): **nothing**, so the ray goes on |
| XR ray hits (Settings) | all 10 option keys, Back and Help hit their own key |
| 8 settings | Arm swing 3 states, vignette 4, damage numbers, health, High Eye, FPS 2 each: every label matched the original's, all came back to the start value |
| Bounds | Volume: 10 steps to 0% ("-" greys out), 10 back to 100% ("+" greys out). Height: +1 step moved the panel up 0.050 m, -1 back to 0.000. Height extremes not driven (see 6) |
| Help | shows the tip the original menu picked for this pause; Back: Settings; Back: Home |
| Rest & Exit | the original Quit box opens with Get a Rest; the shield is hidden at the next check; Back: Home again |
| Boss (`Checkpoints.Current` = CP Boss) | key says **Leave Run**; box: Get a Rest hidden, "No resting in the boss fight" + what a Re-Dream keeps; normal message back after |
| ExtraButton x2 (Free Play style, one red) | 2 keys added under Rest & Exit, the red one red; column packed (title up to y 128); sources veiled (alpha 0, no raycasts); one click ran the owner's action once; owner switching one off hides its key; owner destroying both: 0 keys, title back to y 108 |
| Hold + pause | Hold: `IsHeld`, ts 0. Pause and Resume over it: still held, ts 0. Release: ts 1, sound back |
| Resume pressed twice in one frame | 1 PauseChanged, closed once |
| 20 open/close cycles | 40 PauseChanged, still 1 Clover page, 1 AudioSource, 5 hidden parts |
| Allocations | `LateUpdate` x1000 while open: 0 bytes |
| Heart HUD at 12% health | playing: alpha 1, particles 4/4. Paused: alpha 0, particles 0/4. Resume: alpha 1, 4/4 at once. Health preference unchanged |
| My Knight / the Knight | turns to the back picture and back |
| Hidden reset hold (title) | the original Reset Progress box opens (hold shortened to 0.4 s for the test, put back to 7 s); Cancel: Home again. **Reset & restart was never pressed** (it runs `PlayerPrefs.DeleteAll`) |
| Re-Dream | Rest & Exit, then the original Re-Dream: new run ("Move to Fairy", no checkpoint), scene reloaded, Clover there after the reload |
| Get a Rest | saved and ended Play (Editor behaviour of `Quit`) |
| Console | no Clover warning or exception. Seen, not ours: `Script error (FaceBoard): Start() can not take parameters` (x4), OpenXR "no runtime" (no headset) |
| Clean-up | scene reopened from disk (not dirty, no Clover), `_claude_test` deleted, PlayMaker startup prefs unchanged |

One bug was found and fixed during the run: the shapes were invisible, because `CloverPlate` had no
`[RequireComponent(typeof(CanvasRenderer))]` (the starter has the same bug). Without it Unity added no
CanvasRenderer, so nothing was drawn or hit by XR rays.

## 5. Screenshots

`screenshots/`: the front-facing camera is the plain name, the player camera is `*_eye.png` (Camera.main).

| File | What |
|---|---|
| `01_before_pause(_eye)` | baseline: the original menu, same spot |
| `02_clover_home(_eye)` | Clover home |
| `03_clover_settings(_eye)` | Settings (volume at 100%: "+" greyed) |
| `04_clover_help(_eye)` | Help with the tip |
| `05_clover_rest_exit_box(_eye)` | the original Quit box from Rest & Exit |
| `06_clover_boss_home(_eye)`, `07_clover_boss_leave_box(_eye)` | at the boss: Leave Run and its box |
| `08_clover_extra_buttons(_eye)` | two ExtraButtons (Free Play style, one red) |
| `09_low_health_playing_eye`, `10_low_health_paused_eye` | heart at 12% health, then paused (heart hidden) |
| `11_levelup_card_then_pause(_eye)` | menu open after a level-up card call (the card did not show, see 6) |
| `12_clover_knight_back` | My Knight turned to the back |
| `13_reset_box` | the original Reset Progress box from the hidden title hold |
| `00_knight_prefab_plusZ/minusZ` | Knight.prefab rendered in Unity (for the art check) |
| `20_compare_approved_vs_clover` | Approved.png next to Clover in Unity |
| `21_compare_before_vs_after_eye` | before and after, player camera |
| `22/23_compare_knight_prefab_*` | Knight.prefab next to KnightFront/Back.png |

## 6. Remaining issues

Facts first; the decisions are the user's.

1. **Knight art does not fully match the game (verified).** `Knight.prefab` (Pie_Knight) has the same helmet, green
   and gold colours, trim and body, but its emblem on the helmet and chest is a **leaf**, where KnightFront/Back.png
   show a **clover**. The prefab holds the opening's pipe (Cay_boong); the pictures hold a sword and shield. Phase 2
   (a mesh miniature of the real Knight) would show the leaf. **Decided (user, 2026-12-23): keep the clover.** The
   pictures stay as they are; a phase 2 miniature must show the clover emblem, not the in-game leaf.
2. **Duller through the player camera (verified in the Editor, headset not checked).** The world-space canvas goes
   through the camera's post-processing (tonemapping, bloom, vignette), so the swatches read darker and greyer in
   `*_eye.png` than in the front shots. Options: a UI-only camera layer, or brighter enamel. Check in the headset first.
3. **Poke reach (assumption).** At 0.85 m the shield is likely out of finger reach; rays work. **Near** (0.55 m,
   scaled to the same look) is there but untested.
4. **FPS counter (estimate from the audit).** With FPS on, its head-locked counter (about -17 / +13 degrees) falls
   inside the shield's top-left at 0.85 m. Not captured in this run.
5. **Level-up card not exercised.** `LevelUpNotice.Show(1, true)` did not show a card in this test state, so the
   held-card case was covered only by a generic `PauseMenu.Hold`, which passed.
6. **Height extremes not driven**, to keep the developer's own settings (they are shared Editor PlayerPrefs). The
   limits are the original `PlayerHeight.Step`'s; Clover only presses the original buttons and greys out a key the
   original disables.
7. **5 keys are tight.** With 2 extra buttons the keys almost touch, and the last one narrows to 183 units where
   the shield tapers. Fine for Free Play's 2; a third extra needs a second column or a "More" key.
8. **Look vs Approved.png:** flat vector shapes, not the bevelled 3D of the render. The clover leaves read as hearts
   with dots; the Knight is a static picture, darker than in the render. Hover is a 0.92 to 1.0 brightness step
   only. Planned for phase 2 (miniature, icons, hover/press).
9. **The original Quit and Reset boxes keep the old purple look** and are now 0.85 m away instead of 0.61 m, so their
   text looks about 28% smaller (still about 26-40 dmm). Re-skin is phase 3.
10. **Reset Progress is still hidden** (7 s hold on the title) until the save code can reset one slot without
    `PlayerPrefs.DeleteAll` (phase 3).
11. **The Knight picture's whole square takes ray hits** (it is the turn button), including its see-through corners.
12. **Not measured:** Quest frame time, draw calls and batches with the menu open, the click sound in the headset
    (batch mode has no audio output), and both controllers at once.
13. **Scene not saved.** To use it: open `2 Game Scene`, run Tools > 429 Game > Clover Knight > Install on selected
    Pause Menu, try it in Play mode, then save the scene.

## 7. Phase 2 (2026-12-23)

User choices: clover badges over the model's leaf (the user's model and texture unchanged); no controller buzz
(user rule); Roboto Medium for body text; save management waits for phase 3 (the hidden 7 s hold stays).
What each file does: `docs/429-clover-progress.md`, "Phase 2: what was built".

### 7.1 Test results (hidden Unity, `_claude_test`, Steam off, 3 Play runs)

| Check | Result |
|---|---|
| Install | binds `bodyFont` (Roboto-Medium SDF) and `miniature` (the Clover Knight child); again = "bound again", 1 component, 1 Clover Knight |
| Knight built | yes, picture hidden, on the Stage; parts left: Animator x1, SkinnedMeshRenderer x1, MeshRenderer x4 (armor + pieces), badge UI only; no scripts, colliders, lights, cameras, audio |
| Idle | PlayableGraph playing, UnscaledGameTime, while the game is paused (timeScale 0) |
| Badges | 4, on Head (x2), RightShoulder, LeftShoulder; the two helmet ones sit over the leaves (`p2_01_home`) |
| Armor | Helmet, Chest, Boots shown after `KnightArmor.Equip` (on the test profile), on Head / Spine2 / model; fresh run: all off (base Knight) |
| Held gear | Legendary sword in the right hand and shield in the left (scripted grabs with the select input held): copies on RightHand / LeftForeArm; none when nothing is held |
| My Knight page | opens from the nameplate, Stage stays; lists armor (70/70), gloves "none", holding, "Level 0 / No points spent yet"; Roboto 15-21 pt, Socake title; no overflow; Back returns Home; nothing spent, reset, left or started (still paused, 1 pause event) |
| XR rays | head and body of the Knight -> Clover Knight; beside him (-275,150) -> the rim, not the Knight; Resume, Settings, Rest & Exit, My Knight, Title -> their own hit areas |
| Key feel | pointed: face +3.50, hit area moved 0.00000; pressed: -3.00, scale 0.975; left: 0.00; no Resume from a press without a click |
| Knight feel | drag -40 units turns him +18 degrees; Nod peaks at 12.3 degrees; Flourish weight 1.00 at 0.5 s |
| Reduced Motion | on: lift 0, sink 0, scale 1, nod 0, flourish 0; drag still turns; the Editor pref put back as found (key absent) |
| Console | no Clover exception |
| Clean-up | scene reopened from disk (not dirty, no Clover), `_claude_test` deleted, PlayMaker startup prefs byte-identical, hidden Editor exited; offline compile 0 errors (1889 / 500 files) |

Fixed during the runs:
- The model copy starts in its file pose, not its rest pose, so the armor helmet and the badges sat off to one side
  (`screenshots/p2_90_armor_before_bindpose_fix.png`). Parts now go on through the skin's bind poses.
- The figure's back half was behind the shield's face, and the recess drew over it (it looked faded). It now stands
  out by its own reach at Facing +-20 degrees.
- The bracer model is not made in the Knight's space (it landed at his feet), so it is left off the model. The page
  still lists it.

### 7.2 Screenshots (phase 2)

| File | What |
|---|---|
| `p2_01_home` / `p2_01_home_eye` | home with the Knight model, base run (front camera / player camera) |
| `p2_03_held` / `p2_03_held_eye` | holding the legendary sword and shield (the real ones hidden for the picture) |
| `p2_04_my_knight` / `p2_04_my_knight_eye` | the My Knight page while holding sword and shield |
| `p2_90_armor_before_bindpose_fix` | the bug: armor and badge off the body (kept to show it) |

### 7.3 Fix round (2026-12-23, user: "Fix them now")

| Fix | What changed | Result (hidden Unity, `_claude_test`) |
|---|---|---|
| Held gear as in the approved picture | The copy is turned in the **model's** space, not the hand bone's: its longest side is the blade (the shield's height), its thinnest the blade's flat (the shield's face); the XR grab point marks the grip, so the blade points away from it and the shield faces away from the hand. Sword: grip on the hand, blade up and out (Sword Points 0.35, 1, 0.2), 0.5 model m. Shield: middle 8 cm out and 5 cm ahead of the forearm, face out and forward (Shield Faces 0.55, 0, 0.85), 0.42 m. Re-posed each time the menu opens. | sword upright in his right hand, blade tilted out; shield upright on his left arm, clover facing out (`p2_03_held`, `p2_04_my_knight`) |
| Feet over the nameplate | The figure stands out of the shield (so no part goes behind it), and is now moved along the line from the eyes and made smaller by as much, so from the eyes it shows exactly on the plinth at its set size. Figure height 255 -> 290. Taps are worked out the same way (seen from the eyes). | feet seen at (-160.0, -130.0) from the eyes, wanted (-160, -130); "My Knight" fully clear (`p2_01_home_eye`); helmet tap -> nod, sword-hand tap -> flourish, still paused |

### 7.4 Remaining issues (phase 2)

1. **Sword partly behind the helmet's edge** from the front (the chibi helmet is wide). Fine-tune Sword At (more out
   or forward) with the headset if wanted.
2. **Parallax is set when the menu opens.** If the player leans a lot while paused, the figure slides a little on the
   plinth (it is a real 3D figure).
3. **Turning far (by design, visible).** Dragged past +-20 degrees, parts of his back go behind the shield's face for
   a moment, and the recess draws over them.
4. **Light (not checked).** The Knight is lit by the room's lights like any model. In a dark room (gate 1 at night)
   he may look dark. Not tested.
5. **Bracers not shown on the model** (see above); only boots, chest and helmet.
6. **Other weapons** (bat, broom, hammer, Skull Gun) are not copied into his hands; only Legendary Gear (the
   legendary and the wooden sword and shield).
7. **Not measured:** Quest frame time and draw calls with the model (1 skinned mesh, 2,354 verts, plus up to 3
   armor meshes and 4 small badge canvases), the click sound in the headset, both hands at once.
8. **Scene not saved.** Run Install again (it adds the Clover Knight child), try it, save the scene.

### 7.5 Fix round 2 (2026-12-23, user: "Fix them now")

| Item | What changed | Result (hidden Unity, `_claude_test`) |
|---|---|---|
| Sword behind the helmet | Sword At (0.04, 0, 0.1), Sword Points (0.45, 1, 0.45): grip a little out and ahead, blade tilted out and forward | whole blade clear of the helmet (`p3_04_held`) |
| Leaning while paused | The figure is placed for the eyes every frame (not only when the menu opens) | after a 0.15 m lean: feet seen at (-160.0, -130.0), wanted (-160, -130) |
| Bracers | Install splits `Pie_Knight_Bracer`'s mesh into its two cuffs (`Assets/Clover429/Generated/Clover Bracer Cuffs.asset`, 247 verts each; the model is untouched) and each goes round its forearm, 60 % of the way from elbow to wrist | Bracers Left / Right on the forearms, on and off with Knight Armor (`p3_01_armor`, `p3_10_my_knight_armor`) |
| Dark room | Checked with every light off and the ambient black: he looks the same, because his own materials already glow (Knight_429_Mat and the armor material have Emission on). A self-glow I had added never switched on and was taken out again | `p3_02_dark_no_glow` |
| Cost | 1 skinned mesh, up to 6 mesh renderers (helmet, chest, 2 bracers, boots, 0-2 held copies), 4 badge canvases; no lights, cameras or physics. GPU/CPU frame time **not measured** (needs the Quest) | from the component count |

## 8. Phase 3 (2026-12-23): Rest & Exit, Save Slot, confirmations

What the old purple boxes did, now in the shield. The original boxes and their owner (Pause Menu) are kept: the new
keys press the original Re-Dream and Get a Rest buttons, so the checkpoint rules are the game's own.

- **Rest & Exit page** (Home > Rest & Exit; never quits straight from Home). It says what each way out does, built
  from the save code and what this run holds now: Get a Rest = the game closes, saved; next time this slot goes on
  from the checkpoint with the health you have now (or, while practising, that nothing is saved). Re-Dream = a new run
  now; kept: level, candies, items; lost: your place, the armor found, gloves, seed pieces, candy points, listing only
  what this run has. At the boss: no Get a Rest, and Re-Dream reads Leave Run, with the same list.
- **Save Slot page** (Settings > Save Slot): the slot being played (level, room, when saved), then two keys kept
  apart: **Empty Slot N** (red) and **Reset Options**, each with a line under it saying what it covers.
- **Confirm page**, for both: says exactly what goes and what stays; Cancel is the gold key; the red key must be
  **held 2 s** (a gold fill grows across it; letting go drains it).
  - Empty Slot = Save Manager's own Reset Progress (this slot's files, its Steam Cloud copy for a Steam player, and
    the run's state), then the game starts again at the save-slot menu. **No PlayerPrefs.DeleteAll**: the other slots
    and the options stay.
  - Reset Options = the Pause Menu's like-a-new-install step (PlayerPrefs.DeleteAll and the tutorial/notice flags),
    said to be for every slot on this PC; saved first as Get a Rest does, then the game goes on from the same
    checkpoint and health. Not offered in the boss fight.
- The hidden 7 s hold on the title is gone from the Clover screen (the original menu keeps its own, unchanged).

### 8.1 Test results (hidden Unity, `_claude_test`, Steam off)

| Test | Result |
|---|---|
| Install again | binds Re-Dream, Get a Rest, Pause Menu, the two cuffs; still 1 component, 1 Clover Knight |
| Rest & Exit page | opens in the shield, the original box stays shut; text lists armor (Helmet, Chest, Bracers, Boots) as lost; no text overflow |
| At the boss | Get a Rest hidden, "Leave Run", text "No resting in the boss fight..." and "Lost: your place (Boss), armor (...)" |
| Back | Home again, still paused |
| Save Slot page | "Save slot 3, Level 0 - Start - saved 23 Dec, 14:04"; Empty Slot 3 and Reset Options enabled |
| Confirm, Cancel | the right title/text for each; Cancel goes back to Save Slot, nothing changes |
| A short press | let go at 77 %: nothing happens, still on Confirm; a click alone does nothing |
| Re-Dream | new run in slot 3 (no slot menu), armor gone, checkpoint "" |
| Reset Options (held) | scene loaded again into slot 3, "Health back to 120 (as at Get a Rest)", save file kept, a test PlayerPref deleted |
| Empty Slot 3 (held) | slot3.json and .bak deleted, the save-slot menu open (no slot), the test PlayerPref **kept**; the other profile folders untouched |
| Get a Rest | rest health 120 kept, the game closes (Play stops in the Editor) |
| Clean-up | no Clover errors in the log; the Editor's PlayerPrefs were backed up before and put back after (byte-identical); `_claude_test` deleted; scene not saved; 0 compile errors |

### 8.2 Screenshots (phase 3)

`p3_01_armor`, `p3_02_dark_no_glow`, `p3_04_held`, `p3_05_rest_exit`, `p3_06_rest_exit_boss`, `p3_07_save_slot`,
`p3_08_confirm_empty`, `p3_09_confirm_options`, `p3_10_my_knight_armor`, `p3_11_settings` (`p3_03_dark_glow` is the
same as `p3_02`: the added glow never switched on).

### 8.3 Remaining issues

1. **Headset not checked**: reading distance of the longer texts (21 pt Roboto, down to 14), holding a key with a
   ray, the 2 s hold.
2. **Quest frame time not measured** (the whole Clover screen).
3. **Damaged slot**: the Save Slot page says "Its file can't be read" but this wasn't tested with a broken file.
4. **Practising**: the Get a Rest text for a practice stage was not tested in one.
5. **Free Play / Dreamland exits**: their own keys still sit on Home (extra keys); not re-checked this round.
6. **Scene not saved.** Run Install again (it binds the new fields), try it, save the scene.


## 9. Phase 4, surface 1 (2026-12-23): loading, tutorial and warning

START-HERE section 3, row 1. Bugs are fixed in the owners' own scripts (each fix has an Inspector switch to go back);
the Clover look is a separate component that only dresses the notices while the game runs.

| File | Change |
|---|---|
| `Assets/Scripts/Menus/SaveNotice.cs` | "Loading..." draws (overflow no longer cuts it to nothing); its dots count up every 0.4 s (Dot Seconds), the word doesn't slide (the missing dots are see-through); the cauldron pulses from 30 % (Icon Least), never from nothing. No new strings while it shows. |
| `Assets/Scripts/Menus/TutorialNotice.cs` | **Fit To Text** (on): each page is as tall as its text, the footer (trigger line, page number) under it, the panel round both; Body Most Height 330, past that auto size shrinks it. New read-only `ReadProgress` and `IsAbove`. `Find()`, `Show`, `Next`, `Close`, `IsShowing` unchanged. |
| `Assets/Scripts/Menus/HealthWarning.cs` | **Warning First** (on): the warning shows first, the opening (camera jolts, flashes) starts when it closes; the save menu waits for both as before. The pause button is blocked while the warning shows, and a trigger doesn't close it while the game is paused (focus lost). **Fit To Text** (on): the panel grows so the whole text shows at its biggest size. New read-only `ReadProgress`, `Current`. Safety text unchanged. |
| `Assets/Clover429/CloverNoticeSkin.cs` (new) | Bevelled gold rim + deep green enamel behind the panel (the old background only made see-through), a small raised clover on the top edge, gold titles/footers, ivory text, Roboto Medium for long texts. A gold bar fills where the trigger line comes during the reading time (4 s warning, 1.5 s page). Tutorial boards above something get the same look (one look, not navy + wood) and a gold arrow. Loading screen and Saved sign: same plates on the overlay material, so they still draw over the fade. **Show Clover** off brings the old look back (also in Play). |
| `Assets/Clover429/Editor/CloverInstaller.cs` | Tools > 429 Game > Clover Knight > **Install Notice Skins** / **Remove Notice Skins**: one skin on each of Health Warning, Tutorial Notice, Save Notice; run again it binds the same one. Never saves the scene. |

Diff of the three game scripts: `Notices.diff`.

### 9.1 Test results (hidden Unity, `_claude_test`, Steam off, one Play run)

| Check | Result |
|---|---|
| Install Notice Skins, twice | 1st: 3 added; 2nd: 3 bound again; 1 skin per object |
| Boot | the warning shows, the opening is **not** playing, pause button blocked |
| Warning text | 26 px Roboto Medium (17 dmm at 1.52 m), 17 lines, no overflow; panel 680 -> 734 units (it shrank to 25.25 px before, and could go to 18) |
| Reading bar | shows while the 4 s run (55 % in the picture), gone with the trigger line |
| Close the warning | the opening starts (save menu "Waiting", pause still blocked by the opening); after the skip the save menu is "Open", nothing blocked |
| Loading screen (real slot start) | "Loading..." 10 of 10 characters drawn (0 before); dots counted from "..." to none 0.6 s later; cauldron alpha 0.88-0.90 |
| Back Road page (3 lines, no picture) | panel 240 -> 399; text ink ends at 315, footer starts at 333: **18 units clear** (it printed over the text before) |
| Short page / board above a target / title only | 224 (gap 19) / 224, arrow on, 2.2 m away / 175 |
| Next page, last page, Close | pages turn; closed: time scale 1, nothing held |
| Show Clover off / on in Play | old navy look (with the fixed layout) / Clover look again |
| Console | 0 errors |
| Clean-up | `_claude_test` deleted; scene reopened clean (not saved); Editor PlayerPrefs put back byte-identical; EditorStartupPrefs.asset identical; offline compile 0 errors (1902 + 502 files) |

### 9.2 Screenshots (surface 1)

`p4_01_warning_reading` (+ `_eye`), `p4_02_warning_ready`, `p4_03_loading` (+ `_eye`), `p4_04_saved` (+ `_eye`),
`p4_05_tutorial_reading` (+ `_eye`), `p4_06_tutorial_long`, `p4_07_tutorial_above` (+ `_eye`), `p4_08_tutorial_short`,
`p4_09_tutorial_title_only`, `p4_10_tutorial_clover_off` (old look, new layout), `p4_11_tutorial_clover_on_again`.
Before pictures: the UI audit's `07` (loading), `03` (warning), `24` (Back Road overlap), `29`/`30` (board + navy).

### 9.3 Remaining issues

1. **Headset not checked**: the reading bar's visibility, Roboto at 17 dmm on the warning, the board size from far.
2. **The warning now shows over the rooftop** for its 4+ s, and the opening then cuts to black (it starts black). Before,
   the game was black from launch. Check in the headset that this start feels right.
3. **Test bots**: a boot that closes the warning after the opening (the other session's PlayThroughBot / DreamBatchTest)
   now lets the opening play unskipped (slower, not stuck). The other session was told; Warning First off restores the old order.
4. The reminder "Don't quit while the cauldron shows" is unchanged (the audit says it doesn't match when saving happens).
5. A punch-shattered notice now throws shards in the fallback colour (its backgrounds are see-through).
6. Not in this row, left as they are: the walk tutorial signs (89 degrees to the side), the Knight tip board, the
   opening's skip icon. The 3D-model tip board and walk signs could get the same skin later.
7. **Quest frame time not measured.** Cost: 7 plates per panel + the badge (about 15 small meshes), one size check per
   frame, no allocations while idle.
8. **Scene not saved.** Run Install Notice Skins, try it, save the scene.
