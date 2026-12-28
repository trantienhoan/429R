> Reference copy • [Open current project source](../../docs/429-Xmas-Picture-Replacement.md). If the files differ, use the current source.

# 429 • Replace Christmas Picture_Hang artwork
## Claude Code implementation note

Implement this in the local 429R project using the five PNGs from 429-Xmas-Picture-Pack.zip. Extract Xmas429/ outside Assets. This note supersedes the pack's CLAUDE-IMPORT.md wherever they conflict. Replace the current Christmas art in place. Keep the existing texture layout and rendering system. No new random selection, extra material slots, runtime loaders or changes to Halloween.

**Decision per actual canvas** — If the image shares a texture atlas with other objects, paste the new art only into that painting's old UV rectangle and its safe edge padding. If it uses a dedicated image, replace that image at the existing path with the correctly prepared new pixels. Keep the Unity .meta and GUID. Use the actual local bindings even if they differ from the reference below.

## 1. Confirm the five targets before writing

Inspect the active Christmas theme overrides, prefab instances, material texture scale and offset, mesh UVs, runtime picture overrides and texture dependencies. Check the complete painting as well as all pieces. Do not infer the target from the first renderer or from the filename alone. Record the original path, GUID, dimensions, orientation, channels, importer settings and every consumer. Check git status. Back up the current working copies outside Assets and the source scan folders, including any uncommitted changes. Preserve unrelated edits.

Use this proposed assignment unless local geometry requires a different one. Filenames are relative to Xmas429/. The last column identifies the expected existing target.

| Prefab under Assets/Prefabs/Items/Deco | New source PNG | Christmas target |
|---|---|---|
| Picture_Hang_1 | Small/429_Xmas_CocoaBath.png | Furniture atlas, CANVAS[3] |
| Picture_Hang_2 | Small/429_Xmas_StarThief.png | Furniture atlas, CANVAS[2] |
| Picture_Hang_3 | Small/429_Xmas_BoxingDay.png | Furniture atlas, CANVAS[1] |
| Picture_Hang_4_Broken | Small/429_Xmas_StarThief.png | Holiday_Jigsaw_Tangled.png |
| Picture_Hang_8_Broken | Big/429_Xmas_SnowFortShowdown.png | Holiday_Jigsaw_Sled_Ride.png |

The square Star Thief intentionally appears on a wall and a small jigsaw. Big/429_Xmas_ToyWorkshop.png is the alternate wide print. Use it for a separate intact Picture_Hang_8 only if that prefab actually spawns with a distinct, Christmas-specific canvas. Otherwise keep it as a selectable offline bake option for _8_Broken. Default to Snow Fort Showdown. Never write two sources successively to the same target or add another runtime system to fit the alternate.

**Exclusions** — Leave intact Picture_Hang_4's story portrait, all original Halloween assets, unrelated frames and props untouched. The reference deliberately excludes Picture_Hang_1–3_Broken from Christmas Prints. Preserve this. If the local project has added dedicated Christmas overrides there, use the corresponding wall art only for confirmed separate Christmas slots. Never edit the common base atlas to force the change.

## 2. Patch existing atlas paintings

- Inspect Assets/Scripts/Themes/Editor/ChristmasThemeSetup.cs (PrintParts, AtlasXmasPng, AtlasXmasMatPath) and Exports/Xmas/tools/compose_paintings.py (CANVAS, PAD, to_atlas). The expected material is Bedroom_Set_1_Mat_Xmas. The expected image is Assets/Themes/Christmas/Textures/Furniture/Bedroom_Furniture_Set1_AlbedoTransparency_Xmas.png.
- Start from the **current Christmas atlas**. The original to_atlas() reads the base atlas and can erase other seasonal prints. Reuse its geometry math only. Do not run the old full generator over the live texture.
- Reference canvas bounds below are in the source script's image coordinates, origin upper left. Verify against the local texture resolution and UVs first. Do not vertically flip these coordinates a second time.

