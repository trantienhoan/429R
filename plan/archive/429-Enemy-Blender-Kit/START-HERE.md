# 429 • The Snow King and his three minions
## Claude Code | Blender art direction and production brief

Implement Christmas cosmetics for the existing 429R enemies. Start with the three texture passes and one isolated boss preview. Preserve Halloween, player-drawn faces, gameplay, saves and other local edits. Compare with the latest local scene before touching shared assets. Use a staging folder outside Assets for all previews.

## Reading the pack

- Open Blender/429-References.blend and use the scene dropdown to switch enemies. Press Numpad 1 and Home if needed. Each scene contains a packed reference image empty. The PNG sheets under Concepts can also be loaded as references in a working file. These are design drawings, not metrically aligned views, UV textures, or replacement meshes.
- Source priority is current game rig and hit volumes, then written constraints here, then the pictures. Ignore inconsistent appendage counts and perspective in the art. Preserve existing appendages even where they are hidden in the drawings. Scale cues below are aesthetic starting points relative to the local mesh, never absolute world units.
- Geometry contains three inspection reports generated in Blender 4.3.2 from the repository FBXs with animation import off. file is empty because the comparison scenes were unsaved. Spider_Smol_and_Anims in the report filename stands for Spider_Smol_&_Anims. Native source and imported FBX vertex counts can differ. Compare like with like.
- Local native headers sampled from GitHub indicate Blender 5.2 for Bee, Cockroach and Pumpkin_Boss_Z, 5.3 for Spider. Use a compatible local Blender. Do not resave in an older version. Verify which boss source the pipeline uses before editing. Never assume Pumpkin_Boss_Z2 is authoritative.

## Art rules

The snowmen use cursed coal to summon bugs. Repeat one small violet highlight inside a dark angular socket. Keep the Knight's green clover exclusively on friendly equipment. No green recoloring of normal snow bugs. Retain intentional green merged, red mini-boss and rare variants and their existing attack cues. Preserve current eye material if shared with a combat or rarity signal. Use the violet around the socket instead.

Suggested sRGB palette for the first pass

| Material | Light | Shadow | Treatment |
|---|---|---|---|
| Packed snow | #FFF8F2 | #B2B5EA | Broad sculpted facets and one cool underside plane |
| Coal | #48334D | #221C33 | Matte chipped edges, plain readable brows |
| Cursed center | #F2B6FF | #932BCE | Small, dark-rimmed, keep readable without bloom |
| Twig | #945546 | #482831 | Warm joints, darker undersides |
| Festive cloth | #EB3346 | #941831 | Two broad folds and one stitch detail |
| Ice | #BBEFFF | #428BD9 | Opaque painted bevel and hard white edge |
| Brass | #FFD355 | #BC6419 | Flat painted rim, no reflective shader |

## 01 • Pumpkin_Boss_Z / The Snow King

**Read from across the rooftop** — floppy red Santa hat over a short three-point gold circlet, red scarf, oversized snow fists and one cracked violet button. He looks regal until he misses a punch.

- Target Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab. The original Assets/Models/Enemies/Pumpkin_Boss_Z.fbx has pumpkin_boss_armature with 32 bones and a pumpkin_boss mesh of 7,220 triangles in this import. Do not export over it. Work in a copy of Exports/Xmas/Xmas_Models.blend, collection Xmas_Snowman_Boss. Check Exports/Xmas/tools/xmas_models.py and boss_bind.json. Preserve the XB_ object names, export_name properties, bind-space offsets and export_file groups. The Christmas model is assembled from Snowman_Boss_Parts.fbx into Snowman_Boss_Z.asset on the existing bones by Christmas Setup > 1 Snowballs. Check the local menu before rebuilding. A full generator run may overwrite manual work.
- The FBX contained 20 separate parts. Retain Snowman_Base, Waist, Chest, Head and Collars, and the existing shoulder, elbow and fist pieces on both sides. SnowArmChain provides the intervening arm spheres. Do not model a second chain. Preserve the original fist asymmetry and existing true-form leg behavior even though the sheet depicts the stacked pose.
- Snowman_Hat • fit three low gold points against the front red fabric just above the white band. Keep the soft tip bending backward. Fit inside existing hat bounds. Put any geometry into the existing hat part using the current palette and binding. Do not add a separate crown bone.
- Snowman_Buttons • identify the top chest button by its actual position. Enlarge only its visible front if clearance permits, target about one quarter of chest width. Paint an off-center Y-shaped violet fissure. Other four buttons stay dark. Preserve their original positions, even though the drawing groups them. This is a summoning cue, not a new damage zone.
- Snowman_Scarf • short rear tail, preserve the existing mount. Keep clear of the shoulders, waist lights and face at maximum extension. Keep wire and bulbs on their original objects. Preserve the nose, brows, eyes and mouth as separate mapped parts. A smug low brow should become a startled high brow on recovery only if an existing channel supports it.
- Test head emergence, laugh, both single punches, double slam, cyclone, throw, dizzy, full body jump and defeat. Capture the scarf and crown during head-top movement. Do not re-enable disabled crack effects or touch hit logic.

## 02 • Spider / Holly ambusher

**Read** — wide bent legs, a round high snow abdomen, holly and two luminous eyes. Even when the face vanishes under furniture, the holly identifies it.

