> Reference copy • [Open current project source](../../../docs/candy-art/429-Candy-Models.md). If the files differ, use the current source.

# 429 • Wrapped candy replacement

Claude Code, model all twelve designs in Blender, export them, integrate the six pickups and six magic previews into Unity, and test the swaps. Deliver editable source and the imported game assets. Work through the steps below in order. Keep unrelated changes intact.

## Art direction and source of truth

Read [candy-models.csv](../../../docs/candy-art/candy-models.csv) for IDs, model names, emblem shapes and color mappings. The six pickup colors are the existing Candy_Colours.asset RGB values rounded to bytes. The six preview colors are proposed swatches from the magic concept. The legacy_pickup field identifies the old reference, never a new gameplay mapping.

- Local [Knight UI](../../../docs/clover-choices/Knight-Choices.png) shows the exact proportions and visual style to match. Use only its candy objects as references.
- [Six low-poly stat candies.png](https://chatgpt.com/library?file_id=libfile_5bdf480877a88191a8aa4fbc78a2595a&account_id=personal) and [Magic power candy reference sheet.png](https://chatgpt.com/library?file_id=libfile_8395cfeb0e988191a20ae9e5a8747fcc&account_id=personal) show the complete lineup. If these links require an account, the local mockup and CSV contain the instructions needed to proceed.
- **Keep each existing pickup's color.** Check Assets/Data/Inventory/Candy_Colours.asset, the prefab material, texture and live tint side by side before editing. If a rendered original differs from the table, match its visible base color in the same light and record the discrepancy. Respect sRGB and linear conversion exactly once. Keep the slime mapping and all gameplay color data unchanged. The brighter concept art illustrates shape and lighting. Ignore stale color comments in CandyColours.cs.
- The magic palette applies only to new board previews. Keep existing card colors and gameplay data. If a magic preview also serves as a physical pickup, separate those uses first.

## 1. Audit and baseline

Check the working tree and project instructions. Inspect CandyKinds.cs, CandyColours.cs, the six Assets/Prefabs/Items/Breakable/Candy_N.prefab roots and their inventory definitions. Only 1, 2, 4, 5, 7 and 8 are active. Leave 3 and 6 retired.

Record each root GUID, renderer path, mesh and material references, orientation, world size, pivot, attach points, colliders, Rigidbody, XR grab, PlayMaker FSMs, mouth and crush logic, particles and drop transforms. Capture the original lineup in the same lighting used for the final comparison. Trace renderer and material writes in scripts and FSMs. Check if scripts cache the root renderer, drive its color or copy its mesh.

Search original mesh GUIDs in scenes and prefabs, plus direct FBX paths in the editor builders. Known references include both rooftop bases, Play_Ground_Z, bedroom candy baskets, five Dream_Candy prefabs and the Dreamland marshmallow props. Classify visible pickups, decoration, collider-only references and cooking props. Do not globally overwrite the original Bedroom_Stuffs FBXs.

## 2. Build one reusable Blender source

1. Keep the master .blend and repeatable Blender Python export script outside Assets, for example Tools/CandyArt. Generate the twelve named exports from the CSV. Put only Unity-ready FBXs and shared material assets under Assets/Models/Candies/Wrapped. Follow the project's existing import conventions.
2. Prototype Wrapped_01 and Magic_Freeze first to catch orientation, scale and fine-detail problems. Then build the other ten without waiting for approval. Set the local origin at the sweet's center. Use left-to-right X, vertical Y and the camera-facing front in Unity. Verify with ModelLook after FBX conversion. Apply scale, fix normals, triangulate deterministically and export selected meshes only.
3. Start from a plump, gently flattened 10–12 sided oval. Use broad front and back faces with one faceted bevel band. Whole width about 2.25 times height. Center about 1.2 heights wide, depth about 0.75 heights. Pinch each side into a short folded neck, then flare out to a fan about 0.85 heights tall. Give each end three or four pleats with a modest twist. Match both wrapper ends to the body color. No ribbons, text, numbers, loose geometry or glossy transparent plastic.
4. Put one thick ivory emblem on each broad face. Target 55–70% of body height, shallow relief and a small bevel. Orient both faces independently so directional marks read correctly from either side. Use a single unified silhouette for the fist. Make the snowflake and magnet readable at arm's length. Avoid coplanar surfaces, thin lines and tiny floating details.
5. Aim for 300–500 triangles per complete pickup, including both icons. Use one opaque shared material, one submesh per model and a small padded palette texture or the project's supported vertex colors. Join pieces after editing. Use baked shading for relief if needed. Preserve tint behavior and allow GPU instancing where compatible. No extra lights, outlines requiring another pass, animated materials or per-object material clones. Record actual counts.

## 3. Swap the six physical candies in place

- Edit existing prefabs with Unity prefab APIs. Retain paths, .meta files, GUIDs, root objects, serialized references, stat IDs, quantities, buff duration, eating, grabbing and throwing. Prefer replacing the existing visual MeshFilter and material. Preserve the renderer referenced by scripts. Bake mesh offsets into the visual asset when the root also drives gameplay. Never scale the physics root to fit the model.
- Fit the center to the old grab and mouth contact region. Keep the whole wrapper close to the old pickup's practical footprint. Test tiny and tall originals separately. Keep current collider and physics settings first. If an old shape leaves serious clipping or unreachable grips, document and narrowly adjust simple colliders after testing. Preserve all triggers. Check shadow, trail, growth and burst effects. Verify no old mesh remains visible underneath.
- Use one repeatable Editor command with dry-run and apply modes. Validate expected references first, skip already-correct entries, report unexpected overrides, and write only targeted changes. Run twice and confirm the second pass makes no asset changes. Keep old models for unrelated uses and rollback.
- Reuse the matching pickup visuals on Dream_Candy_1, 2, 4, 7 and 8. Inspect their nested model instances and update the relevant DreamBuild source for regeneration. Preserve Dreamland-specific scripts and affordances. Keep Dream_Marshmallow and Dream_Marshmallow_Stick as food for roasting. DreamBuild.Garden.cs explicitly loads Candy_5.fbx for that purpose. Do not put a wrapped candy on the fire.
- Update visible loose candy copies in the rooftop kit, original rooftop, playground and baskets where they represent these pickups. Preserve unrelated food, canes, baskets and boxes. Check mesh-based break fragments for the old shape. Check inventory and cooking icons in Assets/Data/Inventory/Icons and Assets/Data/Cooking/Icons. Refresh icons depicting replaced pickups from the new meshes while preserving sprite GUIDs, framing and transparency. Keep a literal marshmallow icon for a marshmallow recipe. Flag obsolete eyeball or candy corn display names for review without changing save keys.

## 4. Use separate models on the magic board

The six powers in Assets/Resources/Adventure Settings.asset currently reference the physical pickup prefabs. A pickup plus would otherwise appear on Chain Zap. Create lightweight render-only prefabs for the six Magic_* models, with no pickup behavior, physics or particles. Assign each by power id from the CSV. Change only model references. Leave effect IDs, numerical values, probabilities and unlocks intact.

Update Assets/Scripts/Adventure/Editor/AdventureMenu.cs too. Power_ currently uses Fill with the old breakable prefab path. Update defaults for new configurations and migrate existing old references explicitly since Fill skips populated fields. Retain unknown custom overrides and report them. Verify RunPowers.CandyChoice, ChoiceBoard.Card, ModelLook and PowerSigns. Keep a fallback sign when a preview is unavailable. Avoid a duplicate corner symbol when the new front emblem is already readable. Do not change other board types.

## 5. Acceptance checks and delivery

- Compare before and after under the same light on a bright rooftop and in a dark room. Check both eyes, arm's length, distant drops, front, rear and side views. Confirm all six existing colors and distinct icons. Check both orange pickups in particular.
- Spawn every active type from actual drops and shop sources. Grab with either hand, throw, eat, crush, store, reload and verify its correct effect. Check slime color drops, Candy_4 runner speed, high-volume candy spills, baskets, Dreamland and roasting.
- Show all six magic previews through real choice boards. Confirm the correct emblem, original power and unchanged selection behavior. Check generated icons, missing materials, prefab overrides, unexpected asset diffs and console errors. Repeat the editor setup and verify nothing reverts.
- Compare frame time, batches, material count and allocations during a dense spill against the original. Test a PC VR build when available. Clearly mark unperformed checks.
- Deliver the .blend, generator, FBXs, material, preview prefabs, migrated assets, and Editor command. Save a front/back lineup, in-hand comparison, board captures and concise validation log under docs/candy-art/review. Include changed paths, remaining exceptions and rollback steps. Revert only this work if rollback is needed. Do not publish.
