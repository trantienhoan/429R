# 429 • Environment kits for Claude Code

Start with the rooftop. Keep the enemy session independent. This is a review of trantienhoan/429R, revision b1dfa3e3d1ba6d536aa6ba326254be14a2005d1b. Check the local changes first. Do not reset or overwrite concurrent work. The counts describe saved assets, including inactive and alternative sets. They are not per-frame renderer counts.

## First five minutes

1. Extract the ZIP outside Unity. Copy only KitBrowser429.cs to Assets/Editor in the project. Respect the local Unity session lock. After scripts compile, open **Tools → 429 Game → Art → Kit Browser**. This optional Editor tool has not been compiled in Unity here. It reads the three saved prefab assets. It does not save, rebuild, instantiate or switch themes.
2. Click a tab and filter by object path, mesh or material. Click a name to ping an asset, or copy its path. Use the shared-material filter before changing wood and metal. It detects shared material objects across these three roots only. Other consumers and materials sharing one texture require dependency inspection. Verify script-spawned models, theme changes and runtime material properties in Play Mode.
3. Use Modules.csv to prioritize pieces and Materials.csv to check direct GUID occurrences. A zero means no direct reference of this kind. Nested prefabs, importer remaps, renderer overrides and scripts can still use it. Compare the three numbered reference images for colour and shape. Current interaction design takes precedence over legacy gate artwork.
4. Keep one working sample of each surface in a separate preview scene outside the build. Arrange a straight, rotated corner, opening and floor edge with a 3 m viewing marker. Reference existing assets. Do not duplicate entire kits or add this preview to production scenes.

## 01 • Rooftop first

Open Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab. Inspect Rooftop_Base_Pos in the actual scene to confirm the chosen base. RooftopKitBaseMenu.cs rebuilds from Rooftop_Base_Z. RooftopKitMenu.cs creates pieces under Assets/Prefabs/Rooftop/Kit from Assets/Models/Rooftop/Kit. Keep the assembly and fitting steps separate. A hand edit confined to the generated base may disappear on rebuild.

**First sample** • Rooftop_Kit_Block_0 plus Rooftop_Kit_Battlement_block_1, one short corner and one gap. These two repeated pieces alone have 10 and 12 direct nested placements. There are 4 gates, 4 gaps, 4 of each corner, 1 center and 1 Cube_3 pile detail. That is 40 direct placements from 8 of 15 source prefabs. Defer the other 7 until a dependency or runtime check confirms a need. Preserve the active tree blockers and the Back Road entry. Cube_3 is referenced as Pile Cube 3 in the builder.

