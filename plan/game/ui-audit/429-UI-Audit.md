> Reference copy • [Open current project source](../../../docs/ui-audit/429-UI-Audit.md). If the files differ, use the current source.

# 429 UI Audit

Visual and technical audit of every UI in **Four Twenty Knight - 429** (429R), 2026-12-23.
Nothing in the game was changed: no scene, prefab, script, asset or setting was edited or saved (section 14.3).

Contents:
0. About this audit
1. Summary: the findings that matter most
2. Start of the game: opening, health warning, save slots
3. Pause menu and every setting
4. In-game HUD: health, armor, buffs, damage, FPS
5. Wrist inventory
6. Shop and upgrades
7. Tutorial boards and notices
8. Loading and saving
9. Game over and victory
10. Fairy navigation and gate selection
11. Minigame interfaces
12. Across all UIs: placement, text size, style, feedback, comfort, performance, duplicates
13. Screenshot index, with what was measured in each one
14. Not covered, and limits

## 0. About this audit

### 0.1 Legend
Every finding carries one of these labels:

| Label | Meaning |
|---|---|
| **VERIFIED** | Read directly in the scene file, a prefab, an asset or the code (file and line given), or seen in a screenshot taken for this audit |
| **MEASURED** | Read from the running game in Play mode (distances, angles, text sizes, TMP line counts) |
| **ASSUMPTION** | A likely effect that was not checked, usually because it needs the headset. Treat it as a question, not a fact |

Units:
- **dmm** = millimetres of letter height (TMP em) per metre of distance. 1 dmm ≈ 0.057°.
- **Guide (ASSUMPTION):** a common VR rule of thumb is that body text should be at least about 20 dmm, and that text under about 14 dmm is hard to read. The project has no rule of its own. It must be checked in the headset.
- "Head-locked" = a child of the camera: it moves with every head turn.
- "Off-axis" = the angle between where the head looks and the UI's centre.

### 0.2 How it was done
1. **Static reading.**
   - Read the shipping scene `Assets/Scenes/2 Game Scene.unity`. It is the only scene enabled in the build settings.
   - Mapped every GUID to its asset, and dumped all 15 scene canvases with their RectTransforms, TMP fonts, sizes and colours, Image colours, button tints and FSM links.
   - Read every UI script under `Assets/Scripts` and the PlayMaker custom actions.
   - The drafts of sections 2-12 were written from this reading. File and line numbers are given in each finding.
2. **Play mode.**
   - A hidden batch-mode Unity 6000.3.10f1 ran on this project, with the scene opened from disk and never saved.
   - It used the throwaway save profile `_claude_test` (slot 3) with Steam off. The profile was deleted afterwards.
   - A capture script added a temporary camera ("UIAuditCam", FOV 40). It framed each UI's graphics straight on, rendered a 1280 x 800 PNG, rendered the player camera (`Camera.main`) as `<name>_eye.png`, and then destroyed both.
   - The same script measured the head-to-UI distance, the off-axis angle and the height above or below the eyes. For every active TMP text it also logged the font, size, em, dmm, line count and whether TMP flags it as overflowing its box.
3. **Getting to each UI.**
   - The opening, health warning, save menu, start rooftop, walk signs, pause menu, real tutorial pages and gate 1 were reached **through the real game flow**.
   - Menus that need a gesture or a held button were opened by calling their own public method (for example `Shop.Open()`, `LevelUpMenu.Open()`).
   - Minigames were played through the game's own **Stage Practice** (`Bonus/Trials/StagePractice.cs`). That is the Editor-only practice mode, and it compares the campaign before and after each run; all 6 runs ended clean. A round's start chest was opened by sending its `Chest_Control` FSM the FINISHED event, instead of punching it.
   - Anything forced for a picture is labelled **forced** in section 13.

### 0.3 Environment
- Unity 6000.3.10f1, URP, XR Interaction Toolkit, TextMeshPro, PlayMaker. Branch `main` at commit `74c6b17f` (2026-12-17), **plus the uncommitted working tree** (177 changed or new paths on 2026-12-23, most of them from other work sessions). This audit describes that working tree.
- **Editor-only content (VERIFIED):** `Assets/Resources/Adventure Settings.asset` is set to Editor Only. In the Editor, the shorter Adventure flow and its choice boards run; **builds don't have them**. Face Workshop is also Editor Only. Both are marked where they appear.
- No headset was used. The camera stood at the XR rig's no-headset height (about 0.95 m above the floor), and the hands were in their default poses. See section 14.

## 1. Summary: the findings that matter most

Ranked by how much a player would notice. Each item points to its section and screenshot.

### 1.1 Text that is broken, cut off or overlapping (VERIFIED in Play)
1. **"Loading..." never shows.** The line needs 70.2 px but its box is 70 px tall. Its overflow mode is Ellipsis, so TMP draws **none** of it (0 characters). Players see only the cauldron and the reminder. (8.1, screenshot 07)
2. **Tutorial Notice pages with no picture and 3+ body lines collide.** On the Back Road board, "Pull a trigger to go" prints on top of "No teleport here.", and the last line runs below the panel. Two-line bodies (WORKING SITE, COOK AND DEFEND) just fit. (7.1, screenshot 24)
3. **Wrist inventory names are cut off with no "…":** "Boss See", "Bus Boon", "Pumpkin Can", "Candy Corn". The name boxes are 60-76 px wide; the names need 65-122 px. (5, screenshot 17)
4. **The heart HUD draws over the pause menu.** The heart is head-locked about 17° left of centre, which is exactly the pause panel's left edge at 0.6 m. Its overlay material ignores depth, so "120" covers the Height "−" button. (3, screenshot 13_eye)
5. **The buff timers overflow their boxes** (TMP flags both). They hang below the heart canvas with no icon or name. (4.1, screenshot 11)
6. From code: the armor HUD's "-8" / "+5" pop rises through the armor icon, and a 5th item kind in the wrist inventory draws past its background. (4.2, 5)

![Back Road board: footer over the body](../../../docs/ui-audit/screenshots/24_tutorial_notice_long_text.png)

### 1.2 VR comfort (VERIFIED from code and pictures)
1. **GAME OVER "HEE HEE" face**: head-locked **0.25 m** from the eyes, 0.29 x 0.38 m (about 60° x 74°), and it shakes. (9.2, screenshot 27_eye)
2. **Opening camera jolts** (6 cm per slap, a 2 cm shake for 1.2 s) happen **before** the health and safety warning is shown. (2.1)
3. **Green-path teleport**: a surround tube spinning at 150°/s for 1.5 s, then a 0.16 s full-view green flash. (10.5)
4. **Death glass** (back road): a frozen frame head-locked over 128° x 112° for up to 30 s. (9.3)
5. **10 UIs are head-locked.** Placement distances run from 0.25 m to 29 m with no shared rule. (12.1)
6. **Pause menu**: Resume and Quit sit 34-37° below the eye line. (3)
7. **Things to the side or above:**
   - The walk signs are 89° off to the side and 3.6 m above the eyes at the start (screenshots 09, 10).
   - The Totem countdown is 44° off and 1.2 m up (31).
   - The Snowman Bridge rules sign is 57° to the left, and the round clock was already running when the stage opened (37).
   - In my forced spot by the Fairy, the first real tutorial page ("THIS IS YOUR ENEMY!") floated **behind** the player (177° off-axis). Whether a normal run hits this is not known (29).

### 1.3 Text size: the important texts are the smallest (MEASURED and VERIFIED)
- Front-end texts that a first-time player must read sit at or under the guide:
  - Health and safety body: 17 dmm as shown, 12 dmm at its smallest auto size.
  - Save-slot dates: 11 dmm at the smallest auto size.
  - Level-up card body: 18 dmm.
  - Tutorial footer and page number: 16-17 dmm.
  - Congratulation body: 20 dmm (13 dmm at its smallest).
- Minigame signs are 3-8× the guide: the Totem digits are 171 dmm, the gate HUD line 117 dmm. (12.2, 13)

### 1.4 Feedback (VERIFIED)
- **No UGUI button has a hover sound**, and hover tints are only 4-10%.
- Silent or nearly silent: pause toggles, Quit and Back, Fairy cards and arrows, Seed Lock rows, the level "+" (a spatial ka-ching only), and the delete box's Cancel.
- Reading delays (health warning 4 s, Tutorial Notice 1.5 s) have no countdown, so early presses do nothing with no sign why.
- **The 7 s hidden reset** (hold the pause title) has no hint, fill or sound. It runs `PlayerPrefs.DeleteAll()`, which the confirm text doesn't mention. (3)
- The hold-to-**start** fill on a save slot is red, the colour family of Delete. (2.3)

### 1.5 Style (VERIFIED)
- One font (Socake SDF, 95 ASCII characters). Its only fallback is Roboto-Bold. Runtime boards use faux bold and italic, which the project's own Socake menu removes from scene texts. (12.3)
- Panel backgrounds use about 7 dark purples, plus green (Fairy), navy (Adventure) and wood (tip board, walk signs, "above" notices). There are 6 warning reds and 4 golds.
- **One notice, two looks**: the start pumpkin's real tutorial is page 1 on a wood-framed board over the pumpkin, then page 2 on the dark navy panel. (7.1, screenshots 29 and 30)
- **Difficulty names differ**: bowling uses EASY / NORMAL / HARD, Sparring uses EASY / HARD / EXPERT. (11.6, 11.8, screenshots 38, 39)
- Shop rows show asset-like names, "Paper Box 0" and "Flip Flop R". The currency reads "You have 12 Wrap". (6.1, screenshot 18)

### 1.6 Not live yet (VERIFIED)
- **The BONUS ZONE reword is not in the scene.** The real gate-1 path in Play still shows "WORKING SITE / Love u! I'll finish it soon" (screenshot 41). The menu exists, but the scene was not re-run and saved (backlog WORK-01).
- The Adventure choice, rest and rooftop boards run in the Editor only.
- Copy to check: the Congratulation panel says "New game content is still on working" (screenshot 26). The pause tip says "candy's wrap".

### 1.7 Performance and code health (VERIFIED from code)
- Strings are rebuilt every frame in 10 minigame HUDs. Every Whack popup leaks a material, and so does each FPS-counter scene reload. Cauldron panels are destroyed and rebuilt on every change. The wrist inventory bakes the hand mesh every frame while shown. There are 12 graphic raycasters, some on panels with nothing to press, and up to 5 realtime lights on the revive coins. (12.6)
- Duplicates: 5 world-canvas builders, 4 word-for-word copies of the gaze-follow code, 3 notice systems, 3 fade systems, 4 copies of the 3D board-maker, 3 head-follow HUD lines. Obsolete: the Start Scene UI, `BreakableHealthBar`, and `XRI_Examples` (122 MB; one material used). (12.7)
- **Console error on every scene load (VERIFIED in Play):** "Script error (FaceBoard): Start() can not take parameters". It comes from a private `Start(int who, Vector2 at, bool eraser)` at `Assets/Scripts/FaceWorkshop/FaceBoard.cs:239` (Unity treats any method named `Start` as the message).

## 2. Start of the game: opening, health warning, save slots

### 2.1 Opening cutscene
| | |
|---|---|
| **Built from** | `Assets/Resources/Opening_Battle.prefab` (3.5 MB of YAML), loaded by `Resources.Load` and instantiated at boot (`Menus/OpeningCutscene.cs:517-532`). Set-up menu: Tools > 429 Game > Menu > Set Up Opening |
| **Started by** | `HealthWarning.Start` (`Menus/HealthWarning.cs:101`) |
| **Made at run time** | Eyelids: a sphere on the camera with `Data/Effects/Eye Lids.mat` (`MakeLids` :1757). Skip icon: a world canvas with `Disc`, `Ring`, `Fill` (radial), `Pumpkin`, `Face` (`MakeSkipIcon` :1836), shader `429/UI Overlay` |
| **Skip icon placement** | 128 px at 0.00117 m/px = 0.15 m, 1.2 m ahead and 0.42 m down, follows the head with lag |
| **Interaction** | Hold any controller button (or Space or Enter). The icon shows after 0.3 s; the opening skips at 2.5 s |
| **Sound** | Many voice, slap, laugh, roar and whistle clips, plus a low-pass "muffler" on the listener. It mutes other speakers |
| **Input lock** | `PauseMenu.BlockOpening`; select, hover, locomotion and ray lines are off (`LockPlayer` :1717-1743). `Time.timeScale` is not changed |

Findings:
- VERIFIED: it plays on **every launch** until a slot is picked (`playedThisLaunch` only, `:519`).
- VERIFIED **comfort**: the camera rig moves on its own. `SlapJolt` moves `CameraFloorOffsetObject` 6 cm sideways per slap (`:808-826`). `RoarRumble` shakes it 2 cm for 1.2 s (`:831-849`). This happens **before** the health and safety warning is shown.
- VERIFIED: the skip icon has no words, and its textures are drawn pixel by pixel on the first hold (`MakeSprite`).
- ASSUMPTION: the 3.5 MB prefab, loaded synchronously at boot, causes a load hitch. First-time players may not find the skip.
- MEASURED (screenshot 02): the skip icon is 0.15 m wide at 1.27 m, 19° off-axis and 0.42 m below the eyes.

### 2.2 Health & safety warning
| | |
|---|---|
| **Scene object** | `Health Warning/Health Warning Panel` (children `Background`, `Title`, `Body`, `Continue`) |
| **Script** | `Menus/HealthWarning.cs` (`Show` :110, `FollowGaze` :150). Set-up menu: Set Up Health Warning (`Menus/Editor/HealthWarningSetup.cs:32`) |
| **Canvas** | 900 x 680 px at 0.001 = **0.90 x 0.68 m**, 1.5 m ahead, re-centres when the gaze is more than 35° away |
| **Text** | Title "HEALTH & SAFETY WARNING" 44 px gold #FFCC4C. Body 25.25 px (auto 18-26) white = 12-17 dmm at 1.5 m. Footer "Pull either trigger to continue" 28 px gold |
| **Interaction** | Either trigger (or Enter or Space) after 4 s of reading time. A punch also closes it. Fades 0.6 s. Shown once per launch |

Findings:
- VERIFIED: the warning comes **after** the opening's camera jolts (`:101-106`).
- VERIFIED: in the first 4 s, trigger presses are ignored with no sign of why (`:136`). There is no countdown and no sound for show, close or press.
- VERIFIED: it doesn't check `PauseMenu.IsPaused`. The pause menu (0.6 m) can open in front of it, and the trigger that presses Resume also closes the warning.
- MEASURED (screenshot 03): 1.50 m away; the body rendered at 25.3 mm = 17 dmm, in 15 lines.
- VERIFIED: the body text can shrink to 18 px = 12 dmm at 1.5 m. That is under the 20 dmm guide (threshold is an ASSUMPTION, see 12.2) for the longest text in the game.

