> Reference copy • [Open current project source](../../docs/429-clover-progress.md). If the files differ, use the current source.

# Clover Knight UI: progress

Handoff: `429-Clover-Knight.zip` (START-HERE.md). The master look is `Reference/Approved.png`.
This file tracks the roadmap, phase by phase. Newest first inside each phase.

## MOVING TO ANOTHER PC: resume here (2026-12-23)

The user stopped the Clover work here on 2026-12-23 to finish everything later on another PC. Nothing is half-done:
phases 1-3 and phase 4 surface 1 are built, compiled and Editor-tested; surfaces 2-6 are not started.

**Carry these to the other PC** (none of them are in git yet):

- `Assets/Clover429/` (whole folder, with its `.meta` files: keep them, the scene points at their GUIDs).
- `Assets/Scripts/Menus/SaveNotice.cs`, `TutorialNotice.cs`, `HealthWarning.cs` (surface 1 changes; the diff is
  `docs/clover-review/Notices.diff`).
- `Assets/Scripts/Combat/PlayerHealthHUD.cs` (phase 1: heart HUD hidden while paused).
- `docs/429-clover-progress.md` (this file), `docs/clover-review/` (NOTES.md, screenshots, diffs, test scripts),
  `docs/429-Clover-Review.zip` (the pack for GPT's review), `docs/ui-audit/` (the UI audit the work started from).
- The handoff zip `429-Clover-Knight.zip` (START-HERE.md and `Reference/Approved.png`) is NOT in the repo: bring it
  along (never copy its Reference/ folder into Assets).

Other sessions also have uncommitted work in `PauseMenu.cs`, `ShowOnce.cs`, `PlayGroundNoticeSetup.cs` and many more
files; those are not Clover's, but the Clover screen relies on `PauseMenu.ExtraButton`, `BlockOpening` and
`IsPaused`, so move them together.

**Still waiting on the user (in the Editor, then save the scene):**

1. Select **Pause Menu**, run Tools > 429 Game > Clover Knight > **Install on selected Pause Menu** (phases 1-3).
2. Run Tools > 429 Game > Clover Knight > **Install Notice Skins** (surface 1).
3. Try it in Play, then save `2 Game Scene`. Until then the scene has none of the Clover objects.
4. Headset check (list in each phase's "Open" line below and in `clover-review/NOTES.md` §9.3).

**Next to build:** phase 4 surface 2, the save slots (three Knights from slot data; checkpoint, level and date; New
Game or Continue; gold hold; delete kept apart from DeleteAll; test empty, damaged and populated slots). Start by
reading `Assets/Scripts/Menus/SaveSlotMenu.cs`, `Assets/Scripts/Menus/Editor/SaveSlotMenuSetup.cs` and the UI audit's
§2.3/2.4. Then surfaces 3-6 (wrist and combat; shop and upgrades; Fairy, gates and special stages; death, victory and
events) and START-HERE section 4 (acceptance and rollback).

**How the tests were run** (scripts in `docs/clover-review/test-scripts/`; the paths inside them are this PC's:
`K:/Repository/429R`, Unity `K:/Unity/6000.3.10f1`, the Unity CLI at `C:/Users/Admin/AppData/Local/Unity/bin`, and a
temp scratch folder: change them on the new PC):

- A hidden Unity (`Unity.exe -batchmode -projectPath <repo> -logFile <log>`, ready when the log says `port:7801`),
  driven by `ev.sh FILE` (runs a C# method body), `run.sh NAME` (`_lib.cs` + NAME.cs), `nrun.sh NAME` (`_n.cs` +
  NAME.cs, the notice tests), `shoot.sh` (screenshots into `docs/clover-review/screenshots`). `b_start.cs` starts Play
  on the throwaway profile `_claude_test` with Steam off; `a_discard.cs` reopens the scene without saving and closes
  Unity.
- Before a run: back up `Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset` and export the Editor's
  PlayerPrefs (PowerShell: `reg export "HKCU\Software\Unity\UnityEditor\MeLikePie\Four Twenty Knight - 429" <file> /y`).
  After: put both back (Reset Options and the game itself change PlayerPrefs), delete the `_claude_test` save folder
  about 5 s after Play stops, never save the scene.
- Never use the user's real save slots for tests. No Steam, no push, no publishing.
- Offline compile check: `.claude/skills/unity-429r-playtest/scripts/csc_check.py <csproj> [extra.cs]` (needs
  `UNITY_EDITOR_DATA` set to the Unity `Editor/Data` folder).
- On this PC another Claude session ("429 game audit and documentation") shared Unity through a `UNITY_LOCK.txt` in
  the session notes folder; it was mid-run when the work stopped. On a new PC that lock does not exist.

**User decisions to keep:** keep the clover emblem on the shield screen (not the model's leaf); 2026-12-23 night (USER): NO clover badges on the plinth Knight, he is labelled "You", and he stands as the bare body (`Models/Knight_Armors/Pie_Knight.fbx`, `CloverKnight.bareModel`) wearing only the Knight Armor found this run (cleared by a new run, a game over, Reset Progress); no controller buzz on presses (buzz only on
dealing damage); body text Roboto Medium, titles Socake; Empty Slot never runs DeleteAll; Rest & Exit never quits by
itself; the scene is saved only by the user.

## Status

| Phase | What | State |
|---|---|---|
| 0 | Read the rules, look at the project, protect other work, baselines | done (2026-12-23) |
| 1 | Pause menu: Clover shield over the original PauseMenu, HUD hidden while paused | built + Play-tested in the Editor 2026-12-23 (all checks pass); scene not saved yet; headset check left |
| 2 | Knight mesh miniature, My Knight page, shield rim/icons, fonts, swatches, hover/press | built + Play-tested in the Editor 2026-12-23 (checks pass, open items below); scene not saved; headset check left |
| 3 | Help page for tips, save management (slot reset apart from DeleteAll), quit panel re-skin | built + Play-tested in the Editor 2026-12-23 (Rest & Exit page, Save Slot page, hold-to-confirm; Empty Slot never deletes options); scene not saved; headset check left |
| 4 | Loading, saves, wrist, shop, fairy, death, victory; acceptance and rollback | surface 1 (loading, tutorial, warning) built + Play-tested 2026-12-23; surfaces 2-6 and acceptance not started |

## Phase 0 notes

- Only `Assets/Scenes/2 Game Scene.unity` ships. The pause menu is `Game.Menus.PauseMenu` on **Pause Menu**; its
  panel is **Pause Menu Panel** (world-space canvas, scale 0.001, 380 x 762, inactive until the menu opens).
- `PauseMenu.cs` has another session's uncommitted change (`ExtraButton`). **The Clover work never edits
  PauseMenu.cs or PauseMenuSetup.cs.** Members other work relies on, kept as they are: `IsPaused`, `IsHeld`,
  `PauseChanged`, `BlockOpening`/`AllowOpening`, `IsOpeningBlocked`, `Resume`, `ToTheStart`, `ExtraButton`.
- Users of `ExtraButton` today: Dreamland ("Return to Rooftop"), Face Workshop ("Leave the Fight", red). Free Play
  (another session, coming) adds "Leave the Game" and "Other Games". The Clover home makes room for 3+ of them.
- Adventure / Face Workshop release flags: not touched.
- Baselines: the UI audit of 2026-12-22/23 (`docs/ui-audit/screenshots/`: 01 opening, 11 heart HUD, 13 pause,
  14 reset, 15 quit, 20 level-up card) plus the matched "before" pictures taken in the Clover test run.

## Phase 1: what was built

Files (all new, under `Assets/Clover429/`, plus one line changed in the heart HUD):

| File | What it is |
|---|---|
| `CloverPause.cs` | Sits on Pause Menu Panel. Builds the shield screen once, the first time the menu opens. Every key only presses the original control it stands for, so PauseMenu still owns opening, closing, time, sound, options and both ways out. |
| `CloverPlate.cs` | One flat UI shape from a few vertices (key, shield, disc, ring, crescent, custom outline). No textures, no extra material. A hit counts only inside the drawn outline. |
| `Editor/CloverInstaller.cs` | Tools > 429 Game > Clover Knight > Check / Install / Remove. Re-runnable: Install binds the same component again, never a second one. Sets the Knight pictures' import settings. Never saves the scene. |
| `KnightFront.png`, `KnightBack.png` | The handoff's Knight renders (1080 x 1080), imported at 512 max, sRGB, mipmaps, clamp, alpha is transparency. |
| `Assets/Scripts/Combat/PlayerHealthHUD.cs` | The heart HUD (and everything on its canvas: armor, buff timers, particles) is hidden while `PauseMenu.IsPaused`, back at once on Resume. The player's "Health" preference is kept. |

How it fits the original menu:

- The original panel's own parts (Background, Title, Tip, Buttons, Options) are hidden while Clover shows, never
  deleted. **Show Clover** off (Inspector) or Remove brings the original menu back as it was.
- The original **Quit** and **Reset Progress** boxes are used as they are. While one is open the shield steps aside;
  when it closes the home page comes back.
- Rest & Exit opens the original Quit box (it never quits by itself). At the boss it says **Leave Run**, the box
  says "No resting in the boss fight" and what a Re-Dream keeps, and the original menu already hides Get a Rest.
- Buttons others add with `ExtraButton` get keys of their own under Rest & Exit (red stays red). The originals stay
  alive, see-through and not hit.
- The hidden 7 s hold on the title (Reset Progress) is kept as it was. A visible reset waits for phase 3, because
  the original reset empties **all** PlayerPrefs (`DeleteAll`), not one slot.
- Tips moved to the Help page (Settings > Help).
- Placement: 0.85 m ahead, 4 cm under the eyes, turned with the head's yaw, world-stable (`offset`). **Near** puts it
  at 0.55 m and scales it down so it looks the same size, for poke.
- Size: 780 x 540 units at 0.001 = 0.78 x 0.54 m (540 instead of the handoff's 480, to match Approved.png's shape).

## Phase 1 test log

2026-12-23, hidden Unity, `_claude_test` profile: every check passed (table in `docs/clover-review/NOTES.md` §4).
One bug fixed during the run: `CloverPlate` needed `[RequireComponent(typeof(CanvasRenderer))]` (nothing was drawn).

Left for the headset: poke reach (Near option), the colours through post-processing, the FPS counter overlap, the
click sound, Quest frame time. Decided 2026-12-23 (user): **keep the clover** emblem of the handoff pictures, even
though the game's Knight.prefab has a leaf (NOTES.md §6.1); phase 2's miniature shows the clover.

Next step: the user runs Install on the scene (again after phase 2: it adds the Clover Knight child), tries it, saves the scene; then the headset check.

## Phase 2: what was built (2026-12-23)

User choices for phase 2 (2026-12-23): clover badges laid over the model's leaf (no change to the user's model or
texture); **no controller buzz** on press (user rule: buzz only on dealing damage); body text in **Roboto Medium**
(`Assets/Fonts/roboto/Roboto-Medium SDF.asset`); the visible save management waits for **phase 3** (the hidden 7 s
hold stays).

| File | What it is |
|---|---|
| `CloverKnight.cs` (new) | The Knight on the plinth: a copy of `Assets/Models/Knight.fbx` with only meshes and its Animator left (no scripts, physics, lights, sounds, camera; the opening's pipe left out), drawn straight in the menu (no second camera). Idle clip on unscaled time, only while shown (a PlayableGraph, stopped when hidden). Wears the Knight Armor found this run (Helmet, Chest, Boots from `Models/Knight_Armors`, attached by the skin's bind poses) and holds a copy of a Legendary Gear sword or shield in the hand that holds it (not a wrist socket). 4 clover badges over the 4 leaf emblems (helmet front, helmet top, both shoulders; spots found on the mesh from `Knight_Diffuse.png`). Drag turns it, a tap on the helmet nods, on the sword arm plays Pie_Victory as a flourish, a gentle sway after 6 s alone. Its hit area is the figure's outline, not the old picture's square. If it can't be built the pictures show as before. |
| `CloverKey.cs` (new) | On every key: pointed at, the face lifts 3.5 units; pressed, it sinks 3 and shrinks to 97.5%; the hit area never moves. Pointing is debounced (0.05 s in, 0.1 s out). Unscaled time, idle keys return at once. **Reduced Motion** (Settings > "Motion: Full / Less", PlayerPrefs `429 Game.Clover.ReducedMotion`): nothing moves (keys, nod, flourish, sway); colours still change, drag still turns. |
| `CloverPause.cs` | New **My Knight** page (from the gold nameplate): armor found (and armor points), gloves worn, what he holds, level and what each spent stat gives (`PlayerLevel.Describe`). Read only, with Back. A shared Stage (recess, plinth, Knight) shows on Home and My Knight. Rim bevel (light edge up, dark edge down). Roboto Medium for settings values, Help, My Knight. Keys built as Hit (fixed) + Look (moves). |
| `Editor/CloverInstaller.cs` | Also binds the body font and makes the **Clover Knight** child of the panel (off; the screen moves it onto the plinth), with the model, clips and armor. Remove also deletes that child. |

Not done in phase 2, on purpose: per-slot reset / save management (phase 3); controller buzz (user rule).

## Phase 2 test log

2026-12-23, hidden Unity, `_claude_test` profile, Steam off, three Play runs (details: `docs/clover-review/NOTES.md` §7).
Fixed during the runs: the copy's file pose isn't its rest pose (armor and badges were off): parts now go on by the
skin's bind poses; the figure's back half went behind the shield's face and the recess drew over it: it now stands
out by its reach at Facing +-20 degrees. Bracers left off the model (their file isn't in the Knight's space).

Fix round (same day, user "Fix them now"): held sword and shield now posed as in the approved picture (turned in the
model's space from the item's own shape and XR grab point); the figure is placed along the line from the eyes so it
shows exactly on the plinth (feet measured at the plinth from the eyes, the nameplate clear); figure height 290.

Open (fixed in phase 3 round, see NOTES 7.5): the sword shows partly behind the helmet's edge from the front; a drag-turn past +-20 degrees dips his back
behind the shield for a moment; the Knight is lit by the room (dark rooms not checked); Quest frame time not measured.

## Phase 3: what was built (2026-12-23)

- `CloverPause.cs`: Rest & Exit page (presses the original Re-Dream / Get a Rest buttons; text from the save code and
  this run's state; boss: Leave Run, no rest), Save Slot page (Settings > Save Slot) with Empty Slot N and Reset Options
  kept apart, a Confirm page with a 2 s hold. The hidden title hold is gone from the Clover screen. Titles of the new
  pages sit under the clover.
- `CloverHold.cs` (new): hold-to-confirm with a gold fill, unscaled time, drains when let go.
- `CloverKey.cs`: `ForgetChoice()` (Reset Options deletes the Motion choice too).
- `CloverKnight.cs`: bracers as two cuffs on the forearms, sword placed clear of the helmet, figure placed for the
  eyes every frame (leaning).
- `Editor/CloverInstaller.cs`: binds Re-Dream, Get a Rest and the Pause Menu; makes
  `Assets/Clover429/Generated/Clover Bracer Cuffs.asset` from the bracer mesh (the model is untouched).

## Phase 3 test log

All in a hidden Unity on `_claude_test`, Steam off: see `clover-review/NOTES.md` section 8.1. Re-Dream, Reset
Options, Empty Slot and Get a Rest were each run for real; Empty Slot deleted only slot 3 of the test profile and
kept PlayerPrefs; Reset Options wiped PlayerPrefs (the Editor's were backed up first and put back, byte-identical).

Open: headset check (text size, holding with a ray), Quest frame time, a damaged slot file and a practice stage not
tried, scene not saved.

## Phase 4, surface 1: what was built (2026-12-23)

Loading, tutorial and warning (START-HERE section 3, row 1). Details and test table: `clover-review/NOTES.md` section 9.

- `SaveNotice.cs`: "Loading..." now draws (it showed 0 characters), dots count up, the cauldron never fades to nothing.
- `TutorialNotice.cs`: Fit To Text, each page sized to its text with the footer under it (the Back Road page printed
  its footer over its text); `ReadProgress`, `IsAbove`.
- `HealthWarning.cs`: Warning First (before the opening's jolts), pause button blocked while it shows, Fit To Text
  (text at its full 26 px); `ReadProgress`.
- `Clover429/CloverNoticeSkin.cs` (new): the Clover look on the warning, tutorial pages and boards, loading screen and
  Saved sign, with a gold reading bar; Show Clover off = old look.
- Installer: Install Notice Skins / Remove Notice Skins.

Test (hidden Unity, `_claude_test`, one Play run): all checks pass. Open: headset check, the warning shown over the
rooftop before the opening's black, the other session's test bots now let the opening play, Quest frame time, scene
not saved.

Next: surface 2, saves (three Knights from slot data, checkpoint/level/date, New Game or Continue, gold hold, delete
kept apart).

## Phase 4, surface 2: save slots (2026-12-23 night, second PC)

The handoff zip was not on this PC, so this is a skin over the existing menu (not the planned three-Knights layout).
- `CloverNoticeSkin.cs`: new kind **SaveSlotMenu** on Save Slot Menu: shield rim and enamel with the clover badge,
  gold title; each slot a green Clover card (bright gold edge + lighter face when selected, read from the menu's own
  Outline mark); the hold to start is a gold bar along the card's bottom (the red fill is see-through); Start Game gold,
  Delete Save red, the delete box in the Clover face with Cancel (green) and Delete (red); the keys' tints go to their
  Clover faces; slot info and date in Roboto Medium. SaveSlotMenu.cs is unchanged and still owns everything.
- Installer: Install Notice Skins also skins the save-slot menu (run on the scene 2026-12-23; scene not saved).
- Checked: rendered in the Editor (screenshots p4_10, p4_11). Not in Play or the headset.
- Also that night (USER): the plinth Knight is "You", bare body + only found armor, no clover badges (p4_12); the
  opening's skip icon is a snowball on Christmas.

## Switch Slot + pause column + slot cards (2026-12-24, second PC)

Plan: `429-UI-Slots-Boxing.md` parts 2 and 3. Switch Slot run in Play without a headset (A > B > A > new slot); not in the headset; no scene save needed.
- `CloverPause.cs`: under Resume the slot being played ("Slot 2 - Level 8", its room) and **Switch Slot** (open book); Rest & Exit a
  little apart. New page Switch: Stay Here (gold) / Save & Choose; if the save fails, Retry / Back. While it can't be switched the key
  is dimmed and the reason shows. Added buttons (Free Play, Dreamland, Face Workshop) take the key's place. A key's label no longer
  runs into its icon.
- `CloverNoticeSkin.cs`: Delete Save's key is green while it is "Back to Slot N".

## Rollback

- Quick: untick **Show Clover** on Pause Menu Panel's CloverPause (the original menu shows).
- Notices: untick **Show Clover** on a CloverNoticeSkin (old look), or Remove Notice Skins. The layout fixes have their own
  switches: Fit To Text (TutorialNotice, HealthWarning), Warning First (HealthWarning), Dot Seconds 0 (SaveNotice).
- Full: Tools > 429 Game > Clover Knight > Remove (also removes the Clover Knight child), save the scene, delete `Assets/Clover429`, and undo the
  PlayerHealthHUD.cs change (`git diff Assets/Scripts/Combat/PlayerHealthHUD.cs`).