- Everyday stone should use a readable slate top (#637599), plum vertical face (#414469) and muted blue joint (#343951). Christmas uses periwinkle side faces (#8585C4) and pale snow caps (#EDF5FF). Keep floor details quieter than enemy faces and warm grips. Keep the existing center clover, interaction cues and all seasonal symbols that still apply.
- Verify Rooftop_Kit_Floor_Mat and Rooftop_Kit_Wall_Mat on the imported pieces. ChristmasThemeSetup also references Rooftop_Wall_Mat. The names identify different assets. Inspect both theme results before changing a mapping. SnowyBowlingMenu references the kit wall too. Test the bowling island after a change. Preserve Rooftop_Kit_Joints.asset, center lid, joints, active teleport surfaces, fall edges and shattering pieces.
- Initially repaint one matching colour texture and its seasonal counterpart. Check opposite edges of the 8 m tiles and 90-degree joins. No procedural grain. Suppress normal-map detail that contradicts the painted snow. Keep wall undersides and vertical contact faces clear of snow. No new material slot, transparent snow layer or additional collision.
- Motion only after the still sample passes. Reuse a lantern's existing light cue or shared emission with a slow ±5% change over about 3 s. If a decorative banner already exists, limit a tip movement to about 2 degrees. Keep the ground, trigger roots and gates stable. Avoid per-block update scripts. Test disassembly and re-entry. No changes to existing clips.

## 02 • Storage, bedroom and secret room

Open Assets/Prefabs/Bases/Bedroom_Kit_Base.prefab. Source Assets/Models/Rooms/Bedroom_Kit.fbx. Builder BedroomKitSetupMenu.cs. Confirm Bedroom_Base_Pos. Inspect Mini, Big and Secret. Keep the 9 m floor and 7.5 m main interiors. Do not animate the floor. Existing serialized entrance and exit settings are 2.67 and 3.33 seconds respectively.

- Start with BR_Kit_Wall_3m, Wall_1p5m and Wall_0p75m. Their standalone names occur 16, 10 and 2 times. The narrow filler has a distinct BR_Kit_Wall_0p75m.asset. Check its UV boundaries separately. Sample a window and a wide door before approving a repeat.
- Preserve the **6 m wallpaper**. Show a full repeat across two 3 m segments and inspect the short cuts. Use a simple timber frame and pale parchment in storage, a deeper night-blue textile accent beside the bed. Start with shared neutral wall paint and use existing objects to distinguish rooms. A global wallpaper change reaches Secret too.
- Keep door chains and locks distinct from trim. Exercise shortcut, locked and chained doors, wobble and fragments. Check the old room-light path, ceiling, secret reveal, floor edge fade, Cloud Sea 429 and teleport borders after any rebuild. Keep all tables snow free. Christmas floor snow is intentional.

## 03 • Living room, playroom and secret room

Open Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab. Source Assets/Models/Rooms/Livingroom_Kit.fbx. Builder LivingroomKitSetupMenu.cs. Confirm Livingroom_Base_Pos. Inspect Living, Play and Secret. The main room is 9 m square. The playroom has a 7.5 m core and four 1.5 m arms before its gameplay scaling. Check both 1× and 1.5×. Keep the existing motion timings.

- Start with LR_Kit_Wall_3m (33 direct names), a half wall, door and one arm end. Use petrol green (#125357), dark timber (#613839) and small brass accents (#E9B653). Lower wall contrast behind toys and portal openings. Keep the hearth warm. Match the breakable brick interior to the intact surface.
- Preserve the **3 m wallpaper** repeat. Inspect Livingroom_Wall_Spooky_Arm_End separately. It has 4 direct references in the saved base. The regular wall uses base and emission maps, the arm-end theme entry uses the base map. Compare under real room lighting before changing shaders.
- Check all four brick ends, portal lights, shortcut, double doors, ceiling break, arm-floor edges, chase sightlines and secret room. Keep puzzle crops, hanging picture drops and placement anchors intact.

## Shared change rules

- Both interiors reference Wood_Floor_Mat 1 and Bedroom_Metal_Mat. Livingroom also uses Bedroom_Metal_Mat 1. The rooftop builder remaps metal to Bedroom_Metal_Mat too. Avoid global colour edits until intended consumers agree. Preserve existing UVs, scale, names, sockets, colliders, baked data, incoming references and object GUIDs.
- Runtime RoomKit.RunWallpaperOn writes per-slot _BaseMap_ST using a MaterialPropertyBlock. Preserve the offset data and shader property. Never replace that block wholesale. KitWallpaperMenu records repeat lengths. Keep wallpaper seamless, including across corners where intended. Everyday sources live under Assets/M_Textures/Combos/Wall_Stylize_Set_1, Christmas counterparts under Assets/Themes/Christmas/Textures/Rooms. Inspect Bedroom_Wallpaper_Spooky.png and Livingroom_Wallpaper_Spooky.png with their _Xmas counterparts. Keep base and emission synchronized. Respect the existing snow-floor override.
- Preserve protected candies, witch hats, clover and character assets. No stockings. Keep interactive pieces independent. Existing doors, boxes, loose props and breakable walls carry the play. Keep structural floors, fall protection and room transitions stable.
- Prefer material and texture work first. For a required generator change, inspect RooftopKitFitMenu, KitDoorFitMenu, PlayroomArmsMenu, LivingroomFallEdgesMenu and FloorEdgeFadeMenu. Verify cloud sea, themes, decor, secret rooms and all added overrides survive. Test rebuilding only on an isolated copy after recording dependencies. No bulk reimport while the enemy session owns Unity.

## Acceptance

Capture the same eye-level view in both themes, then compare the seasonal round trip. Check floor placement, seams, door usability, held item clearance, transitions, jigsaw pictures, gate exits and breaking props. Compare actual CPU and GPU frame times, batches, triangles, memory and overdraw at identical settings. Aim for zero additional surfaces or draw calls on repeated pieces. Test native Quest and PC VR separately where available. Mark untested items pending. Return a separate checkpoint per kit and a short list of edited source assets, skipped dependencies and screenshots. Stop art expansion if a room loses an interaction, a theme swap or stable frame timing.