### 2.3 Save-slot menu
| | |
|---|---|
| **Scene object** | `Save Slot Menu/Save Slot Panel`. Children: `Background`, `Title` "Choose a Save", `Slot 1-3` (each: `Hold Fill`, `Title`, `Info`, `Date`), `Delete Save`, `Start Game`, `Confirm Delete` |
| **Scripts** | `Menus/SaveSlotMenu.cs` (`Open` :238, `Refresh` :272, `Select` :333, `StartSlot` :394), `PressAndHold.cs`, `Save/SaveManager.cs` (`SlotSummary` :250) |
| **Set-up menus** | Set Up Save Slot Menu / Update Save Slot Menu Look (`Menus/Editor/SaveSlotMenuSetup.cs:64, :278`) |
| **Canvas** | 640 x 620 px at 0.001 = **0.64 x 0.62 m**, 1.3 m ahead, 5 cm below the eyes, lazy gaze follow |
| **Text** | Title 50 px gold. Slot title 40 (min 24). Info 30 (min 18) = 14-23 dmm. Date 22 (min 14) = 11-17 dmm. Buttons 24-40 |
| **Colours** | Panel #140F1F 96%. Slots #332B52. Start #4C9452. Delete #993847. Hold fill #CC1F1F |
| **Interaction** | Ray or poke, trigger to click. Click a slot to select it. Hold a slot 2 s to start it (1 s with both triggers); the red fill grows and drains back in 0.35 s. Start Game starts the selected slot. The latest slot is pre-selected |
| **Sounds** | Kenney `select_002.ogg`, `confirmation_002.ogg`, `close_002.ogg` at 0.6 |
| **Hand-off** | Start: headset fades out 0.6 s, loading screen for at least 3 s, GAMESTAGES "Resume?" (Go To Checkpoint) runs in the black, `PauseMenu.Hold` until `Checkpoints.HasResumed`, fade in 0.8 s |

