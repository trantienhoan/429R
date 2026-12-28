# 429 | Castle furniture and playroom blocks

[Castle barrels and spider reveal – model and animation references](Barrels/README.md)

Claude Code handoff • 25 December 2026 • local review at 67392891 with working files present

Work in order. First ship a consistent visual pass that keeps current interactions intact. Make any new throwable behavior independently reversible. No enemy, weapon balance, economy, save, room layout or progression edits. Respect local instructions, concurrent art work and Unity ownership. Record baseline screenshots, HEAD, dirty files, active theme, target and scene. Work on original 429 assets in backed-up authoring copies. Preserve GUIDs and unrelated changes. Never batch-save the project.

**Status, 26 December 2026:** sections 1 to 3 are in the game and tested in the Editor, not in a headset. Go back with Tools > 429 Game > Art > Castle Furniture > Back To The Old Furniture. Section 4 (new throwable pieces) is not started. The dark `Lair_` furniture wears the same new look in darker colours (the owner's choice, 26 December). The room doors are still the old ones and wait for a new concept from the owner.

## 1. Establish the look on a small set

![Break and throw](Break-and-Throw.png)

Start in a disposable preview scene with Wood_Box, Bedroom_Work_Table, Livingroom_Book_Shelf, Livingroom_Sofa_Small and both Jenga assemblies. Also inspect a normal room spawn in Play Mode. Use Prefab-Map.csv as a starting list of 80 room-folder prefabs, six block parts and their common drop. Its GUID matches are direct serialized references only. Blanks can indicate inherited or runtime references. Trace nested prefabs, FBX material remaps, renderer overrides, PlayMaker break events and theme swaps before editing. Confirm active variants. Do not reactivate retired content.

Compare Exports/Remodel/Furniture_Fix/Furniture_now_sheet.jpg and Furniture_new_v1.jpg with current imported meshes. These are historical guides. Take scale, supports and fracture boundaries from the actual prefabs. The concept boards show finish and interaction ideas only. Keep original geometry, UVs, seams, pivots, names, supporting surfaces, hitboxes, rigidbodies, audio, loot sockets and interaction layers. Paint highlights into existing maps where possible. Use clean colour planes and soft gradients without noisy grain. Avoid real-time lights, transparent trim and new material slots.

| Surface | Suggested sRGB | Meaning |
|---|---|---|
| Honey / chestnut / cocoa | #E9A353 / #A55830 / #60351F | Lit tops, sides and feet. Pale end grain on loose wood |
| Slate steel | #526786 | Reinforced furniture, with dark edge bands |
| Emerald / gold | #126349 / #F4BF52 | Valuable chest and active hardware. Matte brass on decorative fittings |
| Navy / berry / petrol | #223968 / #A52A40 / #14595C | Bedding, upholstery and table runners |
| Ivory / orange | #FFF1C9 / #F47D24 | Seasonal symbols and page edges |
| Violet | #7546AB | Only existing cursed props |

Review at arm's length and 3 m, in darkness and on white Christmas floors. The owner should recognize an ordinary box versus a reward chest, the books versus shelf frame and a wood block versus a heavy one without text or bloom.

## 2. Jenga first after the sample

![Wood and brass block finish](Playroom-Blocks.png)

Treat the tower picture as a finish reference. Preserve the exact layouts in Assets/Prefabs/BedRoom/Jenga_Block.prefab and Jenga_Block Chaos.prefab. Both use Assets/Prefabs/Items/Metal_Block/Jenga_Block.000 through .005. Their folder name is misleading. These are the direct source counts in the reviewed assemblies, before any runtime changes.

| Part | Material | Serialized mass | Standard | Chaos |
|---|---|---:|---:|---:|
| .000 | Brass | 600000 | 1 | 1 |
| .001 | Brass | 600000 | 0 | 4 |
| .002 | Brass | 600000 | 2 | 4 |
| .003 | Wood | 300000 | 2 | 13 |
| .004 | Wood | 300000 | 2 | 14 |
| .005 | Wood | 300000 | 3 | 8 |

1. Check instance overrides and the actual material slots before applying paint. Keep all masses, constraints, friction, damping, collision detection, sleep and contact settings untouched. The reviewed box sizes are approximately 0.500 × 0.500 × 1.493 local units. Do not round them or resize anything. Keep candle and pumpkin spawn transforms, effects and hit behavior.
2. Wood gets caramel sides and one ivory chevron on a chestnut end. Brass gets a dull warm side and two ivory chevrons on a deep teal end. The marks indicate weight class only. Use both seasons unchanged. No raised hardware, outline meshes, particles or per-block animations.
3. Inspect Assets/Scripts/Rooms/Editor/SpookyRoomsSetupMenu.cs. Its setup also targets both Wood_Box and Wood_Box_Weapon_Main and their broken versions for Jenga wood. Do not paint chevrons onto a global wood texture. Check UV islands on all six models. If distinct end UVs exist, use a block-only shared copy per finish, assigned to the existing slot. If faces overlap, use a compatible existing vertex-colour mask or omit the symbol and rely on contrast. Do not unwrap, add faces or alter collision to force it. Verify setup regeneration on an isolated copy.
4. Inspect Assets/Prefabs/Items/Broken_Stuffs/Jenga_Block_Drop.prefab. Match exterior and interior to the actual source. Do not add a new fracture to an unbreakable part. Avoid creating extra throwables on tower collapse.
5. Compare standard and Chaos at rest for 30 seconds after settling, then repeat the same side hit, low strike, top strike and full collapse. Compare drift, initial stability, release order, damage, goal completion, pooled cleanup and reset to baseline. Check crates for leaked markings. Test tower behavior in both themes.

## 3. Furniture and seasonal finish

![Everyday and Christmas prints](Two-Seasons.png)

- Wood_Furniture_Mat has direct references in 38 room-folder prefabs and importer references in 85 FBX metadata files under Assets/Models. These overlap. Inspect consumers before broad edits. Reduce existing grain and high-frequency normals together. Check Wood_Floor_Mat separately on beds and boxes. Do not recolour entire rooms to fix a prop.
- Sofa_Furniture_Mat references floor_mat_albedo.png. It appears on both sofas, LivingRoom_Stool and Livingroom_Table, Table_2, Table_2+Magic_Hat and Table_3. Separate upholstery from runners via shared existing-slot assignments. Match the sofa drops too. Apply any illustrated runner only to existing cloth areas. No extra cloth simulation. Do not add a floating cushion where none exists.
- Keep wood, steel, crates, barrels, books and Jenga constant. Everyday has pumpkin prints. Christmas has ivory snowflakes. Bed and pillow share the fabric family. Use existing seasonal texture swaps for textile regions. Leave unrelated atlas regions untouched, especially hats, candy and clover. Inspect Bedroom_Set_1_Mat and Bedroom_Set_2_Mat plus ChristmasThemeSetup.cs. Preserve the existing wall art, puzzle images, ratios and jigsaw cuts. The castle paintings illustrate the framing treatment. No stockings or physical snow on furniture, including small, metal, lair and magic-hat tables.
- Storage gets pale working edges and dark supports. Give books solid jewel covers, broad cream page blocks and gold spine bands. Bedroom gets navy quilts with a warm hem. Living room gets berry upholstery and petrol table accents. Metal variants get slate surfaces and existing strong highlights. Preserve recognizable silhouettes, armor chest badges and cursed barrel cues. Do not imply a drawer opens if it cannot.
- Check ordinary crates, weapon boxes, all barrel variants, treasure chests, clocks, stools, beds, shelves, baskets, fireplace, mantle props and hanging shelves in that order. Keep old interaction rules. Match every actually spawned broken part to its intact parent, including hidden inner faces. Check reused lair and minigame versions separately.

## 4. Optional prototype after the visual pass

Enable only in a local test scene behind a default-off switch. Reuse current pickup behavior and release actual existing contents before considering new objects. Never add rewards or duplicate break events.

| Break event | First trial | Guardrail |
|---|---|---|
| Shelf | Release up to 3 existing Bedroom_Book_* pickups | Count already loose books. Trace actual owner before changing the shelf |
| Desk or chair | Let one existing blunt board or leg be grabbed | Replace one loose fragment, keep its break visuals. Skip if no suitable part |
| Sofa or bed | Release one soft cushion or pillow | Use existing grab setup with low impact. No automatic weapon or stat grant |
| Clock | Brief tick and two cosmetic cogs | No new persistent rigidbodies or repeats |
| Basket | Make existing candy drops easy to see | Keep exact count and reward events |

Inspect BreakableFurnitureMenu.cs and MetalFurnitureMenu.cs first. The setup can overwrite tuned health. Do not run it as an art step. Avoid root jiggle because items sit on these surfaces. Keep Fairy Shield cleanup and room reset intact. Start with at most 6 additional active pickup bodies per room, zero extra if constrained. Skip new spawns at the cap. Never reclaim held items. Use the existing pickup lifecycle. EffectPool is for compatible visual effects only. Reset colliders, velocities, subscriptions and state on reuse. Keep fragments away from the player's head and avoid immediate self-damage.

## 5. Acceptance and handoff

1. Create separate checkpoints for art, block materials, seasonal swaps and optional prototype. Report files changed, links still unresolved and a rollback per pass.
2. Verify compile and import, nested overrides, no missing references, no material multiplication, no unplanned geometry changes. Compare Everyday → Christmas → Everyday in a backed-up copy. Confirm no changes to player faces, clover, hats, rewards, doors or room completion.
3. Grab with either hand, throw, break, carry through cleanup where allowed, drop and replay. Stress a shelf break plus a Chaos collapse. Repeat 3 times. Check for duplicated objects, elevated resting physics cost or retained event listeners.
4. Capture before/after from identical eye height and match refresh, lighting and settings. Compare render batches, triangles, memory, physics, CPU and GPU frame time in the busiest shot. Test PC VR and native Quest separately where available. Flag any headset tests still pending. Never claim headset validation from Editor screenshots.