| Wall | Script key | Left | Top | Right | Bottom |
|---|---:|---:|---:|---:|---:|
| _1 | 3 | 991.6 | 492.8 | 1266.5 | 770.4 |
| _2 | 2 | 1291.1 | 267.7 | 1485.3 | 462.3 |
| _3 | 1 | 1005.2 | 265.2 | 1204.9 | 465.4 |

- Fit each square to its visible rectangle with a centered, aspect-preserving crop. Downsample once with high-quality filtering. Extend the edge pixels into the verified gutter only. Reference padding is 6 atlas pixels. Clamp to free space and preserve alpha or packed data. Preserve atlas dimensions, frame, wood, rug, bedding, books and other UV islands. Write all three edits to one staged output.
- Compare decoded pixels against the backed-up atlas. Fail before applying if any pixel outside the three allowed rectangles plus verified gutters differs, or if neighboring islands overlap. Verify that each intended rectangle changed.

## 3. Replace standalone images

Inspect Assets/Scripts/Themes/Editor/ThemeHolidayJigsawMenu.cs and Assets/Themes/Christmas/Textures/. Trace Holiday_Jigsaw_Mat and Holiday_Jigsaw_Big_Mat to the actual source files.

- Small square — fit Star Thief to the existing upright texture, normally 1024 × 1024. Preserve existing edge treatment. Crescent moon upper left, red bauble lower left.
- Wide jigsaw — first inspect the current source PNG orientation and material tiling. The reference uses a sideways canvas. For that layout, fit the upright artwork to the visible 2.75 × 1.55 m frame, encode the same pre-rotation dimensions as the old print (typically 2048 × 1024), then rotate clockwise once to the stored portrait layout (typically 1024 × 2048). This storage transform compensates for existing UVs. Confirm the displayed moon is above the slime, fort left, shield right. For an upright standalone slot use its actual layout instead. Do not combine this transform with the random pool's turned-texture conversion.
- Keep the old filename, extension, .meta, material references, texture transforms, mipmaps, compression and importer settings. A single shared standalone image for the whole painting and all its pieces needs one replacement only. Never manually cut the PNG into jigsaw tiles.
- If a texture also serves Halloween or an unrelated object, do not overwrite it globally. Reuse an existing Christmas-only override if possible. Otherwise isolate just the affected Christmas artwork in an editor-created copy, bind only the intended seasonal slots, and report this exception. If the destination cannot be identified safely, leave that target unchanged and continue the other verified replacements.

## 4. Apply and verify

- [ ] Make a repeatable offline patch step with a dry run, an explicit five-target mapping, optional wide alternate and a restore path. Keep original PNGs untouched. Record the command. If a future print regeneration would overwrite the work, document when to reapply the patch.
- [ ] Reimport only changed textures. Check references after import. Do not rebuild all themes, regenerate meshes or run Set Up Random Puzzle Pictures. That menu can prune generated textures. Check RandomPuzzlePicture.Awake/Pick if the runtime appearance differs from the material preview. Respect the current Christmas selection logic and do not change global random pools.
- [ ] Render intact walls 1–3 even when a particular wall does not spawn in the current room. Check actual active room placements separately. Verify the broken 4 and 8 in their loose, partly completed and solved states. Check 9 and 28 pieces against their completed picture, including edges and orientation.
- [ ] Check close-up and distant views for bleed, clipping, seams, dark material artifacts or distortion. Switch Christmas → Halloween → Christmas, then reload. Verify the original story portrait and Halloween artwork return as expected. Restore the user's starting theme.
- [ ] Confirm no changes to puzzle rules, achievements, saves, colliders, frame geometry, gameplay, original GUIDs or unrelated textures. Run the bake twice and confirm identical decoded output. Report applied and skipped targets, changed paths, before/after previews, test results and exact rollback steps. Mark Unity and headset checks pending if unavailable.