- Assets/Blender/Spider_Enemy_NEW.blend and snow_spider.py. The repository FBX has Spider_Armature with 57 bones. Spider_Smol and Spider_Smol_2 each imported at 1,760 triangles, Spider_Smol_3 at 1,644. Keep all three. Preserve Butt, Spine, Head, eight eye controls, Jaw.L/R, Jaw_Fang.L/R, Web_Ball and the F/M/M2/B IK pairs. Keep eight legs.
- Paint a subtle scalloped snow cap over the abdomen, with two holly leaves and three red berries slightly forward of the top. Preserve leg readability from above. Limit gold to the last tenth of the foot. Put a dark V around the leading eyes. Leave the remaining six eyes as smaller dots. Use a painted orange triangular patch for the carrot if it competes with the jaws. Keep ice fangs short.
- Keep the front legs out of the web projectile's visual path. Test alternate slams, pounce, web shooting, dodge, death, small and giant forms. Inspect all UV seams, especially Spider_Smol_3 and its dedicated red mini-boss texture. Prefer the existing painted holly over extra geometry.

## 03 • Cockroach / Frost runner

**Read** — long, flat wing cases, two crooked feelers and a sawtooth frost edge. A player should distinguish it from the spider in silhouette.

- Assets/Blender/Cockroach_Enemy_NEW.blend and snow_roach.py. Verify the primary rig and wing pivots locally. Retain the original paired wing cases, moving wings, feelers and six legs. Keep the head lower than the arch of the shell. No spider-style round abdomen.
- Paint one narrow longitudinal split from shoulder to tail. Leave the ventral side warm dark brown. Vary the fringe between three long and several short icicle strokes per side. Use a single bright bevel at each tip and a darker blue base. First try diffuse and normal alone. Avoid alpha cards. Keep ice away from foot contact and the open-wing hinge.
- Tiny amber feeler caps should be painted into the last existing segment. Tilt the eye mask toward the center. Keep the mouth edge distinguishable against the dark Runner road. Test wall crawl, wing lift, face leap, miss, attached-to-face view from both eyes, slap-off and goo. No new camera motion or collision surfaces.

## 04 • Bee / Peppermint stinger

**Read** — two broad red stripes, bright V-shaped wings and a single icy point. The tail is the weapon.

- Assets/Blender/Bee_Enemy_NEW.blend and snow_bee.py. Preserve every wing section and root including the smaller wing sections even where the drawing reads as one pair. Retain all six tucked legs and the original flight skeleton. Verify the projectile socket and wing-loss behavior before editing.
- Center candy red bands around 35% and 70% of the visible abdomen length. Each should cover roughly 15% of its length. Match across UV seams. Separate head from abdomen with a brown collar. Keep the front orange patch short so players cannot confuse it with the rear stinger.
- Use two pale blue ice planes and a white edge on the existing sting. Retain the original reach. Apply pale ivory veins to the wings in the existing material without increasing transparency layers. Test hover against both snow and night, dive, projectile attack, wing loss, grounded attack, rare feint and boss high flight.

## Fast route in Blender

1. Use git status and trace the active Christmas swaps first. Inspect Assets/Prefabs/Enemies/Enemies_Smarter/{Spider,Cockroach,Bee}_Smarter.prefab plus their Normal and seasonal variants. They share SpiderBrain. Resolve actual mesh users, theme rows, LODs, rare tint and actions. Do not edit the base brain.
2. From the local project run the supplied read-only helper on each native source using the local Blender executable. Replace both absolute paths and give each report a fresh filename.

~~~text
blender -b -Y "Assets/Blender/Spider_Enemy_NEW.blend" --python-exit-code 1 -P "/full/path/Blender/inspect_429.py" -- "/full/path/Spider-before.json"
~~~

3. Compare before and after reports for rest matrices, weights, vertex groups, material slots, UV hashes, topology, action names and frame ranges. Texture-only passes should leave all mesh fields unchanged. The helper does not compare keyframes or perform a motion test. Keep the original rig files untouched. Verify the local reports for Bee and Cockroach first, as they were not imported here.
4. Review Exports/Xmas/tools/snow_bugs_blender/README.md, snow_common.py and the species scripts. Use a disposable worktree for the scripts so their relative paths still resolve. Unset SNOW_APPLY for preview. Run each script on its matching .blend. Review output alongside the concept and only then stage the desired texture changes. Do not run the older snow_bugs.py over these outputs. Preserve Green and red outputs. Check red_minibosses.py separately. Apply approved outputs with the established Christmas Setup > 3 Snow Bugs workflow on a backed-up Halloween baseline.
5. For the boss preview, use the existing Christmas palette swatches or dedicated new UV samples without changing shared colors. Respect the existing material slot count and builder. Do not apply object transforms to bind-space parts. Compare the merged asset in Unity and the original animated rig before touching the shared theme pack.
6. Prefer zero new triangles and materials on bugs. If silhouette changes are still necessary, test a small rigid attachment on a separate seasonal copy first. No new real-time lights, colliders, extra transparent particle layers or per-frame material clones. Test worst-case bug counts and both eyes.
7. Deliver before/after front, side, rear, three-quarter and overhead captures, one attack clip per family, changed paths, triangle and material deltas, Halloween → Christmas → Halloween comparison and rollback. Only mark actually completed tests passed. No publishing or pushing.