Findings:
- VERIFIED: the hold-to-**start** fill is red, the same colour family as Delete. Starting a game reads as danger.
- VERIFIED: hover feedback is nearly invisible. The highlight tint is 0.9 on slots (#E6E6FF) and 0.96 on buttons. There is no hover sound: the interactors' UI hover events have no listeners.
- VERIFIED: `savedLine` = "Lvl.{0} - {2}" leaves out `{1}` (the room), so the `roomNames` table is never shown (`SaveSlotMenu.cs:77`; scene line 201628).
- VERIFIED: all three save files are read synchronously when the menu opens.
- VERIFIED: a damaged slot shows "Damaged" but starts fresh when picked (already backlog SAVE-02).
- MEASURED (screenshot 04): 1.30 m away; the "Delete Save" label is 18 dmm.

### 2.4 Delete-slot confirmation
- **Object (VERIFIED):** `Save Slot Panel/Confirm Delete`, an Image #2B0D17 stretched over the whole menu that blocks rays. It holds `Heading` "Delete Slot N?" (48 px), `Message` "Can't be undone." (28 px, alpha 0.6), `Cancel` (#404C85, left) and `Delete` (#993847, right), both 220 x 76 px.
- **Flow (VERIFIED):** `AskDelete` (`:359`) → `DeleteSelected` (`:377`). The delete sound plays only if the delete works. Clicks behind the box are refused (`:338`).
- VERIFIED: the box names only the slot number, not its level or date (`:363`). There is no "deleted" message; the only feedback is the sound and the slot reading "Empty".
- VERIFIED: Cancel uses the same blue as the pause menu's option buttons.
- MEASURED (screenshot 05, forced over an empty test slot): heading 37 dmm, message 21 dmm.

## 3. Pause menu and every setting
| | |
|---|---|
| **Scene object** | `Pause Menu/Pause Menu Panel`. Children: `Background`, `Title` "Paused" (PressAndHold), `Tip`, `Buttons` (`Resume`, `Quit`), `Options`, `Reset Progress`, `Quit Choice` |
| **Script** | `Menus/PauseMenu.cs` (`Pause` :315, `Resume` :335, `PlacePanel` :602). Set-up menus: `Menus/Editor/PauseMenuSetup.cs:41` (+ Update Quit Choice :437, Fit Reset Buttons :460) |
| **Opens with** | Left menu button, **right A**, or Esc (`PauseMenu.cs:228-230`). Builds also pause on focus loss |
| **Canvas** | 380 x 762 px at 0.001 = **0.38 x 0.76 m**, placed once 0.6 m ahead and 0.1 m down, then fixed in the world |
| **Effect** | `Time.timeScale` = 0 and `AudioListener.pause` = true |
| **Text** | Title 36 px white. Tip 21 px italic. Options 24 px (40 dmm at 0.6 m). −/+ 32 px |
| **Sounds** | `ui_menu_open.wav` / `ui_menu_close.wav` at 0.8; volume tick `select_001.ogg` at 1.0 |

Every setting (scene labels, `PauseMenu.cs:458-518`):

| Setting | Values | Stored in |
|---|---|---|
| Arm swing | hold X / no button / off | PlayerPrefs |
| Height | − / + (10 cm steps), label "Height: normal" | PlayerPrefs, moves the panel too (`:480`) |
| Comfort vignette | low / medium / high / off | PlayerPrefs (`ComfortVignetteLevel.cs`) |
| Damage numbers | on / off (default **off**) | `429 Game.DamageNumbers` |
| Health | shown / hidden | `429 Game.HealthHUD` |
| High Eye | on / off | PlayerPrefs |
| FPS | on / off | `429 Game.ShowFps` |
| Volume | − / + in 10% steps | `429 Game.Volume` (`GameVolume.cs:20-31`) |
| Reset progress (hidden) | hold the title 7 s → "Reset progress?" → Cancel / Reset & restart | wipes the slot **and** `PlayerPrefs.DeleteAll()` (`:395`) |
| Quit | "Leaving?" → Re-Dream / Get a Rest (hidden at the boss) / Back arrow | saves |

Findings:
- VERIFIED **reach and comfort**: the panel is 0.76 m tall at 0.6 m. It spans about 25° above to 39° below the eye line. Resume and Quit sit at the **bottom**, about 34-37° down: the most-used buttons are the hardest to see.
- VERIFIED: the option toggles, Quit and the Back arrow make **no click sound**. Only open, close and volume do.
- VERIFIED: the "Reset progress?" text says "your other slots are kept". But it also clears every option, tutorial flag and the health-warning flag (`PlayerPrefs.DeleteAll`, `:391-405`), and the text doesn't say so.
- VERIFIED: the 7 s hidden reset has no hint, no progress fill and no sound. Only the title tints red.
- VERIFIED: there is **no turn setting**. `SetTurnTypeFromPlayerPref` on the XR Origin reads `UseSnapTurn`, but only the unused Start Scene writes it (already backlog COMF-01).
- VERIFIED: the FPS label is bold (style 1); every other label is regular. The option rows were saved at uneven heights (44 vs 72 px; FPS 100 x 100 until the layout runs).
- VERIFIED: `ExtraButton` (`:296`) hangs a 60 px button 12 px below the background.
- VERIFIED: the tip text has "candy's wrap" (should be "candy wrap").
- VERIFIED (screenshot 13): "Comfort vignette: medium" fits its button in the render.
- MEASURED (screenshots 13-15): 0.61 m away, centre 0.10 m below the eyes. Option labels 36-39 dmm. The reset message is 34 dmm in 6 lines; the "Leaving?" message 30 dmm in 6 lines.
- VERIFIED (screenshot 13_eye) **overlap**: the head-locked heart HUD draws over the pause menu. The panel's left edge is about 17° left of centre at 0.6 m, the same angle as the heart, and the heart's overlay material ignores depth, so "120" covers the Height "−" button.
- ASSUMPTION: right A doubles as a combat button, so it may open the pause menu by accident.

## 4. In-game HUD: health, armor, buffs, damage

### 4.1 Health heart HUD
| | |
|---|---|
| **Scene object** | `Complete XR Origin Set Up With Hand Presence/XR Origin/CameraOffset/Main Camera/Canvas` |
| **Children** | `Plate` (off), `HealthBar` (`Tank`, `Fill`, `Crack`, `Web`, `Shine`, `Flash_damage_red`, `Flash_heal_green`, `Bonus Sparkles`, `Buff Smoke`), `Health Number`, `Health Change`. Built at run time: `Candy Buff`, `Buff Timers` (`PlayerHealthHUD.cs:290-310`, `:773-820`) |
| **Scripts** | `Scripts/Combat/PlayerHealthHUD.cs`. FSMs on the XR Origin: **PlayerHealth** (turns the canvas on for hits and heals, plays the two flash particle FSMs), **Info** (`Init`, `Deactivate All`) |
| **Set-up menus** | Tools > 429 Game > Player > Set Up Health HUD / Update Health HUD / Add Web To Health HUD / Add Buff Smoke To Health HUD |
| **Canvas** | World space, 380 x 150 px at 0.00045 m/px = **0.17 x 0.07 m** |
| **Placement** | **Child of the camera (head-locked)**: 0.47 m ahead, about 16° left and 9° up |
| **Font / material** | Socake SDF. `Data/UI/HUD Text Overlay.mat` (TMP Mobile Overlay) and `HUD Image Overlay.mat` (`Shader/UIOverlay.shader`, ZTest Always, queue Overlay-1): draws over walls and hands |
| **Text** | Number 84 px = 37.8 mm (80 dmm). Change pop 50 px. Buff timers 40 px = 18 mm. Candy buff auto 16-30 px = 7-13.5 mm |
| **Colours** | Heart #ED2933, tank #380A0F; bonus green, poison purple, low-health red |
| **Interaction** | None. Fades out 3 s after a change (0.5 s fade). Stays up at ≤25% health and during buffs, web, poison or no-teleport. Pause menu "Health: shown/hidden" switches it off |
| **Animation / sound** | Lub-dub heart scale, heal pop, web pop and shake, rising "-8". `Audio/SFX/heartbeat_loop.wav` (2D) at low health |

Findings:
- VERIFIED: head-locked to the camera at 0.47 m. It is small, off-centre and fades, so the comfort risk is low, but it is one of 10 head-locked UIs (see 12.1 and 12.5).
- VERIFIED: the buff timers and candy-buff text have no outline or backing plate. `HUD Text Overlay.mat` has outline 0. The timer `Plate` is copied from the inactive `Plate` and never switched on (`:790-798`). Over a bright sky they can be hard to read (ASSUMPTION; not checked in the headset).
- VERIFIED: `Health Number` has no auto-size and its overflow mode is Overflow, in a 220 px box. ASSUMPTION: 4-digit health would spill past the box.
- VERIFIED: the `Slider` on `HealthBar` has no fill rect and nothing reads it. It is a leftover.
- ASSUMPTION: `number.SetText` (`:502`) and the colour lerp (`:469`) run every frame, which rebuilds the text mesh every frame.
- MEASURED (screenshot 11, buffs forced): 0.50 m away, 17-18° off-axis. Number 75 dmm. Buff timers 18 mm = 36 dmm; TMP flags **both timer texts as overflowing** their boxes, and they draw below the canvas edge. The last-10-s timer is red.

### 4.2 Knight armor HUD
- VERIFIED: no prefab and no scene object. `KnightArmorHider.cs:506` adds `Knight Armor/Icon` (sprite `Images/Knight_Helmet_Bar.png`) and `Amount` (a copy of the change text, auto 14-66 px) to the health canvas at run time (`KnightArmorHUD.cs:40-84`).
- VERIFIED **overlap**: the group sits 102 px above the number, at y 62-134 on a canvas that ends at ±75 px. The "-8" or "+5" pop starts at y 52 and rises 40 px through the armor icon (`:134`, `:512`).
- VERIFIED: it updates on change events only (no Update). It dims to 35% when the armor is broken. It has no sound.

### 4.3 Buff display
- VERIFIED: there is no buff HUD of its own. Boong buffs show as countdown numbers only ("0:57", 40 px) under the heart, with white smoke round it (`PlayerHealthHUD.cs:704-745`). There is no icon and no name.
- VERIFIED **colour clashes**:
  - Bone Boong (0.96, 0.93, 0.84) (`PlayerBuffs.cs:357`) is almost the web timer's colour (0.945, 0.937, 0.91) (`PlayerHealthHUD.cs:200`).
  - Green Boong (0.45, 1, 0.45) is the same as the heal colour.
  - Bus Boong (1, 0.86, 0.2) is close to the candy-buff gold (1, 0.84, 0.35).
- VERIFIED: timers turn red and blink in their last 10 s.

### 4.4 Guard shield
- VERIFIED: the shield goes up with no visual and no sound, by the user's choice (`GuardShield.cs:8-17`). Nothing on screen shows that it is up or how much is left (`GuardShield.Left` has no reader).
- VERIFIED: when it breaks, `Shards.Make` (`:193-264`) builds a world canvas 0.5 m ahead (0.6 m across, 44 image shards, 0.8 s), with the shatter sound.

### 4.5 Damage numbers
- VERIFIED: made at run time (`DamageNumbers.cs:121-140`). Each number is a 3D TextMeshPro in Socake with `Resources/Damage Number.mat` (overlay shader, outline 0.22). It is pooled, up to 20.
- VERIFIED: size is constant at 2.4° of view; ×1.35 for big hits, ×1.6 for kills. Red (1, 0.16, 0.12) or orange. Pop 0.6→1.25→1, then a 0.25 m rise over 0.9 s.
- VERIFIED: **off by default** (PlayerPrefs `429 Game.DamageNumbers` = 0, `:98`), switched on in the pause menu. Hidden while the game is paused.
- VERIFIED: it rescans `PlayMakerFSM.FsmList` every 0.5 s, and allocates a little on each spawn (`ToString`, `GetComponentsInChildren`).

### 4.6 Obsolete HUD code
- VERIFIED: `Core/BreakableHealthBar.cs` is used by no scene, prefab or asset. Damage numbers replaced it. It still uses reflection and a `Debug.Log` on every hit (`:52-165`).

### 4.7 FPS counter (pause-menu option)
- VERIFIED: `Menus/FpsCounter.cs` builds itself (`Make` :52, DontDestroyOnLoad). It parents a 3D TextMeshPro to the camera at (−0.24, 0.19, 0.8), scale 0.028, fontSize 10. Its material copies the Damage Number overlay shader, with a black outline. White, yellow under 60 fps, red under 45. The text is rebuilt 4 times a second.
- VERIFIED: after each scene reload it makes a new material without destroying the old one (`:99`).
- ASSUMPTION: at about 17° left / 13° up it sits close to the heart HUD (16° left / 9° up), at a different depth, and both draw over everything.

## 5. Wrist inventory
| | |
|---|---|
| **Scene object** | `…/CameraOffset/Left Controller/Wrist Inventory` |
| **Children** | `Background`, `Title` "Inventory", `Rows` (`Empty` "???", `Row Template` with `Icon`, `Name`, `Count`) |
| **Scripts** | `Inventory/WristInventoryUI.cs`, `WristInventoryRow.cs`, `PlayerInventory.cs` (scene object `Inventory`) |
| **Canvas** | 160 x 200 px at 0.0008 = **0.13 x 0.16 m** |
| **Placement** | 3 cm above the left hand, turned to the head every frame |
| **Text** | Title 22 px = 17.6 mm. Rows 16 px = 12.8 mm (MEASURED 0.48 m from the eyes in the default hand pose → 27 dmm; title 36 dmm) |
| **Interaction** | Shown while **left Y** is held. Fades at speed 6 on unscaled time. No sound |

Findings:
- VERIFIED: the panel height is fixed at 200 px with no ContentSizeFitter. The 148 px row area fits about 4 rows, so a 5th kind of item draws past the background.
- VERIFIED in Play (screenshot 17) **names cut off**: "Boss Seed" shows as "Boss See", "Bus Boong" as "Bus Boon", "Pumpkin Candy +HP" as "Pumpkin Can", "Candy Corn +SPD" as "Candy Corn". The name boxes are 60-76 px wide; the names need 65-122 px. Overflow mode is Truncate with no wrap, so there is no "…".
- VERIFIED: "???" is the empty-state text. It doesn't say what to do.
- VERIFIED (performance): while it is shown, it runs `SkinnedMeshRenderer.BakeMesh` and `GetVertices` on the hand every frame (`:146-185`).
- VERIFIED: the button mapping is inconsistent. The inventory opens on left Y; the shop opens on right B.

## 6. Shop and upgrades

### 6.1 Candy shop panel
| | |
|---|---|
| **Scene objects** | `Candy Shop` (`Shop.cs`, 4 items, restock every 42 s). Panel: `…/CameraOffset/Right Controller/Shop Panel` |
| **Children** | `Background`, `Title` "Candy Shop", `Close` "X", `Money` (`Icon`, `Amount`, `Restock`), `Rows` (`Row Template`), `Special` (`Title`, `Special Row`), `Status` |
| **Scripts** | `Shop/Shop.cs`, `ShopPanelUI.cs`, `ShopItemRow.cs`, `ShopCatalog.cs` |
| **Set-up menus** | Tools > 429 Game > Shop > Set Up Candy Shop / Rebuild Shop Panel / Add Countdown And Special Of The Day |
| **Canvas** | 420 x 464 px at 0.0006 = **0.25 x 0.28 m**. Grows 58 px per extra candy row (`ShopPanelUI.cs:205-220`) |
| **Placement** | On the right hand, tilted 45°, turned to the head every LateUpdate (`:110-117`) |
| **Text** | Title 30 px = 18 mm. Names and prices 22 px = 13.2 mm. Restock 18 px (auto down to 12) = 10.8 → 7.2 mm. Status 20 px italic |
| **Interaction** | Shown while **right B** (or the menu button) is held. Buy with the left hand by poke or ray. 0.4 s click guard after a restock. It won't open while the game is paused. A legendary offer buzzes the right controller twice (0.8) |
| **Sounds** | `shop_open.wav`, `shop_buy_success.wav`, `shop_buy_fail.wav` |

Findings:
- VERIFIED: the close "X" target is 48 px = 29 mm square, small for a ray.
- VERIFIED: the restock line can shrink to 7.2 mm.
- MEASURED (screenshot 18, default hand pose): 0.54 m away, 5° off-axis. Title 32 dmm, names and prices 24 dmm, restock 19 dmm (13 dmm at its smallest auto size).
- VERIFIED (screenshot 18): rows show asset-like names, "Paper Box 0" and "Flip Flop R". The money line reads "You have 12 Wrap". Prices the player can't afford turn red, the one affordability cue.
- VERIFIED: the player must hold B on one hand and buy with the other, so they can't browse hands-free.
- VERIFIED: `shop_buy_success.wav` also plays for a level-up point and the revive clover. `shop_open.wav` is also the level menu's open sound.

### 6.2 Level-up menu (upgrades)
| | |
|---|---|
| **Scene object** | `Player Level/Level Up Menu/Level Up Panel` |
| **Children** | `Background`, `Level`, `Points`, `EXP Bar` (`Fill`, `EXP`), `Rows` (`Row Template` with `Texts`, `Name`, `Effect`, `Points`, `Plus`), `Hint`, `Bonus Arrow`, `Bonus Stats Panel` (`Title`, `Points`, `Rows`) |
| **Scripts** | `Level/LevelUpMenu.cs`, `LevelUpStatRow.cs`, `PlayerLevel.cs`, `FistBump.cs` |
| **Set-up menus** | Tools > 429 Game > Player > Set Up Level System / Add Bonus Stats Panel |
| **Canvas** | 640 x 738 px at 0.001 = **0.64 x 0.74 m**. Plain Socake material (not overlay) |
| **Placement** | When opened: 0.85 m ahead, 0.1 m down, by head yaw; then fixed in the world |
| **Text** | Level 40 mm, names 26 → 14 mm, effect 19 → 14 mm, hint 19 mm (22 dmm) |
| **Opening** | Only by the double fist bump (user rule): arms wide, then fists hit in the middle, twice within 3 s. Each bump gives an FX, two sounds and a 0.6 rumble |
| **Interaction** | Point at "+" and pull the trigger (ray or poke). Closes on a trigger click outside it (0.5 s grace), walking 3 m away, pause, or a punch. The game keeps running |
| **Sounds** | Open `shop_open.wav`, close `close_UI_menu.wav`, point `shop_buy_success.wav`. All via `PlayClipAtPoint` (spatial, makes a temporary object) |

Findings:
- VERIFIED: the **Bonus Stats panel opens too far right**. Its pivot is at x 0, it is anchored at the right edge +84 px, and it is 600 px wide. It ends 1.0 m right of centre at 0.85 m, about 50° off-axis.
- VERIFIED: rows give no hover sound. Feedback is colour tint only (hover 1.0, press 0.6).
- VERIFIED: the gesture is the only way in, and the only explanation is the level-1 card (8 s, see 6.3).
- ASSUMPTION: as a plain world-space panel it can sink into a wall when opened close to one.
- MEASURED (screenshot 19): 0.86 m away, 0.10 m below the eyes. Level 43 dmm, stat names 29-30 dmm, points 26-28 dmm, hint 20 dmm. The Bonus Stats panel was not captured: it opens only with bonus points.

### 6.3 Level-up notice and flying cards
- VERIFIED: the scene has a pausing `Level Up Notice Panel` (820 x 400 px at 0.001, "LEVEL UP!" 52 px gold, body 28 px). But `levelNoticesFlyOut` = 1, so level notices fly out as **UnlockCards** instead. The pausing panel and trigger path (`LevelUpNotice.cs:353-375`) are only used by other callers.
- VERIFIED (`UnlockCard.cs`): each card copies the notice panel into a new world canvas. It flies from the chest in 0.45 s to 1.25 m ahead, faces by yaw, bobs 1.5 cm and stays put. Up to 3 cards stack 0.3 m apart. A hit at ≥1.2 m/s, or a punch, shatters it (36 shards, glass sound).
- VERIFIED **overlap**: a level card is 0.32 m tall (400 px × 0.001 × 0.8) but the stacking gap is 0.3 m.
- VERIFIED: `EarlyWin.Tell`, `PlayBonusRound`, `BonusOffer` and `RooftopRest` call `ShowTitleCard` without checking `HasRoom`. A 4th card then goes to slot 3 at +0.85 m (about 34° off-axis).
- VERIFIED: the level-1 card that teaches the menu gesture lasts **8 s** and breaks on any hit. `teachSeconds` 30 is not used.
- VERIFIED: card body text is 22.4 mm at 1.25 m (18 dmm) at scale 0.8, or 16.8 mm (13 dmm) at 0.6. That is below the 20 dmm guide (ASSUMPTION threshold).
- VERIFIED: cards play no sound when they appear, and they freeze while `Time.timeScale` is 0 (they use `Time.deltaTime`).
- VERIFIED: "CLEAN KILL!" / "TOO FAST!" (`MiniBossChaos.cs:115-123`, 4 s) and "SECRET WIN!" (`EarlyWin.cs:22-31`, 7 s) are code-default texts on these cards. They make no sound.
- MEASURED (screenshots 20-22): the level card is 0.66 x 0.32 m at 1.25 m, 8° off-axis. Title 33 dmm, body 18 dmm. Title cards are 0.49 x 0.24 m (scale 0.6): title 25 dmm, body 13 dmm base, but their texts use `<size=180%>` / `<size=220%>`, so they read at about 24-29 dmm. The cards have a lot of empty space below the text where the hidden "continue" line sits.

### 6.4 Legendary gear countdown
- VERIFIED: `LegendaryGear.cs:243-264` builds a small `WorldUI` panel 0.12 m above the grip. It is 150 x 52 px at 0.0006, with 34 px bold text = 20 mm, and blinks red near the end. Each item gets its own canvas. The text is rebuilt only when the seconds change.

## 7. Tutorial boards and notices

### 7.1 Tutorial Notice (the main notice system)
| | |
|---|---|
| **Scene object** | `Tutorial Notice/Tutorial Notice Panel`. Children: `Background`, `Board Frame`, `Board Wood`, `Title`, `Picture` (RawImage), `Body`, `Continue`, `Page`, `Arrow` |
| **Scripts** | `Menus/TutorialNotice.cs` (`Show` :213, `Next` :246, `ShowPage` :262, `FollowHead` :390, `PlaceAbove` :469). PlayMaker action `PlayMaker Custom Actions/Menus/ShowNotice.cs` |
| **Set-up menus** | Tools > 429 Game > Menu > Set Up Tutorial Notice (`Menus/Editor/TutorialNoticeSetup.cs:29`); "Show Tutorials Again" (:121) |
| **Canvas** | 880 x 800 px at 0.001 = **0.88 x 0.80 m**. Short page 0.24 m tall, title-only page 0.175 m |
| **Placement** | 1.4 m ahead, 0.15 m below the eyes, upright, by yaw. Follows the head (lerp 4/s, unscaled time). If something solid is in the way it moves in to a minimum of 0.5 m and scales down to look the same size. "Above" pages float 0.15 m over a target and grow up to 8× |
| **Text** | Title 50 → 34 px gold. Body 30 → 20 px white (14-21 dmm at 1.4 m). Continue 26 px gold. Page 24 px gold at 55% |
| **Interaction** | Either trigger (or Enter or Space) turns the page after 1.5 s; "Continue" is hidden until then. The last page closes it. A punch shatters and closes all pages. Auto-closes after 90 s on one page |
| **Pause** | `PauseMenu.Hold` → `Time.timeScale` 0 + audio paused, held items can't activate. It hides while the pause menu is open |
| **Sounds** | Show `Audio/SFX/ui_notice_pop.wav` (0.7), page `click_002.ogg` (0.6), both 2D |
| **Animation** | 0.35 s alpha fade; the arrow bobs 18 px |

Where notices come from (VERIFIED):
- GAMESTAGES: `Path 1 ON` / `Path 2 ON` / `Path 3 ON` ("WORKING SITE" + body), `Demo End` ("Thanks for playing the 429 demo!").
- `StartGamePumpkin.prefab` FSM "Wait and Transform", state `End 1`: 3 pages (THIS IS YOUR ENEMY! / THROW STUFF AT IT! / MAKE A FIST!).
- `Pumpkin_0.prefab` FSM "Tutorial": 2 title-only pages.
- Code: `GateRun.cs:354`, `BallValleyGate.cs:1090`, `BoxingGate.cs:282`, `GlovePickup.cs:351` ("GLOVES!"), `RoadEndNotice.cs:61`, `CookingRewards.cs:119`, `BackRoadRunner.cs:713`.

Findings:
- VERIFIED (and seen in Play, screenshot 41): **the "BONUS ZONE!" reword is not in the saved scene.** `2 Game Scene.unity` still has "WORKING SITE" 3 times and "BONUS ZONE" 0 times. The scene file is clean in git (last commit 2026-12-09); the menu was built 2026-12-22. The user still has to run the menu and save the scene (backlog WORK-01).
- VERIFIED **overlap on pages without a picture**: the body keeps its 160 px box but starts at 104 px (`:279-285`), so it spans 104-264 px on a 240 px panel, while the footer sits at 174-218 px. Auto-size only fits the 160 px box.
  - **Seen in Play (screenshot 24):** on the Back Road board (`BackRoadRunner.cs:93-95`, 4 lines), "Pull a trigger to go" prints over "No teleport here.", and "Barrels block the way…" runs below the panel.
  - Two-line bodies just fit: WORKING SITE and COOK AND DEFEND (screenshots 25, 41, 43).
  - ASSUMPTION: the Boxing card with its gloves line, and RoadEndNotice, collide the same way.
- VERIFIED in Play (screenshots 29, 30) **one notice, two looks**: the start pumpkin's real tutorial shows page 1 "THIS IS YOUR ENEMY!" as a wood-framed "above" board over the pumpkin. Page 2 "THROW STUFF AT IT!" is on the dark navy panel in front of the player.
- MEASURED (screenshot 29): in my run page 1 floated 1.74 m away **behind the player (177° off-axis)**, 0.37 m above the eyes. I had moved the player to 1.7 m in front of the caged Fairy, facing her. ASSUMPTION: a normal walk to the Fairy ends facing the same way, so players may have to turn round to find page 1.
- MEASURED (screenshots 23, 30): the notice is 1.41 m away, 0.15 m below the eyes. Title 35 dmm, body 21 dmm, footer 17 dmm, page number 16 dmm. The panel lets the scenery show through.
- VERIFIED: a punch closes **all** pages at once, with no reading delay (`:179`). ASSUMPTION: cards that pop up mid-fight (gate cards, GLOVES!) are often closed by a reflex punch before they are read.
- VERIFIED: there is no queue. `Show` replaces whatever is up (`:219-220`). Each caller polls `TutorialNotice.IsShowing` and `LevelUpNotice.IsShowing` itself (`ShowNotice.cs:118-119`, `GlovePickup.cs:351-354`, `CookingRewards.cs:110-118`).
- VERIFIED: every gate entry shows two pausing cards back to back: Path N ON, then the GateRun card (`GateRun.cs:234-239`).
- VERIFIED: `M_Textures/Tutorial/Tutorial_1_Enemy.png` is used by nothing; the "THIS IS YOUR ENEMY!" page has no picture.
- VERIFIED: canvas sortingOrder is 0 here, while the Fairy board needed 20 because portal glows showed through it (`StoryFairyBoard.cs:353-354`). ASSUMPTION: glows can draw over the notice the same way.
- VERIFIED (small): `PlaceAbove` runs `GetComponentsInChildren<Renderer>()` every frame (`:474`). `ShowNotice` runs `FindAnyObjectByType<LevelUpNotice>` every frame while it waits (`:118`).

### 7.2 Walk tutorial signs
- VERIFIED: scene `Walk Tutorial Signs` (`OncePerInstall`) with `Move Sign` and `Teleport Sign`. Built by `Menus/Editor/WalkTutorialSignsSetup.cs:37`.
- VERIFIED: each sign is 1000 x 800 px at 0.0045 = **4.5 x 3.6 m**, standing on the battlements 5.8 m left and right of the start. Title 72 px (324 mm), line 44 → 28 px. Pictures `Tutorial_4_Move.png` / `Tutorial_5_Teleport.png`.
- VERIFIED: GAMESTAGES "Walk Tuttorial" shows them and "Send death" hides them. Once per install.
- MEASURED (screenshots 09, 10): from the start spot each sign is 6.84 m away, **89° off-axis** and its centre 3.6 m above the eyes. Title 41 dmm, line 32 dmm. The player has to turn fully left and right and look up to read them.

### 7.3 Knight tip board
| | |
|---|---|
| **Prefab** | `Prefabs/Player/Knight.prefab` → `Tip Board` canvas (Frame, Wood, Title "TIP", Tip text, Hit Box) |
| **Scripts** | `Menus/TipBoard.cs`, `TipBoardHitBox.cs`. Set-up menu: Set Up Knight Tip Board (`Menus/Editor/TipBoardSetup.cs:88`) |
| **Canvas** | 1000 x 460 px, effective 0.001 m/px = **1.0 x 0.46 m**, at world y 1.8 m |
| **Placement** | Fixed where the knight stands, about 3.95 m from the start spot. Fades over 0.5 s once the head is 0.3 m past it |
| **Text** | Tip 74 → 32 px white (8-19 dmm at 3.95 m). Hint at 55% size (about 41 → 18 px) |
| **Interaction** | A hand within 0.08 m or a soft hit shows the hint. A hit at ≥2.5 m/s shows the next tip (knock animation, random `wood_get_hit_1/2.wav`, 3D). 33 tips |

Findings:
- VERIFIED: the first tip reads "High Recommended". It is unclear wording.
- VERIFIED: the touch and hit controls are hidden. Only the "Touch me for a hint" tip explains them.
- ASSUMPTION: at its 32 px minimum, read from about 4 m, the tip is about 0.46° tall: hard to read.

## 8. Loading and saving

### 8.1 Loading screen and "Saved" sign
| | Loading screen | Saved sign |
|---|---|---|
| **Scene object** | `…/Main Camera/Save Notice/Loading Screen` | `…/Main Camera/Save Notice/Saved Sign` |
| **Script** | `Menus/SaveNotice.cs` (`ShowLoading` :103, `ShowSaved` :111). Built by `SaveSlotMenuSetup.BuildNotice` (:353) | same |
| **Canvas** | 640 x 360 px at 0.0005 = 0.32 x 0.18 m | 300 x 110 px at 0.00045 = 0.135 x 0.05 m |
| **Placement** | **Head-locked**, 0.6 m ahead, 3 cm down | **Head-locked**, 0.44-0.5 m, about 24° right / 16° up |
| **Content** | Cauldron icon 170 px (`Images/icon_save_cauldron.png`), "Loading..." 60 px, reminder "Saves at every checkpoint. Don't quit while the cauldron shows." 30 px (auto, min 18), alpha 0.8 | Plate #000 45%, cauldron 86 px, "Saved" 54 px, 2 s |
| **Material** | `Data/UI/Save Notice Image.mat` (`429/UI Overlay`) and `Save Notice Text.mat` (TMP Mobile Overlay): both draw over everything | same |
| **Animation** | Cauldron pulses (cosine, 2 s period), fade 0.25 s, unscaled time | same |

Findings:
- VERIFIED: the "Saved" sign shows only for checkpoint saves (`Save/SaveManager.cs:687`). Autosaves (`:399`), pause saves, Get a Rest (`PauseMenu.cs:444`) and Re-Dream save with no sign.
- VERIFIED: the sign appears **after** the write has finished, so "Don't quit while the cauldron shows" doesn't match what happens.
- VERIFIED: the "Saves at every checkpoint" promise was the subject of DEATH-01 (game over now goes back to the last checkpoint).
- VERIFIED in Play (screenshot 07) **"Loading..." is never drawn**. The `Loading` TMP needs 70.2 px of height but its box is 70 px (`rect -40 x 70`). With overflow mode Ellipsis, TMP then shows 0 of its 10 characters. Only the cauldron and the reminder appear.
- MEASURED (screenshot 07): the loading content is 0.30 x 0.17 m at 0.60 m, its centre 0.13 m below the eyes. The reminder is 25 dmm in 2 lines.
- MEASURED (screenshot 16): the Saved sign is 0.50 m away and 29° off-axis; "Saved" is 49 dmm. Its 45% black plate disappears over dark scenery. The cauldron pulses from alpha 0, so for the first moment only the word shows.

### 8.2 Headset fade (the live fade system)
- VERIFIED: `Locomotion/HeadsetFade.cs` is a 0.3 m sphere `Main Camera/Headset Fade`, queue Overlay, unscaled time. GAMESTAGES path states use it 6 times through the PlayMaker action `PlayMaker Custom Actions/Player/HeadsetFade.cs`.
- VERIFIED **duplicate**: there are three fade systems: `HeadsetFade`, the legacy `FadeScreen.cs` + `Prefabs/Fader Screen.prefab`, and the opening's own Eye Lids sphere. `FadeScreen` has 0 instances in `2 Game Scene`. It is only in old scenes and in the unused `Prefabs/Player/Complete XR Origin Set Up With Hand Presence.prefab`.
- VERIFIED `FadeScreen` bugs (not live): fade-in and fade-out times are swapped (`:69-70`); it uses scaled time; `rend.material` makes a new material each time.

## 9. Game over and victory

### 9.1 Death → revive coins
- **Flow (VERIFIED):** the **PlayerDeath** FSM on the XR Origin enters state `Revive?`. That runs `TryRevive` (`PlayMaker Custom Actions/Player/ReviveActions.cs:29-69`). It calls `ReviveCoins.Flip()`, `PlayerRevive.GoDown` and `Checkpoints.UseRevive`/`StartDying`, then sends `revive` or Game Over.
- **Build (VERIFIED):** `ReviveCoins.BuildShow` (`:677-746`) parents `Revive Coins` to the camera (**head-locked**), 0.5 m ahead and 4 cm down. Coin prefab `Prefabs/Items/Revive_Coin/Live_or_Die_Coin.prefab`, 9 cm wide, up to 4 coins.
- **Pause and lights (VERIFIED):** after a 0.45 s fall, `PauseMenu.Hold` sets `timeScale` 0 and pauses audio. `HeadsetFade` dims the view to 0.75. It uses one point light plus one per coin, so up to 5 realtime lights, and copies each coin's materials so they draw over the fade.
- **Sounds (VERIFIED):** whoosh, metal hit, clover = `shop_buy_success.wav`, skull = `Low,_rumbling_hmmmm.wav`, win = `health_sfx.wav`.
- VERIFIED: there is no text. `showResultText` is 0 and no font is set, so the player isn't told what a clover gives or how many revives are left (see backlog CLAR-01).
- ASSUMPTION: 5 realtime point lights plus copied materials may hitch on Quest.

### 9.2 Game over: HEE HEE face + black
| | |
|---|---|
| **Scene object** | `…/Main Camera/GAME_OVER` (off), child `HeeHee` (Image `Images/HeeHee.png`, material `Data/Effects/UI Over Fade.mat`, FSM **Tween**, state "Shake" = 3 TweenPunch) |
| **Shown by** | XR Origin FSM **PlayerDeath**, state `Dying...` |
| **Scripts** | `Menus/GameOverHold.cs` (made at run time; head-locked black quad, `UI/Default`, ZTest Always, queue 2999) |
| **Canvas** | 1024 px at 0.0019 m/px, **0.25 m in front of the eyes**. The image is about 0.29 x 0.38 m: about 60° x 74° of the view |
| **Timing** | Black stays until GAMESTAGES leaves "Game Over / Recreate / Checkpoint? / Walk Tuttorial / CP *", +1 s, then fades over 0.8 s (25 s at most). It cuts the "Game Over" state to 0.5 s. The face fades after 2.5 s |
| **Sound** | A random death laugh (`Story Laugh Settings`), 2D |

Findings:
- VERIFIED **comfort**: the face is head-locked at 0.25 m, half the usual 0.5 m minimum. It fills most of the view and **shakes** (3 punches).
- VERIFIED: the face is a raycast target, and both of the canvas's raycasters are on, right in front of the eyes.
- VERIFIED: the state names are hard-coded in `GameOverHold.cs:67-68` (already in backlog PM-01).
- MEASURED (screenshot 27, forced on without a death): 0.25 m from the eyes, 0.29 x 0.38 m. The canvas's own CanvasGroup starts at alpha 0; the PlayerDeath FSM fades it in. The face material `UI Over Fade` uses `UI/Default` at queue 4001.

### 9.3 Death glass (back road runner only)
- VERIFIED: armed only by `BackRoadRunner.cs:974`. 2 s after the face, it renders one extra camera frame into a 2048 x ~1481 ARGB32 RenderTexture (`DeathGlass.cs:276-325`). That frame shows on a **head-locked pane 1 m away covering 128° x 112°**, cracks it, and drops the shards when the black lifts. Post-processing is off while it shows.
- ASSUMPTION: the extra render plus about 12 MB may hitch, and a frozen picture locked to the head for up to 30 s (`mostHold`) breaks the match between the eyes and the inner ear.

### 9.4 Victory
- **Ending (VERIFIED):** `Story/StoryEnding.cs`, from GAMESTAGES "wait". The Fairy speaks by voice only, with no text (user rule; backlog ACC-01).
- **Banner (VERIFIED):** `Prefabs/Items/Thank_You_GAME_OVER.prefab`. Its FSM goes Look At Player → "GO UP!" (TweenPosition) → "GAMEOVER!" and runs ShowCongratulationWarning. `ThankYouDance` makes 3D letters 4.5 m ahead and 1.2 m above the eyes, 0.75 m tall, dancing at 112 BPM (`GetOutputData` every frame).
- **Congratulation panel (VERIFIED):** scene `Congratulation Warning/Congratulation Warning Panel`, 900 x 680 px at 0.001, 1.5 m away; it follows the gaze beyond 35°. Title 52 px "CONGRATULATIONS!". Body auto 20-30 px = 13-20 dmm at 1.5 m (below the guide at its smallest). A trigger closes it after 5 s.
- ASSUMPTION: the nearly opaque panel at 1.5 m (about ±13° tall) covers the banner's lower line (about +15°).
- VERIFIED: the body still promises "breaking the cube in the first stage". ASSUMPTION: that text may be stale.
- MEASURED (screenshot 26): 1.50 m away, 9° off-axis. Title 34 dmm, body 20 dmm in 9 lines. The copy reads "New game content is still on working".
- VERIFIED: `Bonus/EndGameJackpot.cs` has no UI of its own: fireworks (not pooled), EXP orbs every 0.12 s. ASSUMPTION: several level-ups at once put level cards (1.25 m) in front of the Congratulation panel (1.5 m).
- VERIFIED duplicate: `Prefabs/BedRoom/Treasure_Chest_GAMEOVER.prefab` is used nowhere; the live one is `Prefabs/Items/Chest/Treasure_Chest_GAMEOVER.prefab`.
- VERIFIED: achievements have no in-game toast; they rely on the Steam overlay. ASSUMPTION: that may not show inside the headset.

### 9.5 Road end notice
- VERIFIED: `Menus/RoadEndNotice.cs` on `Prefabs/Bases/Rooftop_Base_Kit.prefab` and `Rooftop_Base_Z.prefab`. It is a Tutorial Notice ("NOTHING HERE YET" / "Love u and be safe!"), shown only during "Walk Tuttorial", and switched off while `BackRoadRunner.TakesTheRoadEnd` is true. ASSUMPTION: the back road mostly replaces it.
- VERIFIED: it calls `FindAnyObjectByType<LevelUpNotice>` every frame while the head is in its zone (`:58`).

## 10. Fairy navigation and gate selection

> **Build vs Editor (VERIFIED):** `Assets/Resources/Adventure Settings.asset` is `where: 1` (Editor Only), and it is uncommitted work of another session. In the Editor the new shorter Adventure runs, with choice boards for bonus rounds, a rest stop and a rooftop stop. **Builds don't have them.** The other session says the gate picker and Free Play boards are not built yet.

### 10.1 Fairy board ("Choose your path")
| | |
|---|---|
| **Built** | At run time, by `StoryStart.cs:88-89` when the Fairy is freed after the final boss. No prefab |
| **Scripts** | `Story/StoryFairyBoard.cs` (`Show` :219, `Refresh` :235, `OnPick` :297, `Build` :342), `StoryFairyCardDrag.cs`, `StoryFairyActs.cs`, `Resources/Story Fairy Settings.asset` |
| **Hierarchy** | `Fairy Board` (Canvas, sortingOrder 20) → `Background`, `Title`, `Card` (Button, RectMask2D) → `Picture` → `Name Band` → `Name`, `Left/Right Arrow`, `Dots` (5), `Hint` → `Stone`, `Text`. Plus an invisible `Fairy Touch` canvas (0.5 x 0.8 m) |
| **Canvas** | 420 px wide at 0.0022 = **0.92 m wide**, 0.53-0.70 m tall |
| **Look** | Background #122417 92% (green). Title "Choose your path" 28 px **bold**. Card name 26 → 10 px bold. Hint 22 px #CCE6D1. Pictures from `Resources/FairyBoard/` (320 x 180) |
| **Placement** | Floats 1.08 m above the Fairy and follows her (lerp 8/s). Full billboard, pitch included. Opens when the head is within 0.9 m, a hand within 0.45 m, or by ray from up to 3.5 m. Hides beyond 4 m |
| **Interaction** | Ray click or poke a card to pick it. Arrows step through choices; a drag past a third of the card also steps |
| **Result** | The Path: the Fairy leaves the seed. A gate card sets GAMESTAGES `Gate_N`, which starts that gate at once. Dreamland: starts the visit |
| **Sounds** | Fairy voice hellos (2 clips, at most once per 20 s), send-off lines, teleport sound and green flash, all 3D |

Findings:
- VERIFIED: there is **no click sound** on the card, the arrows or drag steps (`Clickable` :436-448). Feedback is colour only.
- VERIFIED: a gate pick can't be undone and has no confirm step (`:318-320`). The Adventure ChoiceBoard asks "SURE?" for no-way-back choices, so the two behave differently.
- VERIFIED: faux **Bold** on Socake (`:360, :382`). The project's Socake menu removes Bold because it "fills its holes" (`Editor/SocakeFontMenu.cs:20`).
- ASSUMPTION: 320 x 180 pictures on a 0.64 m card look soft on Quest 3 from 1 m.
- Not captured: the board is built only for the freed Fairy after the final boss (14.2).

### 10.2 Seed Lock stone (pay to open a path)
- VERIFIED: `Paths/SeedLock.cs` on `Prefabs/Items/Stone_Cube_Dice 1/2/3.prefab`. Board built at run time (`BuildBoard` :413): 380 px at 0.0032 = **1.22 m wide**, 0.59 m tall, background #1A1229 92% (purple).
- VERIFIED: title "Open this path" 30 px bold, subtitle 19 px italic #BFBFD1, row 24 px, cost 26 → 14 px green #8CFF8C or red #FF8080, status 19 px italic.
- VERIFIED: it floats 0.2 m above the block on the player's side, as a full billboard (lerp 8/s). It hides beyond 6 m or after 30 s. It opens on a hit of ≥0.5 m/s. Pay by ray or poke.
- VERIFIED: all three stones have one price (Boss_Seed ×1), yet the subtitle says "Pick a seed to pay with".
- VERIFIED: there is no sound for a press, a failed payment ("You need N more…") or a success (except the rocket launch).
- VERIFIED: faux Bold and faux Italic on Socake (`:434-465`).

### 10.3 Path Gate (floor circle)
- VERIFIED: `Paths/PathGate.cs`. A floor circle of radius 0.85 m; the head must stay inside it for 3 s. A 3D TMP 3-2-1 countdown lies on the floor (fontSize 6 bold white, digits about 0.4 m) and turns with the head's yaw (`:108-145`).
- VERIFIED: tick `Audio/SFX/count_down.wav`; done = `Audio/SFX/wolf_howl.wav`.
- VERIFIED: GAMESTAGES Bool All True on `Cube_N` + `Gate_N` → `Path N ON`.
- VERIFIED: there are two ways into a gate (the Fairy card teleports at once; the floor circle takes 3 s), and they look different.
- VERIFIED dead settings: Adventure `gates.picker`, `homeOrTree` and `askExtra` (`AdventureSettings.cs:134-141`) are read by no code.

### 10.4 Adventure choice board, bonus offer, rest stop (Editor only)
| | |
|---|---|
| **Scripts** | `Adventure/ChoiceBoard.cs` (`Open` :70, `Press` :119, `Place` :181, `Build` :234), `BonusOffer.cs` (from `PlayMaker Custom Actions/Bonus/PlayBonusRound.cs:53-65`), `RestBoard` (`BonusOffer.cs:117-152`), `RooftopRest.cs:221`. GAMESTAGES states are patched in memory by `AdventureFlow.cs:87-105` |
| **Canvas** | `WorldUI.CreatePanel` at 0.0014 m/px. 2 cards = 498 px (0.70 m); 3 cards = 736 px (1.03 m) |
| **Look** | Background #121729 94% (navy). Cards #293352. Highlight #FFC74D. SURE? #D9332A. Text: title 34 → 16 px bold, line 20 → 13, card name 25 → 12 bold, card line 17 → 11, tag 15 → 10 bold. 3D models float in the cards. sortingOrder 21 |
| **Placement** | 0.85 m ahead and 0.22 m down. Re-places itself after 1 s if more than 2.2 m away, under 0.25 m, more than 75° off, or 0.3 m off in height. Lerp 7/s; pitch ±20° |
| **Interaction** | Ray or poke. Presses ignored for the first 0.6 s. No-way-back choices need a second press (SURE?, 5 s window). Hidden while paused |
| **Sounds** | Open `ui_menu_open.wav`, press `click_003.ogg`, paid `ka_ching.wav` |

Findings:
- VERIFIED: this is the only board with a ready delay, a confirm step **and** press sounds. It is the best-behaved board in the game, but builds don't have it.
- ASSUMPTION: at its smallest, card text is 15 mm at 0.85 m (18 dmm).
- ASSUMPTION: a 3-card board, 1.03 m wide at 0.85 m, covers about 63° across.

### 10.5 Green path, Story Light and the ending words
- VERIFIED: GAMESTAGES `Green Path - Start/Storage/Bedroom/Living Room/Playroom` (action StoryGreenPath) and `… Arrive/Out` (StoryGreenPathWait) drive `Story/GreenPathRun.cs` + `GreenPath.cs`. A fairy-dust path leads to the Fairy. On the way out the player walks at least 36 m (user rule), then: darkness 0.6 s → poof → a tube spinning at **150°/s for 1.5 s** (`Teleport_Tube.prefab`) → a **0.16 s full-view green flash** → teleport.
- VERIFIED: `Story/StoryLight.cs` is a head-locked sphere that fills the view with #DEFFCF: fade in 0.35 s, hold up to 9 s, fade out 1.6 s. The ending words "THE GREEN PROTECTOR" / "I will do it again and again." are a head-locked 3D TMP at 1.2 m (fontSize 1.1, #1A521F), held 5 s, drawn over everything.
- VERIFIED (performance): during the walk, `BlackOutBehind` runs `FindObjectsByType<Renderer>` every 0.25 s (`:205-215`). It also switches off every root world-space canvas once (`:216-224`). ASSUMPTION: that hides the HUD and boards for the whole walk.
- ASSUMPTION (comfort): a spinning surround tube can cause vection, and a 0.16 s full-view flash is a photosensitivity risk.

### 10.6 Picture puzzle
- VERIFIED: `Rooms/PicturePuzzle.cs` on `Picture_Hang_1-8_Broken`. A hit, or a touch within 0.25 m + trigger, starts it. It calls `PauseMenu.Hold` (`:478`) and dims the room with an overlay backdrop (0.97). The picture floats 1.2 m ahead, at most 1.1 m wide.
- VERIFIED: the clock is a 3D TMP (em about 0.1 m), Socake bold, `Resources/Damage Number.mat`, 0.075 m above the picture. "COMPLETE!" or "TIME'S UP!".
- VERIFIED controls: grip catches a piece within 0.12 m, and a gold beam pulls pieces from up to 4 m. Trigger turns a piece 90°. Pieces snap within 0.11 m. Left stick moves at 1.5 m/s within 2.5 m; right stick snap-turns 45°. 60 s limit.
- VERIFIED: sounds for start, snap/turn, wrong, tick, win, break and buzz, plus music fitted to the time limit.
- ASSUMPTION (comfort): pieces dart round the player at 70-120°/s in a dark starfield, with few fixed reference points.

## 11. Minigame interfaces

How to read this section: **3D TMP** is a 3D TextMeshPro, where em = fontSize × 0.1 m × scale (VERIFIED in the TMP source, `TMP_Text.cs:3911`). **WorldUI** is the shared builder `Common/WorldUI.cs`: a world canvas, pivot at the bottom middle, no raycaster.

### 11.1 Whack-a-pumpkin (Special Stage 4)
- **Prefabs (VERIFIED):** `Prefabs/Bonus/Whack/Whack_Machine.prefab` and `Whack_Round.prefab`. The scoreboard is `Whack_Machine/Body/Scoreboard/{Title (off), Title_Xmas, Time, Message, Candies, Combo, Best}`. Each head has `Body/Holes/Hole_00..12/Head/Look_Clock/Time_Label`.
- **Scripts (VERIFIED):** `Bonus/WhackRound.cs` (flow, popups), `WhackMachine.cs:249-275` (scoreboard), `WhackHead.cs`. GAMESTAGES: `Prepare_Whack_6/7`, `Whack 6/7`.
- **Text (VERIFIED, 3D TMP, Socake):**

  | Text | Size | Colour | Height on board |
  |---|---|---|---|
  | Time | 160 mm | #FFD94D, red #FF4D33 at the end | y 1.66 |
  | Title_Xmas | 55 mm | | y 1.85 |
  | Message | 62 mm | | y 1.43 |
  | Candies / Combo / Best | 42 mm | | y 1.22 |
  | "+2s" on the heads | 75 mm | | |

  Popups are new 3D TMPs of 11-22 mm that rise 0.3 m in 0.9 s.
- **Placement (VERIFIED):** the board is fixed in the world about 1.4 m in front of the stand spot. It rises and sinks with the machine.
- **Messages (VERIFIED):** "GRAB BOTH MALLETS!", "GO!", "TIME'S UP!", "COMBO n!", "+n SECONDS", "GOLD FRENZY!".
- **Sounds (VERIFIED):** rise, go, time-up, end ticks, pop, whack, gold, rainbow, clock, skull, miss, combo, frenzy.
- VERIFIED: `ShowTime` calls `ToString()` every frame (`WhackMachine.cs:252`), which makes garbage every frame. TMP skips the rebuild when the string is the same.
- VERIFIED **leak**: each popup's `outlineWidth` makes a material copy that is never destroyed, so one material leaks per whack (`WhackRound.cs:995, :1011`).
- VERIFIED: only BEST is shown. The 5-entry `WhackScores.Best` list is never displayed; only the achievements read it.
- ASSUMPTION: popups of 11-17 mm at about 1 m are about 1°: small. The Candies / Combo / Best boxes overlap by 7 cm, so wide numbers could touch.
- MEASURED (screenshot 34, practice): the 3D texts render smaller than their font sizes suggest, because the board is scaled. Time 128 mm, title 44 mm, message 50 mm, candies 34 mm.
  - From the practice start, 3.41 m away: 37 / 13 / 15 / 10 dmm.
  - At the 1.4 m stand spot: about 91 / 31 / 35 / 24 dmm (calculated).
- VERIFIED (screenshot 34): the round opens with "GRAB BOTH MALLETS!" and green rings round both mallets.

### 11.2 Totem tower (Bonus Round) and the bonus board
- **Prefab (VERIFIED):** `Prefabs/Bases/Bonus_Round.prefab` (also inside `Bonus_Area.prefab`). Scripts: `Bonus/BonusRound.cs:1593-1624` (`MakeSign`), `BonusBoard.cs`. PlayMaker actions `PlayBonusRound.cs`, `WatchBonusRound.cs`; GAMESTAGES `Bonus Round BR/PR/LR`.
- **Countdown "Bonus Countdown" (VERIFIED, WorldUI):** 220 x 110 px at 0.007 = 1.54 x 0.77 m.
  - Time is 80 px bold (em 0.56 m), gold #FFD140. It flashes green #73FF73 when seconds are added, and red #FF4033 at 2 Hz in the last 10 s.
  - A "+3" pop of 60 px.
  - It sits 2.2 m high beside the tower, or 0.9 m above the pumpkin (at least 2.6 m up), turned to the head every frame.
- **Bonus board (VERIFIED):** 560 x 440 px at 0.0022 = 1.23 x 0.97 m.
  - Title 50 px gold, summary 36, headers 24, 5 rows of 32 px. This round's row is lit.
  - It sits 1.6 m ahead at eye height and moves in to 0.6 m (shrinking to match) if a wall is near.
  - It shows for 12 s with a 0.6 s fade. A punch shatters it.
- VERIFIED: `signText.text = whole.ToString()` every frame (`:1705`).
- VERIFIED: the "+3" text box is 484 px wide on a 220 px panel and has no background behind it.
- ASSUMPTION: 0.56 m numbers 2.2-2.6 m up make the player look up when close.
- MEASURED (screenshot 31, practice): the countdown is 3.28 m away, **44° off-axis and 1.17 m above the eyes**. The digits are 560 mm = 171 dmm, red at "10". In the player view it sits at the top edge of the frame.
- VERIFIED: the round starts from a chest that must be punched (screenshot 32). Stage Practice ended the round without showing the bonus board, so the board was not captured.

### 11.3 Paint Bees (Special Stage 2)
- VERIFIED: `Bonus/PaintBeesRound.cs:1349-1425` on `Prefabs/Bases/Paint_Bees_Round.prefab`.
- VERIFIED: the sign is 520 x 120 px at 0.006 = **3.12 x 0.72 m**, 64 px gold (em 0.38 m). It sits 2.2 m along the smoothed look direction, 0.45 m above the head, and **follows the head** every frame.
- VERIFIED: the tip is 1.54 x 0.29 m, 1.6 m ahead and 0.75 m down. It pops in with a sound.
- VERIFIED: the countdown runs "3, 2, 1, GO!" on the beats, then m:ss. The text is set only when the second changes (good).
- VERIFIED **comfort**: the sign spans about 70° of the view across, with letters about 10° tall. It is a very large panel that follows the head.

### 11.4 Daruma bridge (Special Stage 3) and Snowman Bridge
- VERIFIED: `Bonus/DarumaStage.cs` on `Prefabs/Bonus/Special_Stage_3.prefab` and `Snowman_Bridge.prefab`. All text is 3D TMP, Socake, white, fixed in the world:
  - Status 1.6 m em at z 29 m.
  - Timer 2.4 m em (about 4.7° at 29 m), red in the last 10 s with a tick.
  - Rules 0.3 m at z 2.6 m.
  - Start sign 0.5 m, #FFD94D.
- VERIFIED: status lines include "STOP!" and "CAUGHT! Your hand moved".
- VERIFIED: the timer calls `ToString()` every frame (`:1070`), and the win line is concatenated every frame (`:1139`).
- MEASURED (screenshot 37, Snowman Bridge practice): the rules sign is 4.15 m away, **57° to the left** and 0.75 m above the eyes. It is 255 mm = 61 dmm, in 8 lines with colour tags. When the stage opened the round clock already read "STOP! 50", so the rules are read while the clock runs. Paint Bees and the Daruma bridge itself were not captured.

### 11.5 Shooting Slimes
- VERIFIED: `Bonus/ShootingSlimesStage.cs:671-713` on `Prefabs/Bonus/Shooting_Slimes.prefab`.
- VERIFIED: the sign is 620 x 200 px at 0.005 = 3.1 x 1.0 m, 64 px white (auto 20-64), 4.5 m ahead and 2.4 m up, fixed and not turned to the player.
- VERIFIED: bow labels are 0.66 x 0.24 m, 0.42 m above each stand, 48 px. Easy #8CFF8C, hard #FF8C73.
- VERIFIED: taking a bow picks the difficulty; then 3-2-1 with count, go and win sounds.
- VERIFIED: "SURVIVE! n … big slimes n" is concatenated every frame (`:326`); a compare stops the rebuild.
- MEASURED (screenshots 35, 36, practice): the sign is 4.90 m away, 33° off-axis, 1.95 m above the eyes; 320 mm = 65 dmm, "SHOOTING SLIMES / Take a bow to start". Bow labels are 1.22 m away, 57° off-axis, 0.74 m above; 106 mm = 86 dmm ("EASY BOW +3 pieces").

### 11.6 Snowball bowling (bonus inside Ball Valley)
- VERIFIED: `Bowling/BowlingStage.cs:1501-1540`, `BowlingLane.cs:226-234`, `Bonus/BoxerPick.cs`.
  - Pick: three snowballs 0.9 m ahead, 0.6 m apart, 0.32 m below the eyes, with 60 mm labels.
  - Lane counter: 120 mm, lying on the lane and tilted 70°.
  - Result sign (`BallValleyGate.cs:883-900`): 2.24 x 0.72 m, 2.2 m ahead.
- VERIFIED: **no countdown shows during the 60 s pick**. If nothing is punched it quietly picks EASY (`BoxerPick.cs:177-186`).
- MEASURED (screenshot 38, practice): labels 0.90 m away, 6° off-axis; 60 mm = 67 dmm ("NORMAL / 2 LANES +2 A ROUND"). From the 0.97 m no-headset eye, the snowballs hide each label's second line. ASSUMPTION: at standing height they clear.
- VERIFIED: `Bowling_Arena.prefab` is only used inside `Ball_Valley.prefab`. Its own GateRun card ("BOWL AND FIGHT") and chests are blanked at run time (`BallValleyGate.cs:763-768`), so that set-up is dead data.

### 11.7 Ball Valley (gate 3) and the gate HUD line
- VERIFIED: the gate HUD line (`Gates/GateRun.cs:415-472`; Ball Valley's own copy in `BallValleyGate.cs:1160-1209`) is a 3D TMP with **no font set** (falls back to Socake). It is 2.2 (em 0.22 m) bold #FFD959 with a dark outline, in a 3 x 0.6 m box, no wrap. It sits 1.8 m ahead and 0.55 m below the eyes and follows lazily (lerp 4/s). Flashes grow it 1.6×.
- VERIFIED text: "ROUND n/3 STRIKES n/3", "BALLS n/n", "BLACK PUMPKIN n", plus seconds under 60 s. Sounds `round_start.wav`, `round_won.wav`, `time_up_buzzer.wav`.
- VERIFIED: `string.Format` runs every frame in both copies (already backlog PERF-04).
- ASSUMPTION: a 0.22 m em line of about 20 characters is about 3 m wide, about 80° at 1.8 m, so its ends fall in the edge of the view. MEASURED in Play (gate 1, screenshot 44): 1.88 m away, 0.55 m below the eyes, 3.07 m wide, em 220 mm = 117 dmm. "ROUND 1/3   FIND THE HAT" lies across the lower middle of the view, over the play area.

### 11.8 Boxing Gate (gate 2): level pick and Pumpkin Sparring
- VERIFIED: `Gates/BoxingGate.cs:690-746`, `Bonus/SparringRound.cs:493-541`, `Bonus/BoxerPick.cs`; prefabs `Prefabs/Gates/Boxing_Gate.prefab`, `Prefabs/Bonus/Sparring/Sparring_Round.prefab`.
- VERIFIED: the board is a 3D TMP 60 mm (1.4 x 0.4 m box), 0.5 m above the boxer's head, turned to the head every frame, outline #1E0A28, no background. Levels are #8CFF6B / #FF9E26 / #FF3D33. The stamina bar is drawn with "|" characters and colour tags.
- VERIFIED pick: three heads 0.75 m ahead. A fist within 0.35 m makes a head perk up; the first head punched is the pick. Sounds: rise, hit, bells, KO bells.
- VERIFIED: Boxing's `Bar()` builds colour strings and two `new string('|')` every frame (`BoxingGate.cs:698-707`). Sparring caches the bar but still builds "ROUND…" + `Clock()` every frame.
- VERIFIED: the pause menu hides the boxer and heads but not the board (`BoxingGate.cs:749-755`, `SparringRound.cs:231-237`).
- MEASURED (screenshot 39, Sparring practice): the "PUNCH ONE!" board is 0.77 m away, 23° off-axis, 0.18 m above the eyes; 60 mm = 78 dmm.
- VERIFIED (screenshots 38, 39) **difficulty names differ**: Sparring uses EASY / HARD / EXPERT (CANDY x1-x3), bowling uses EASY / NORMAL / HARD (1-3 LANES), and Face Workshop uses EASY / HARD / EXPERT with SMALL / NORMAL / BIG. Gate 2 (Boxing) was not captured.
- VERIFIED **duplicate**: four copies of the same board-maker: `SparringRound.MakeText:500`, `BoxingGate.MakeBoard:709`, `BoxerPick.MakeText:404`, `FaceBout.MakeBoard:443`.

### 11.9 Defend the Cauldron (gate 1): meter, recipe, magic hat
- VERIFIED: all panels are built with WorldUI in `PlayGround/Cauldron.cs:1653-1958` (on `Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab`), `CauldronDefence.cs:1453-1464` and `MagicHat.cs:430-472` (`Recipe_Hat.prefab`, `Recipe_Card.prefab`).

  | Panel | Size | Text | Placement |
  |---|---|---|---|
  | Meter | 0.58 x 0.15 m | "Cooking…" 54 mm | 0.5 m above the pot |
  | Countdown | 0.99 x 0.51 m | title "DEFEND THE CAULDRON!" 62 mm (min 36), time 198 mm, cooking bar + health bar | 0.75 m above the pot |
  | Recipe | 96 px columns | icon 115 mm, count 54 mm, name 32 mm; green when enough, red when too many, "???" before the hat is read | rises out of the pot |
  | Defence words | 1.25 m wide | 202 mm red #FF3326, no background | 1.6 m ahead, world-fixed |
  | Hat card | over 74% of the card | count 44 px #FFEDC7 | 0.3 m above the hat for 8 s; Bezier fly-out with spin, spit/back/shake sounds |

- VERIFIED: the countdown is written only on change (good). But the recipe panel and the card canvas are **destroyed and rebuilt on every change** (20 call sites, `Cauldron.cs:1757-1760`, `MagicHat.cs:433`).
- VERIFIED: the defence words vanish after 3 s with no fade (`CauldronDefence.cs:1463`).
- VERIFIED: the gate card is "COOK AND DEFEND" (a pausing Tutorial Notice), with HUD lines "ROUND n/n" and "GIANT PUMPKIN n".
- MEASURED (screenshots 41-44): the "Path 1 ON" notice is still "WORKING SITE". Then comes the card "COOK AND DEFEND / Cook the potion. Keep the pot safe.", 1.43 m away, body 21 dmm. Round 1 shows "ROUND 1/3   FIND THE HAT". The meter, recipe and hat panels were not reached.

### 11.10 Fairy Ring last stand
- VERIFIED: `Gates/FairyRing.cs:202-247`, `Prefabs/Bowling/Fairy_Ring.prefab`. A 3D TMP with **no font set**, em 0.24 m, #BFFF99 (alpha follows the ring's strength), 2.05 m above the ring, turned by yaw. It is shown only when there is no gate HUD.

### 11.11 Back road runner
- VERIFIED: `Runner/BackRoadRunner.cs:1168-1308`, `RunnerShow.cs`, `RunnerScores.cs` (keeps 10); on `Prefabs/Bases/Rooftop_Base_Kit.prefab`.
- VERIFIED: the HUD next to the heart uses the heart's overlay material and is **head-locked**, em 26 mm at 0.5 m. A fallback HUD is 160 mm, 2.4 m ahead.
- VERIFIED: the scoreboard is fixed on the rooftop at local (−4.55, 1.55, −18): a 1.9 x 1.45 m quad with 75 mm text, 10 rows laid out with `<pos>`, #8CFF73. The "100 m!" milestone is 1.4 m em, 14 m ahead and 3.2 m up, along the road.
- VERIFIED: the HUD text includes a lerped `SPEED {0.0}`, so it really changes, and rebuilds, nearly every frame (`:1240-1244`).
- MEASURED (screenshot 40, practice): the score HUD is 0.51 m away, 21° off-axis, upper left; 26 mm = 51 dmm in 3 lines ("105 / 25 m 16 candies / SPEED 0.0 m/s"). It is pale green with no backing, and was readable against the night sky.

### 11.12 Dreamland
- VERIFIED: Dreamland has no HUD or score. No TMP or Canvas is created anywhere in `Dreamland/*.cs`. Its UI is a 3D "NAP NESTS" sign (`Resources/Dreamland/Dreamland_Island.prefab`, 105 mm, #3D1F12) and a pause-menu extra button "Return to Rooftop" (`DreamWayOut.cs:15-16, 53-61`).

### 11.13 Face Workshop
- VERIFIED: `FaceWorkshop/Prefabs/Face_Booth.prefab` has 5 world canvases at 0.001: Board 700 x 780, Tools 380 x 780 (turned 35°), Question 600 x 340, Fight 380 x 396, and Results 620 x 560 (placed 1.05 m ahead, `FaceBout.cs:249-255`). Text is Socake, auto 20-58 px (20-58 mm); title #FFDB59.
- VERIFIED: the buttons are UGUI `Button` + `FaceButton`, off #293352 / on #FF9E1F, and play a **press sound on every press** (`FaceBooth.cs:391`). They work by ray, or by a custom fingertip, fist or pen poke while the rig's own poke is off.
- VERIFIED: "STEP BACK A LITTLE" is placed 1.2 m in front of the head on every call, so it is head-locked (`FaceBooth.cs:264-266`).
- VERIFIED: the fight board updates once a second and destroys its material copy on clean-up (good).
- VERIFIED: Face Workshop is Editor Only until the headset check (`docs/face-workshop-progress.md`).
- VERIFIED (screenshot 33): the booth stands on the start rooftop in the Editor: tools panel left, drawing board middle, fight panel right.
- VERIFIED in Play: **every scene load logs a script error**, "Script error (FaceBoard): Start() can not take parameters". `FaceBoard.cs:239` has a private `Start(int who, Vector2 at, bool eraser)`, and Unity treats any method named `Start` as its message.

### 11.14 Comparison

| Minigame | Builder | Text colour | Panel | Updates |
|---|---|---|---|---|
| Whack | prefab 3D TMP | #FFD94D / white | modelled board | every frame (`ToString`) |
| Totem tower | WorldUI | #FFD140, #73FF73, #FF4033 | purple 70% | every frame |
| Bonus board | WorldUI | gold / white | purple 85% | built once |
| Paint Bees | WorldUI | #FFD140 | purple 70-80% | on change |
| Daruma / Snowman bridge | prefab 3D TMP | white / #FF594D | none | every frame |
| Shooting Slimes | WorldUI | white; green/red labels | purple 72-75% | every frame (compared) |
| Snowball bowling | 3D TMP + GateRun + WorldUI | slime colour; #FFD959 | none / 75% | on change; HUD every frame |
| Ball Valley | own 3D TMP (copy of GateRun) | #FFD959 | none | every frame (`Format`) |
| Boxing / Sparring | own 3D TMP (×4 copies) | level colours / gold | none | every frame (concat) |
| Cauldron / hat | WorldUI | white / green / red / #FFEDC7 | purple 85% / clear | on change, but panels rebuilt |
| Fairy Ring | own 3D TMP | #BFFF99 | none | on change |
| Back road runner | own 3D TMP + heart overlay | #BFFF99 / #8CFF73 | quad | every frame (really changes) |
| Face Workshop | prefab UGUI + 3D TMP | white / #FFDB59 | images | on change / 1 Hz |
| Picture puzzle | own 3D TMP + overlay material | white / #FF4D40 | none | every frame (`ToString`) |

## 12. Across all UIs

### 12.1 Where every UI sits (distance, size, anchor)
All numbers below are VERIFIED from the scene, prefabs or code, unless marked (A). "Head-locked" means the object is a child of the camera and moves with every head turn.

| UI | Anchor | Distance from the eyes | World size | m/px |
|---|---|---|---|---|
| Health heart HUD | **head-locked** | 0.47 m, 16° left, 9° up | 0.17 x 0.07 m | 0.00045 |
| "Saved" sign | **head-locked** | 0.44-0.5 m, 24° right, 16° up | 0.135 x 0.05 m | 0.00045 |
| Loading screen | **head-locked** | 0.6 m | 0.32 x 0.18 m | 0.0005 |
| GAME_OVER "HEE HEE" | **head-locked** | **0.25 m** | 0.29 x 0.38 m (60° x 74°) | 0.0019 |
| Revive coins | **head-locked** | 0.5 m | 4 coins of 9 cm | — |
| Death glass | **head-locked** | 1.0 m | 128° x 112° | — |
| FPS counter | **head-locked** | 0.8 m | 3D TMP | 0.028 scale |
| Runner HUD by the heart | **head-locked** | 0.5 m | 3D TMP | — |
| Story Light + ending words | **head-locked** | sphere / 1.2 m | full view | — |
| Face Workshop "STEP BACK" | **head-locked** (placed every call) | 1.2 m | — | — |
| Opening skip icon | lazy head-follow | 1.2 m, 0.42 m down | 0.15 m | 0.00117 |
| Tutorial Notice | lazy head-follow | 1.4 m (0.5 m by walls) | 0.88 x 0.80 m | 0.001 |
| Health / Congratulation warning | gaze-follow (35°) | 1.5 m | 0.90 x 0.68 m | 0.001 |
| Save-slot menu | gaze-follow | 1.3 m | 0.64 x 0.62 m | 0.001 |
| Gate HUD line (GateRun, Ball Valley) | lazy head-follow | 1.8 m, 0.55 m down | ~3 x 0.6 m | 3D TMP |
| Paint Bees sign | head-follow | 2.2 m, 0.45 m up | **3.12 x 0.72 m** | 0.006 |
| Adventure choice board (Editor only) | placed, re-placed when far | 0.85 m | 0.70-1.03 m wide | 0.0014 |
| Pause menu | placed once, world-fixed | 0.6 m | 0.38 x 0.76 m | 0.001 |
| Level-up menu | placed once, world-fixed | 0.85 m | 0.64 x 0.74 m | 0.001 |
| Level / unlock cards | fly out, world-fixed | 1.25 m | 0.66 x 0.32 m | 0.0008 |
| Bonus board | placed, world-fixed | 1.6 m (0.6 m by walls) | 1.23 x 0.97 m | 0.0022 |
| Wrist inventory | left hand | 0.48 m measured (default hand pose) | 0.13 x 0.16 m | 0.0008 |
| Shop panel | right hand | 0.54 m measured (default hand pose) | 0.25 x 0.28 m | 0.0006 |
| Legendary countdown | above the grip | (A) ~0.4 m | 0.09 x 0.03 m | 0.0006 |
| Fairy board | above the Fairy | (A) ~1-3.5 m | 0.92 m wide | 0.0022 |
| Seed Lock board | above the stone | (A) ~1-6 m | 1.22 x 0.59 m | 0.0032 |
| Knight tip board | world | ~3.95 m from the start | 1.0 x 0.46 m | 0.001 |
| Walk signs | world | 6.84 m measured, 89° off-axis, 3.6 m up | 4.5 x 3.6 m | 0.0045 |
| Whack scoreboard | world | ~1.4 m from the stand (3.4 m from the practice start) | board | 3D TMP |
| Daruma / Snowman bridge timer | world | 29 m | 2.4 m em | 3D TMP |

Findings:
- VERIFIED: **10 UIs are head-locked**. Three of them are full-view or near-full-view: HEE HEE at 0.25 m, the death glass pane, and the Story Light. The HEE HEE face also shakes.
- VERIFIED: distances run from 0.25 m to 29 m, and scales from 0.00045 to 0.0070 m/px, with no shared rule. The same kind of panel (a notice) sits at 0.6, 0.85, 1.25, 1.3, 1.4 or 1.5 m depending on which script made it.

### 12.2 Text size in the view
- **Unit:** "dmm" = millimetres of letter height (em) per metre of distance (1 dmm ≈ 0.057°).
- **Guide (ASSUMPTION):** a common VR rule of thumb is that body text should be at least about 20 dmm, and text under about 14 dmm is hard to read. This must be confirmed in the headset; the project has no rule of its own.

| Text | em | Distance | dmm | Verdict (A) |
|---|---|---|---|---|
| Health warning body, smallest auto size | 18 mm | 1.5 m | **12** | hard |
| Health warning body, as saved | 25 mm | 1.5 m | 17 | marginal |
| Congratulation body, smallest | 20 mm | 1.5 m | **13** | hard |
| Tutorial notice body, smallest | 20 mm | 1.4 m | **14** | hard |
| Tutorial notice body, as saved | 30 mm | 1.4 m | 21 | ok |
| Save-slot date line, smallest | 14 mm | 1.3 m | **11** | hard |
| Save-slot info line | 30 → 18 mm | 1.3 m | 23 → 14 | ok → marginal |
| Level card body (scale 0.6) | 16.8 mm | 1.25 m | **13** | hard |
| Level card body (scale 0.8) | 22.4 mm | 1.25 m | 18 | marginal |
| Knight tip, smallest | 32 mm | ~3.95 m | **8** | hard |
| Level menu hint and effect | 14-19 mm | 0.85 m | 16-22 | marginal |
| Adventure card line, smallest | 15 mm | 0.85 m | 18 | marginal |
| Pause menu options | 24 mm | 0.6 m | 40 | good |
| Heart number | 37.8 mm | 0.47 m | 80 | good |
| Shop names / restock (measured) | 13.2 / 10.8 mm | 0.54 m | 24 / 19 | ok / marginal |
| Shop restock, smallest auto size | 7.2 mm | 0.54 m | **13** | hard |
| Wrist rows (measured) | 12.8 mm | 0.48 m | 27 | good, but names cut off |
| Tutorial footer / page number (measured) | ~24 / ~23 mm | 1.41 m | 17 / 16 | marginal |
| "Loading..." (measured) | 30 mm | 0.6 m | — | **not drawn at all** |
| Whack title, from the practice start (measured) | 44 mm | 3.41 m | **13** | hard |
| Gate HUD line (measured) | 220 mm | 1.88 m | 117 | very large |
| Totem countdown digits (measured) | 560 mm | 3.28 m | 171 | very large |
| Paint Bees sign | 380 mm | 2.2 m | 173 | very large |

VERIFIED: the front-end texts that matter most (the health and safety text, save dates, level-card help) are the smallest in the view. The in-game minigame signs are the biggest: 3-8 times the guide.

### 12.3 Fonts, colours and materials
- VERIFIED: **one font**, Socake SDF (`Assets/Fonts/socake/Socake SDF.asset`). It is also the TMP default, so runtime texts without a font fall back to it. Seven more font families sit in `Assets/Fonts` unused by the shipping scene: All Always, Ananda, Cocogoose (trial), Lemon Milk, Roboto, SuperMario256, The Bold Font.
- VERIFIED: the Socake atlas is **static, 512 x 512, with only 95 characters (basic ASCII)**, padding 5, no source font linked. Its one fallback is **Roboto-Bold SDF** (`Assets/Fonts/roboto/Roboto-Bold SDF.asset`, 98 characters, includes "…"), added by `Assets/Scripts/Editor/SocakeFontMenu.cs:58-61`. TMP Settings has no global fallback. No current text needs more than ASCII (code, scene and prefab strings checked). In Play, TMP still made runtime `TMP SubMeshUI [Save Notice Text + Roboto-Bold SDF Atlas]` objects under the Save Notice texts (they are not in the scene file). ASSUMPTION: an Ellipsis overflow or any future "×", "°", "é" or translation falls back to Roboto-Bold, a different-looking font, instead of showing empty boxes. Anything outside Roboto's 98 characters would show boxes.
- VERIFIED: **faux bold and italic** are used by the Fairy board, Seed Lock, Adventure board, Bonus countdown, gate HUD and others. The project's own Socake menu removes bold because it "fills its holes" (`Editor/SocakeFontMenu.cs:20`). Scene texts are regular; runtime texts are not.
- VERIFIED palettes:
  - About **7 different dark purples** for panel backgrounds, e.g. #140F1F 96%, #1A1229 92-95%, (0.08, 0.05, 0.12) 70-85%, (0.1, 0.07, 0.16) 85%.
  - Plus green (Fairy, #122417), navy (Adventure, #121729), and wood (#734C29 / #2B1A0D) for the tip board, walk signs and "above" notices.
  - The accent gold is #FFCC4C in the scene, with #FFD140, #FFD94D and #FFD959 in code.
  - **6 different warning reds**: #FF4033, #FF4D33, #FF594D, #FF4D40, #FF5940, #FF3326.
  - One red (#993847) means Quit, Get a Rest and Delete; the hold-to-start fill is another red (#CC1F1F) of the same family.
- VERIFIED (screenshots 29, 30): the same Tutorial Notice uses the wood "above" board for one page and the navy panel for the next.
- VERIFIED (screenshots 38, 39): difficulty names differ between minigames (EASY / NORMAL / HARD vs EASY / HARD / EXPERT).
- VERIFIED materials, three draw orders:
  1. **Overlay** (draws through walls and hands): HUD, Saved sign, Loading screen, damage numbers, FPS, HEE HEE, revive coins, picture puzzle clock.
  2. **Normal depth-tested Socake material** (full `TMP_SDF` shader, not the Mobile one): menus, notices, cards, shop, wrist panel. ASSUMPTION: these can sink into walls.
  3. **Canvas sortingOrder**: 0 (most), 5 (Shooting Slimes), 20 (Fairy board), 21 (Adventure board).

### 12.4 Interaction and feedback

| Input | Used by |
|---|---|
| Either trigger | Health warning, Congratulation, Tutorial Notice pages, level notice (old path) |
| Ray or poke + trigger (UGUI) | Save slots, delete box, pause menu, level menu, shop, Fairy board, Seed Lock, Adventure board, Face Workshop |
| Hold a button | Opening skip (any button 2.5 s), save slot (2 s), pause title (7 s hidden reset) |
| Hold to show | Wrist inventory (left Y), shop (right B) |
| Punch | Closes Health warning, Tutorial Notice, level/unlock cards, bonus board, level menu; opens Seed Lock; next tip on the Knight board |
| Gesture | Level menu (double fist bump, user rule), guard shield (both fists up) |
| Stand in place | Path Gate circle (3 s) |
| Buttons | Pause: left menu, right A, Esc |

Findings:
- VERIFIED: **no UGUI button in the game has a hover sound**, and hover tints are 4-10%, so pointing at a button gives almost no feedback. Press sounds exist only on the save-slot menu, volume, Adventure board, Face Workshop and Tutorial Notice pages. Pause toggles, Quit, Back, Fairy cards and arrows, Seed Lock rows, level "+" (spatial ka-ching only) and the delete box's Cancel are silent or nearly so.
- VERIFIED: closing rules differ per panel. Some need a reading delay (4 s, 1.5 s, 0.6 s, 5 s), some none. A punch closes most notices at once, with no reading delay.
- VERIFIED: the right **A** button opens the pause menu, while **B** holds the shop open and left **Y** the inventory. All three face buttons have UI jobs with no on-screen hint except the tips.
- VERIFIED: no controller haptics on UI presses. There are haptics on the fist bump (0.6) and the shop's legendary offer (0.8). The user's no-haptics rule covers boss FX; whether it covers these two is for the user to say.

### 12.5 VR comfort
VERIFIED risks, worst first:
1. **HEE HEE game-over face**: head-locked at 0.25 m, about 60° x 74°, and it shakes (`GAME_OVER` / `HeeHee`, FSM Tween "Shake").
2. **Opening camera jolts**: the rig moves 6 cm per slap and shakes 2 cm for 1.2 s, all **before** the health and safety warning is shown.
3. **Green-path teleport**: a surround tube spinning at 150°/s for 1.5 s, then a 0.16 s full-view green flash.
4. **Death glass**: a frozen frame head-locked over 128° x 112° for up to 30 s.
5. **Paint Bees sign**: 3.12 m wide at 2.2 m (about 70°), following the head.
6. **Pause menu**: Resume and Quit sit 34-37° below the eye line.
7. **Level menu bonus panel**: opens about 50° to the right.
8. MEASURED (section 13): the walk signs stand 89° to each side and 3.6 m up; the Totem countdown is 44° off and 1.2 m up; the Snowman Bridge rules are 57° to the left; in my run the first real tutorial page appeared behind the player.

ASSUMPTION: the Story Light full-view fill (fade in 0.35 s), the picture puzzle's pieces darting at 70-120°/s in a starfield, and the revive coins' head-locked show with the game paused.

Already in the backlog: COMF-01 (no smooth turn), COMF-02 (forced motion never comfort-checked), FTUE-02 (no comfort setup on first launch), ACC-01 (the Fairy's ending is voice-only), ACC-02.

### 12.6 Performance (Quest)
VERIFIED from code:
- **15 scene canvases + one new world canvas per**: unlock/level card, bonus board, choice board, Seed Lock board, Fairy board, legendary item, cauldron panel rebuild, shatter burst (36 images moving each frame).
- **12 TrackedDeviceGraphicRaycasters** in the scene, including on panels with nothing to press (Health and Congratulation warnings, Tutorial Notice, Level notice). HEE HEE is a raycast target on two live raycasters.
- **Text strings built every frame** in Whack, Totem, Daruma, Shooting Slimes, Sparring, Boxing, GateRun, Ball Valley, Runner and the puzzle clock (garbage every frame; TMP rebuilds only when the string changes). The Runner's lerped speed really changes, so it rebuilds nearly every frame.
- **Material leaks**: every Whack popup leaks its outline material copy. The FPS counter makes a new material on every scene reload.
- **Per-frame work while shown**: wrist inventory `BakeMesh` + `GetVertices` on the hand; Tutorial Notice `GetComponentsInChildren<Renderer>`; RoadEndNotice / ShowNotice `FindAnyObjectByType`; green path `FindObjectsByType<Renderer>` every 0.25 s.
- **Realtime lights**: up to 5 point lights for the revive coins.
- **Shader**: menus use the full `TMP_SDF` shader, not the Mobile variant.
- Already in the backlog as PERF-04: the GateRun and Ball Valley HUD strings.

### 12.7 Duplicate and obsolete UI systems
VERIFIED:

| What | Copies | Where |
|---|---|---|
| World-canvas builders | 5 | `Common/WorldUI.cs`, `Editor/SetupUtility.cs:92`, `StoryFairyBoard` helpers, `SeedLock` helpers, `TipBoardSetup` / `WalkTutorialSignsSetup` |
| Gaze-follow placement code (word for word) | 4 | `HealthWarning.cs:150-184`, `CongratulationWarning.cs:116-150`, `SaveSlotMenu.cs:460-494`, `PauseMenu.cs:602-617` |
| Notice systems | 3 | Tutorial Notice, `LevelUpNotice.ShowTitleCard` / UnlockCard, wooden boards. Plus the unused pausing level-notice path |
| Health / Congratulation warning | 2 | `CongratulationWarning` is a near copy of `HealthWarning`, and is named "Warning" though it is a victory card |
| 3D board-maker | 4 | `SparringRound`, `BoxingGate`, `BoxerPick`, `FaceBout` |
| Head-follow HUD lines | 3 | `GateRun`, `BallValleyGate`, `BackRoadRunner` |
| Countdown / result signs | 4 | `BonusRound`, `PaintBeesRound`, `ShootingSlimesStage`, `BallValleyGate` |
| Timer + last-10-s tick + red setups | 6 | |
| Score stores | 3 | `BonusScores`, `WhackScores` (never shown), `RunnerScores` |
| Fade systems | 3 | `HeadsetFade` (live), `FadeScreen` + `Fader Screen.prefab` (not in the shipping scene), the opening's Eye Lids |

Obsolete (not reachable in the shipping game):
- `GameStartMenu.cs`, `SetOptionFromUI.cs`, `UIAudio.cs`, `SceneTransitionManager.cs`: only in `1 Start Scene`, which is **off** in the build settings. `GameStartMenu` loads build index 1, which doesn't exist.
- `Core/BreakableHealthBar.cs`: no users.
- The unused `Slider` on the heart, the pausing level-notice path, and `Prefabs/BedRoom/Treasure_Chest_GAMEOVER.prefab`.
- `Assets/XRI_Examples` (122 MB): only one material (`Environment/Materials/Waterfall_Rings.mat`) is used by the shipping scene. Its UI prefabs (buttons, dropdowns, modals) are unused.
- Dead settings: Adventure `gates.picker`, `homeOrTree`, `askExtra`. The Bowling arena's own gate card and chests are blanked at run time.
- `Tutorial_1_Enemy.png` is unused.

## 13. Screenshot index

All files are in `screenshots/`.
- `NN_name.png` is a close-up: a temporary camera (FOV 40) aimed straight at the UI.
- `NN_name_eye.png` is the player camera as it was (no headset: eye height about 0.95 m, default hand poses, flat 1280 x 800 render).

"Real" means the game reached that state by itself. **Forced** means a value or call was set by hand for the picture. All distances, angles and text sizes are **MEASURED** in Play.

Numbers 12 and 28 are unused: 12 was taken while the heart had faded out (deleted), and 28 (the Fairy board) could not be reached (14.2).

| # | Files | UI | How reached | Measured |
|---|---|---|---|---|
| 01 | `01_opening_cutscene_eye` | Opening cutscene | Real, at the start of Play | — |
| 02 | `02_opening_skip_icon` (+eye) | Opening skip icon | **Forced**: hold time set to 1.6 s and `ShowSkipIcon` called | 0.15 m wide at 1.27 m, 19° off-axis, 0.42 m below the eyes |
| 03 | `03_health_warning` (+eye) | Health & safety warning | Real | 1.50 m. Body 25.3 mm = **17 dmm**, 15 lines |
| 04 | `04_save_slot_menu` (+eye) | Save-slot menu | Real | 1.30 m. "Delete Save" label 18 dmm |
| 05 | `05_delete_confirmation` (+eye) | Delete confirmation | **Forced**: test slot 3 selected, `AskDelete` called | Heading 37 dmm, message 21 dmm |
| 06 | `06_save_slot_selected_hold` | Hold-to-start fill | **Forced**: fill shown at 50% | — |
| 07 | `07_loading_screen` (+eye) | Loading screen | **Forced**: `ShowLoading(true)` over the start view (in the game it shows over black) | 0.60 m. Content centre 0.13 m below the eyes. **"Loading..." 0 characters drawn**. Reminder 25 dmm, 2 lines |
| 08 | `08_start_rooftop_eye` | Start rooftop, first meeting | Real (the dark walk) | — |
| 09 | `09_walk_sign_move` | Walk sign "Move" | Real ("Walk Tuttorial") | 6.84 m from the head, **89° off-axis**, centre 3.6 m above the eyes. Title 41 dmm, line 32 dmm |
| 10 | `10_walk_sign_teleport` | Walk sign "Teleport" | Real | As 09, on the other side |
| 11 | `11_health_hud_buffs` (+eye) | Heart HUD with buff timers | **Forced**: Elon Boong 57 s + Bone Boong 23 s given | 0.50 m, 17-18° off-axis. Number 75 dmm. Timers 18 mm = 36 dmm, **both flagged as overflowing**, drawn below the canvas |
| 13 | `13_pause_menu` (+eye) | Pause menu | Real (`Pause()`) | 0.61 m, centre 0.10 m below the eyes, 0.38 x 0.76 m. Options 36-39 dmm. **Heart HUD over the Height "−" button** |
| 14 | `14_pause_reset_progress` | Reset progress confirm | **Forced**: `AskResetProgress` (normally after a 7 s hold) | Message 34 dmm, 6 lines |
| 15 | `15_pause_quit_choice` | "Leaving?" quit choice | Real button path (`AskQuit`) | Message 30 dmm, 6 lines |
| 16 | `16_saved_sign` (+eye) | "Saved" sign | **Forced**: `ShowSaved()` and alpha 1 | 0.50 m, 29° off-axis. "Saved" 49 dmm. The cauldron was at pulse 0 (invisible). The 45% black plate disappears over dark scenery |
| 17 | `17_wrist_inventory` (+eye) | Wrist inventory | **Forced**: `forceShow` and 5 test items | 0.48 m, 43° off-axis, 0.25 m below the eyes (default hand pose). Title 36 dmm, rows 27 dmm. **Names cut off** |
| 18 | `18_candy_shop` (+eye) | Candy shop | `Shop.Open()` (normally hold right B) | 0.54 m, 5° off-axis (default hand pose). Title 32 dmm, names and prices 24 dmm, restock 19 dmm, "Special Offer" 22 dmm |
| 19 | `19_level_up_menu` (+eye) | Level-up menu | `LevelUpMenu.Open()` (normally the double fist bump) | 0.86 m, 0.10 m below. Level 43 dmm, names 29-30 dmm, points 26-28 dmm, hint 20 dmm |
| 20 | `20_level_up_card` (+eye) | Level-up card (teaching) | **Forced**: `Show(1, teach)` on a level-0 test player, so it says "0 points" | 1.25 m, 8° off, 0.66 x 0.32 m. Title 33 dmm, body **18 dmm**, 4 lines |
| 21 | `21_card_secret_win` (+eye) | SECRET WIN! card | **Forced**: `ShowTitleCard` with the real texts | 1.25 m, 0.49 x 0.24 m. Title 25 dmm. Body 13 dmm base × `<size=180%>` = about 24 dmm |
| 22 | `22_card_clean_kill` | CLEAN KILL! card | **Forced**, real texts; life set to 7 s for the picture (4 s in the game) | Body 13 dmm × `<size=220%>` = about 29 dmm |
| 23 | `23_tutorial_notice_picture` (+eye) | Tutorial Notice with a picture | **Forced**: `Show` with the start pumpkin's real title and picture. Body left empty here by mistake; the real page is 30 | 1.41 m, 0.15 m below, 0.88 x 0.80 m. Title 35 dmm, footer 17 dmm, page number 16 dmm |
| 24 | `24_tutorial_notice_long_text` (+eye) | Tutorial Notice, no picture, 3 lines | **Forced**: `Show` with the Back Road board's scene texts | 1.43 m. Body 21 dmm, 4 lines. **Footer over line 3, last line below the panel** |
| 25 | `25_working_site_notice` | WORKING SITE notice | **Forced** with the scene texts (the real one is 41) | Body 21 dmm, 2 lines (fits) |
| 26 | `26_congratulation_warning` (+eye) | Congratulation panel | **Forced**: `CongratulationWarning.ShowInScene()` | 1.50 m, 9° off. Title 34 dmm, body 20 dmm, 9 lines |
| 27 | `27_game_over` (+eye) | GAME OVER "HEE HEE" | **Forced**: canvas on and alpha 1, no death | **0.25 m**, 0.29 x 0.38 m |
| 29 | `29_tutorial_real_enemy_page` (+eye) | Real tutorial page 1 (wood "above" board) | Real (the start pumpkin's tutorial), after I moved the player 1.7 m from the Fairy | 1.74 m, **177° off-axis (behind the player)**, 0.37 m above the eyes. Title em 65.5 mm = 36 dmm |
| 30 | `30_tutorial_real_page2` (+eye) | Real tutorial page 2 (navy panel) | Real | 1.41 m, 0.15 m below. Title 35 dmm, body 21 dmm (2 lines), footer 17 dmm, page 16 dmm |
| 31 | `31_totem_bonus_countdown` (+eye) | Totem tower countdown | Practice TotemTower; chest opened by FSM event | 3.28 m, **44° off-axis, 1.17 m above the eyes**. Digits 560 mm = 171 dmm |
| 32 | `32_totem_chest_before_start_eye` | Totem start chest | Practice | — |
| 33 | `33_face_workshop_booth` | Face Workshop booth (Editor only) | Real, on the rooftop | Texts 22-40 mm em (no use distance measured) |
| 34 | `34_whack_scoreboard` (+eye) | Whack scoreboard | Practice Whack; chest opened by FSM event | From the practice start, 3.41 m: time 128 mm = 37 dmm, title 44 mm = 13 dmm, message 50 mm = 15 dmm, candies 34 mm = 10 dmm. At the 1.4 m stand spot (code) that is about 91 / 31 / 35 / 24 dmm (calculated) |
| 35 | `35_shooting_slimes_sign` (+eye) | Shooting Slimes sign | Practice | 4.90 m, 33° off-axis, 1.95 m above the eyes. 320 mm = 65 dmm |
| 36 | `36_shooting_slimes_bow_label` | Bow label | Practice | 1.22 m, 57° off-axis, 0.74 m above. 106 mm = 86 dmm |
| 37 | `37_snowman_bridge_rules` (+eye) | Snowman Bridge rules | Practice | 4.15 m, **57° to the left**, 0.75 m above. 255 mm = 61 dmm, 8 lines. The round clock already read 50. The close-up is partly behind a candy cane |
| 38 | `38_bowling_level_pick_eye`, `38_bowling_level_label` | Snowball bowling level pick | Practice | Label 0.90 m, 6° off. 60 mm = 67 dmm. From a 0.97 m eye, the snowballs hide the label's second line (ASSUMPTION: fine at standing height) |
| 39 | `39_sparring_level_pick_eye`, `39_sparring_board` | Sparring level pick | Practice; chest opened by FSM event | Board 0.77 m, 23° off, 0.18 m above. 60 mm = 78 dmm. Levels EASY / HARD / EXPERT |
| 40 | `40_back_road_runner_eye`, `40_back_road_score` | Back road runner HUD | Practice | Score 0.51 m, 21° off-axis. 26 mm = 51 dmm, 3 lines |
| 41 | `41_gate1_path_on_notice_real` (+eye) | Gate 1 "Path 1 ON" notice | Real, from GAMESTAGES "Clean for Path 1" | Shows **WORKING SITE**. Body 21 dmm |
| 42 | `42_gate1_playground_view_eye` | Gate 1 arrival view | Real | — |
| 43 | `43_gate1_card_cook_and_defend` (+eye) | Gate 1 card | **Forced**: GateRun on the PlayGround switched on by hand (the step that turns it on in a real run was not traced) | 1.43 m. Title 36 dmm, body 21 dmm, footer 18 dmm |
| 44 | `44_gate1_hud_line` (+eye) | Gate HUD line | Real GateRun, round 1 | 1.88 m, 0.55 m below the eyes, 3.07 m wide. 220 mm = **117 dmm**. "ROUND 1/3   FIND THE HAT" lies across the lower middle of the view |

![Player view: heart HUD over the pause menu](../../../docs/ui-audit/screenshots/13_pause_menu_eye.png)

![Wrist inventory: names cut off](../../../docs/ui-audit/screenshots/17_wrist_inventory.png)

![Loading screen: "Loading..." is missing above the reminder](../../../docs/ui-audit/screenshots/07_loading_screen.png)

![Gate HUD line in the player view](../../../docs/ui-audit/screenshots/44_gate1_hud_line_eye.png)

## 14. Not covered, and limits

### 14.1 Limits of the pictures and numbers
- **No headset.** The rig's camera stood about 0.95 m above the floor, and the hands were in their default poses.
  - Angles and distances of **head-locked** UIs are exact, because they are fixed to the camera.
  - UIs placed **by eye height or by the hands** (shop, wrist inventory, bowling labels, level-pick heads) will sit differently for a standing player.
- **Flat renders**, not the Quest 3 display: no stereo, no lens or pixel density, different brightness and colour. Small text looks sharper here than in the headset.
- **Readability guide (20 / 14 dmm) is an assumption** (0.1). No text was read in the headset.
- **No device profiling.** The performance findings are code facts, not frame times.
- **Forced states** are listed per picture in section 13. They show real UI objects with real or scene texts. Three of them are less natural:
  - the delete box over an empty test slot (05);
  - the hold fill at 50% (06);
  - the loading screen over the world instead of over black (07).

### 14.2 UIs not captured (facts come from code and scene reading only)
- **Fairy board** (needs the freed Fairy after the final boss). When I moved the player next to the caged Fairy, the game flow moved on to "Stage 1 - The Start" by itself and the Fairy object was gone.
- Seed Lock board, Knight tip board, Path Gate circle.
- Adventure choice, rest and rooftop boards (Editor only).
- Level menu **Bonus Stats panel**: it needs bonus points, and the test player had none.
- Bonus results board: Stage Practice ended the Totem round without it.
- Revive coins, death glass, victory banner and Thank You dance, armor HUD, guard-shield shards, damage numbers, legendary countdown, FPS counter.
- Paint Bees, Daruma bridge (Special Stage 3), picture puzzle, Dreamland.
- Gates 2 and 3 (Boxing, Ball Valley), the cauldron meter, recipe and hat card, and the Fairy Ring. Each would need its own Play session.
- Green path / Story Light.

### 14.3 What the audit touched
- **Assets:** nothing in `Assets/` was created, edited or saved by this audit. `2 Game Scene` was opened from disk and was never dirty. Play-mode changes (items given, buffs, GateRun switched on, the player moved) vanished when Play stopped.
- **Saves:** only the throwaway profile `_claude_test` was used, and it was deleted afterwards. The three real slots were not opened.
- **PlayerPrefs:** before and after differ only in Unity's own session counters (`unity.player_session_count`, session ids). No game key changed.
- **Steam:** off (`SteamBootstrap.Initialized` false) for the whole run, so no achievement could unlock. The log shows "Would unlock LEVEL_UP_GESTURE (Steam off)" from the forced level card.
- **Repository:** the only new paths are `docs/ui-audit/` (this report and the screenshots) and `docs/429-UI-Audit.zip`. Files that changed during the run belong to another work session or to the Editor itself: `Assets/Scripts/Testing/Editor/PlayThroughBot.cs`, `Exports/Tests/PlayThroughBot_*.md` and PlayMaker's `EditorStartupPrefs.asset`. `OpenXR Package Settings.asset` was re-touched by the Editor but its content is unchanged.
