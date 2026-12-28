> Reference copy • [Open current project source](../../../../../Exports/Sparring/Levels_Plan_2026-12-07/3_scout_glove_look.md). If the files differ, use the current source.

# scout:look (workflow agent result, 2026-12-07, K: PC, read-only agent)

## manGloveParts

PREFAB: K:/Repository/429R/Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab (guid 135d5b581144f96439e34d6f109bbd09).
- Only two assets reference it, both through a `boxer:` field: Assets/Prefabs/Gates/Boxing_Gate.prefab and Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab. Neither holds a nested instance or overrides, so a change to the prefab reaches every spawn.
- Hierarchy: Pumpkin_Man (root: kinematic Rigidbody with no gravity, plus PumpkinBoxer) has the children Body (pumpkin stack, shoulders, faces), Glove_L and Glove_R. The gloves sit directly under the root, not under Body.
- Glove_L: local position (-0.46661606, 0.58708215, 0.05) = (restGuard.x * side, headMiddle + rest.y, rest.z). Rotation identity, scale 1. Glove_R mirrors it at x +0.46661606.
- Under each glove:
  - Jiggle (identity). Jiggle component: jiggleWhenHurt 0, squash 0.28, tilt 10, wobblesPerSecond 4.5, settleTime 0.9.
  - Model, under Jiggle. Local position (0.0000000119, -0.02462393, -0.001720208) = -(pumpkin bounds centre) * 0.4. Rotation identity, scale 0.4. Components:
    - MeshFilter: pumpkin_1.fbx mesh (fileID -3142249438952282574, guid 26d7a1a2022b56f45a214027efdbac96). 378 verts, 752 tris, 0.618 x 0.506 x 0.605 m.
    - MeshRenderer: Pumpkin_Man_Glove_Mat (guid cf0d54997ccc6a24a8425316f6b965f3).
    - Convex MeshCollider: pumpkin_1_collider.fbx (fileID 8123152304386583329, guid fc7a67e7c0996e74398d85c0bf7ed236).
  - Every object is on the Default layer.
- So each glove is a whole pumpkin at 0.4 size, about 0.247 x 0.202 x 0.242 m.

Glove material: K:/Repository/429R/Assets/Materials/Sparring/Pumpkin_Man_Glove_Mat.mat
- URP Lit. Keywords _EMISSION, _METALLICSPECGLOSSMAP, _NORMALMAP.
- Textures: the bedroom atlas (Bedroom_Furniture_Set1 AlbedoTransparency, 2048), the atlas normal map and a metallic map.
- _BaseColor (1, 0.9667, 0.7972). _EmissionColor (0.004, 0.002, 0), near black, no emission map. Smoothness 0.
- The ring ropes use the same material: BoxingGateMenu.cs line 50, RopeMatPath.

HOW THE GLOVES ARE BUILT: K:/Repository/429R/Assets/Scripts/Bonus/Editor/SparringSetupMenu.cs, menu Tools/429 Game/Bonus/Set Up Pumpkin Sparring (line 99).
- MakeMan (line 498) opens the prefab with LoadPrefabContents, DESTROYS EVERY CHILD (line 513) and rebuilds them all. The root and its PumpkinBoxer (with its tuned numbers) are kept.
- Glove size (lines 576-577): gloveR = roundness * GloveSize. roundness = max(pumpkin bounds extents x, z) = 0.309017; GloveSize = 0.4; so gloveR = 0.1236 m.
- Glove loop (lines 619-628):
  - Child(root, "Glove_L"/"Glove_R", (rest.x*side, headMiddle+rest.y, rest.z))
  - then Child "Jiggle", with SetJiggle(GloveJiggle (0.28, 10))
  - then Model(jiggle, pumpkin, gloveMat, shape, 0.4, 0, up) (lines 683-697: MeshFilter, MeshRenderer, convex MeshCollider)
  - then model.localPosition = -pb.center * 0.4.
- GloveMaterial() (lines 191-206) makes Pumpkin_Man_Glove_Mat once: new Material(pumpkin), _EmissionMap null, _EmissionColor (0.004, 0.002, 0, 1). On every run it calls EnableKeyword("_EMISSION") and sets RealtimeEmissive.
- The prefab is saved at line 664.
- Guard spots stored in the prefab: highGuard (0.3306, -0.04, 0.13), restGuard (0.4666, -0.47, 0.05), openGuard (0.5531, -0.47, 0), lowGuard (0.17, -0.3481, 0.2859).

WHERE K:/Repository/429R/Assets/Scripts/Bonus/PumpkinBoxer.cs DEPENDS ON THE GLOVES
1. Glove class (lines 488-506) fields:
   - t, side (-1 for L, +1 for R), mat, skin (default white), jiggle
   - pos/vel/lastPos; spin/spinVel (the world-space knock turn)
   - free (flown by its own punch), glow, size (1), restScale
   - blockUntil/blockLocal
2. Awake (lines 879-897):
   - unit = lossyScale.x
   - gloveRadius = Radius(leftGlove, 0.12*unit) / unit
   - MakeGlove(leftGlove, -1) and MakeGlove(rightGlove, +1)
   - Map(leftGlove/rightGlove, Part.Glove, glove)
   - Hard's chin guard: closedAt = (gloveRadius*0.92, -0.1, headRadius + gloveRadius*0.25).
3. Radius (lines 2803-2808) takes the first Renderer in the children (including inactive ones) and returns max(bounds.extents.x, bounds.extents.z).
   - This is the WORLD axis-aligned box at Awake, while the glove is still at identity: both spawners use Quaternion.identity (BoxingGate.cs line 399, SparringRound.cs line 231).
   - Today it gives 0.1236. It depends on orientation: a turned Model makes it bigger.
4. gloveRadius is used for:
   - the closed-guard spacing (line 897)
   - the KnockGlove lever (line 1490) and the head-proximity test (headRadius+gloveRadius)*scale + 0.12 (line 1495)
   - the block spot, face + way*(headRadius + gloveRadius*0.85)*scale (line 1562)
   - where a punch stops: short1 = gloveRadius*scale*g.size + (guarded ? 0.3 : 0.04) (lines 1913, 1931)
   - the Resolve and catch points (lines 1953, 1968)
   So the code treats each glove as a BALL of radius gloveRadius around g.pos.
5. MakeGlove (lines 2575-2587):
   - restScale = t.localScale; jiggle = the first Jiggle in the children.
   - g.mat = look.material: a per-glove INSTANCE of the first active Renderer's material.
   - It sets emission to black and reads skin from _BaseColor.
   - OnDestroy (lines 923-928) destroys g.mat.
6. Show (lines 2709-2720) runs every LateUpdate (skipped in Mode.Down) and while Build flies the gloves in.
   - Position = g.pos.
   - Rotation = AngleAxis(g.spin) * LookRotation(eyes - pos, up) * Euler(45, 0, 0). The code comment says the stem "points half up, half at the player, like a knuckle".
   - So local +Y (the pumpkin stem) points half up and half at the eyes, and local +Z points half at the eyes and half down.
   - localScale = restScale * g.size. A haymaker lerps size to haymakerGloveSize 1.45 with jitter (line 1880), then fades back. Then Tint runs.
7. Tint (lines 2723-2731):
   - colour = glowColour if set at runtime (only the Super Man, purple (0.7, 0.12, 1)), otherwise style.glow: Easy (1, 0.42, 0.02), Hard (1, 0.16, 0), Devil (1, 0.02, 0).
   - _EmissionColor = colour * max(g.glow, winded ? 0 : glowAtRest 0.12) * glowStrength 1.1.
   - _BaseColor = skin * (1 - glowHidesSkin 0.8 * glow).
   - Glow values: k^2 during the wind-up (x1.5 on a haymaker, line 1882); 1 on the throw (line 1939); fades at 8/s (line 1101); 0 on a knockdown (line 2360).
   - This needs the _EMISSION keyword on the material.
8. Map (lines 2782-2787) runs at Awake and records EVERY Collider under the glove (GetComponentsInChildren<Collider>(true)) as PartInfo{Part.Glove, jiggle, glove}.
   - Fist.Landed reports Hit = collision.collider, and the hit is looked up here. A glove hit counts as a blocked punch.
   - Colliders added after Awake are not mapped.
9. Down (lines 2366-2381) adds a Rigidbody to bottom, middle, both shoulders, head, leftGlove and rightGlove: mass 5, linearDamping 1.2, angularDamping 2.5, Interpolate, ContinuousSpeculative, plus a random pop.
   - After downSeconds, one of two things happens:
     - On the final knockdown the parts burst one by one: Destroy(rb), Puff at Middle(t) (the renderer bounds centre), SetActive(false) (lines 2391-2402).
     - Otherwise the rigidbodies are destroyed and the parts hop back. Each glove resets g.pos = g.lastPos = g.t.position (line 2478), and the next Show snaps its rotation.
10. Leave (lines 2512-2513) deactivates the gloves one by one.
   - BoxingGate.cs line 690 and SparringRound.cs line 177 hide every renderer with forceRenderingOff, which works for any renderer.
11. Gate settings that affect the look:
   - SizeTimes: the Super Man is 1.15x.
   - GlowColour.
   - HotHands.cs line 203 does nothing while PumpkinBoxer.Running != null.
   No other code, menu or crowd script points at the glove Model object.

## playerGloveAssets

MESH: K:/Repository/429R/Assets/Models/Gloves/Gloves.fbx (guid 7c2d73886326f514090d047aa8ef918b)
- Binary FBX 7400: Y up, Z front, metres.
- Import settings: isReadable 0, materialImportMode 0 (no materials imported), bakeAxisConversion 0.
- Two meshes, each with one material slot "Glove_Boxing" and one UV set "UVMap":
  - "Glove_L", mesh fileID -5692142992305888907
  - "Glove_R", mesh fileID -7538175878941148568
  - Each is 689 verts, 723 polys = 1,374 tris (pumpkin_1 is 752).
- Unity-space bounds (FBX x negated):

  | Mesh | min | max | size | bbox centre |
  |---|---|---|---|---|
  | Glove_L | (-0.0772, -0.1058, -0.1359) | (0.0708, 0.0700, 0.0525) | (0.14797, 0.17577, 0.18850) | (-0.0032, -0.0179, -0.0417) |
  | Glove_R | x mirrored | x mirrored | same | (+0.0032, -0.0179, -0.0417) |

- Axes:
  - +Z is the knuckle face (z max 0.0525); -Z is the cuff opening.
  - +Y is the thumb (the top 15% of verts average y 0.059, z -0.034).
  - The BACK OF THE HAND is +X on Glove_R and -X on Glove_L; the palm is the opposite side.
  - The mesh origin is 5.25 cm behind the knuckle face. The bbox centre is 9.4 cm behind it.

PREFABS: K:/Repository/429R/Assets/Prefabs/Player/Gloves/
- Glove_Boxing_L.prefab (guid 7bf0b7166396b23499cebb1ba83e0bce) and Glove_Boxing_R.prefab (guid 162ef733e7fe6494caf6bc8cf2c5bc34) are identical apart from the mesh.
- Hierarchy: root (scale 1.2) > Model (identity) > Glove (identity; MeshFilter Glove_L/Glove_R; MeshRenderer with Glove_Boxing.mat).
- The root also has a child "Punch Shape": CapsuleCollider radius 0.078, height 0.156, direction Z, centre (0, -0.028, -0.02). In world size that is r 0.0936, h 0.187.
- World glove size at scale 1.2: 0.178 x 0.211 x 0.226 m.

How Fist.cs uses them (K:/Repository/429R/Assets/Scripts/Combat/Fist.cs, MakeGlove at line 1267):
- It instantiates the kind's prefab under the controller.
- GloveThumb falls back to +Y because the mesh is not readable.
- The glove's colliders are copied onto the fist ball as "Glove Shape" and the originals are destroyed.
- TurnGlove: gloveLocalTurn = Inverse(rotation) * LookRotation(punch, thumb) * Inverse(LookRotation(forward, gloveThumb)) * Euler(gloveTurn). So glove +Z = wrist to knuckles and +Y = thumb.
- In the Glove Kinds asset, kind id "Boxing" (the player's Red Gloves) uses these prefabs, colour (0.8, 0.08, 0.06).

MATERIAL: K:/Repository/429R/Assets/Data/Gloves/Glove_Boxing.mat (guid e552a1314d44a5440849259a9e483484)
- URP Lit (shader 933532a4fcc9baf4fa0491de14d08ed7), with NO keywords.
- _BaseMap/_MainTex = Glove_Boxing.png. _BaseColor white.
- _EmissionColor black, and no _EMISSION keyword.
- Smoothness 0.55, Metallic 0. No normal map, no metallic map.

TEXTURE: K:/Repository/429R/Assets/M_Textures/Gloves/Glove_Boxing.png (guid 195d9df06d675f84198ee67f26aac4c5)
- 1024 x 1024 RGB.
- Import: sRGB, mipmaps, isReadable 0, Default platform max size 1024. The Standalone, Android and WebGL entries say 2048 but are not overridden. Normal compression.
- Glove_Throwing.png and Glove_Soldier.png use the same layout and also carry the symbol. They are repaints, not hue shifts.

ANTI-PUMPKIN SYMBOL (I looked at the PNG with Read):
- Pixel box x 403..599, y 735..978 (origin top-left), centre (501, 856.5), 37,596 px.
- Made of an orange ring (249,157,64) with a slash over a pumpkin, a dark outline (58,13,24) and purple (105,26,52).
- UV range: u 0.394..0.585, v 0.045..0.282.
- On the mesh it covers 26 faces centred at (±0.0697, -0.0298, -0.0115), facing +X on R and -X on L. That is the middle of the back-of-hand panel (island x 335..640, y 665..1024).

UV ISLANDS (pixel x, y; the same on L and R):

| Island (pixels) | Place on the glove |
|---|---|
| laces band (0-190, 90-330) | +X side of the cuff |
| disc A (190-300, 125-330) | top of the thumb (+Y) |
| band (330-530, 95-310) | -X side of the cuff |
| ring (600-830, 120-380) | cuff rim (-Z) |
| dark strips and an ellipse, top right and bottom right | inside of the cuff |
| band at right top / right middle | cuff -Y / cuff +Y |
| C shape, middle left | top (+Y) |
| panel, centre (340-610, 310-665) | bottom (-Y) |
| disc B (600-870, 380-665) | KNUCKLE FACE (+Z), plain |
| panel, bottom left (0-340, 665-1024) | palm side, with a gold fist icon at x 202..289, y 771..844 |
| panel, bottom centre (335-640, 665-1024) | back of the hand, with the symbol |
| C shape, bottom | back of the fist (-Z) |

COLOURS:
- red body (205,69,75), shade (180,52,68)
- unused background (128,31,55)
- inside of the cuff (29,11,21) and (62,22,44)
- trims (194,78,57), hue ~9; rim (156,52,47)
- cream stitches (238,162,116), hue ~23
- orange-gold laces (244,165,86), hue 30
- gold fist icon (225,175,75), hue 40

## swapPlan

GOAL
- Both of the man's hands become the player's boxing glove meshes: his left hand gets Glove_L, his right hand gets Glove_R.
- Orange, with no symbol, the same hit size, and emission on for the tell glow.
- Built by a re-runnable menu. None of the user's files is overwritten.

FILES
1. NEW: K:/Repository/429R/Exports/Sparring/make_glove_texture.py
   - A copy of the checked script at C:/Users/Admin/AppData/Local/Temp/claude/s/716804502928/scratchpad/design/make_glove_texture.py. It goes next to make_faces.py.
   - It refuses to write over its source, needs a 1024x1024 image, and stops if the symbol fill grows past 60,000 px.
2. NEW: K:/Repository/429R/Assets/M_Textures/Gloves/Glove_Pumpkin_Man.png, made with:
   ```
   cd K:/Repository/429R && C:/Users/Admin/AppData/Local/Programs/Python/Python314/python -I Exports/Sparring/make_glove_texture.py Assets/M_Textures/Gloves/Glove_Boxing.png Assets/M_Textures/Gloves/Glove_Pumpkin_Man.png 27 < /dev/null
   ```
   - The same output, already checked, is at C:/Users/Admin/AppData/Local/Temp/claude/s/716804502928/scratchpad/design/Glove_Pumpkin_Man.png.
   - The default import is fine. Optionally set max size 1024 to match the source.
3. NEW: K:/Repository/429R/Assets/Materials/Sparring/Pumpkin_Man_Boxing_Glove_Mat.mat. The menu makes it once and keeps it afterwards, so it can be tuned.
4. EDIT: K:/Repository/429R/Assets/Scripts/Bonus/Editor/SparringSetupMenu.cs. Add a BoxingGlove() helper used by MakeMan's glove loop and by a new glove-only menu.
5. EDIT: K:/Repository/429R/Assets/Scripts/Bonus/PumpkinBoxer.cs. The Show() glove turn plus a new Glove.aim field.

Do NOT change any of these:
- Pumpkin_Man_Glove_Mat.mat (the ropes use it)
- Glove_Boxing.png and Glove_Boxing.mat
- the player's glove prefabs
- Gloves.fbx

TEXTURE STEPS (PIL + numpy on 1024x1024; x runs right, y runs down from the top left)
a) Find the symbol.
   - red = R>140 & G<95 & 45<B<100 & R-G>95.
   - Flood-fill the NON-red pixels from (x 501, y 856), 4-neighbour. That gives the symbol: x 403..599, y 735..978, 37,596 px.
   - mask = that fill grown 5 px (MaxFilter 11), then feathered (GaussianBlur 1.5).
b) Fill it with a Coons patch over the box x 392..610, y 724..989.
   - Each side's colour comes from the 4 px strip just outside the box: top y 721..724, bottom y 989..992, left x 389..392, right x 610..613.
   - Each strip is averaged across its 4 px, then box-smoothed over 15 px along its length.
   - patch = (1-v)T + vB + (1-u)L + uR - bilinear(corners).
   - out = img*(1-mask) + patch*mask.
   - The panel's left-to-right shading carries on under it. I checked it with a contrast stretch and found no seam.
c) Turn red into orange, in HSV.
   - rel = hue wrapped to -180..180.
   - weight = clip((19-rel)/4) * (rel>=-60) * clip((sat-0.2)/0.1). Only the red family changes; the stitches (hue 23), the laces (hue 30), the gold fist (hue 40) and greys stay as they are.
   - New hue = 27 + 0.3*(rel+3). sat = min(sat*1.3, 0.95). val = min(val*1.15, 1).
   - Trims (0<rel<=15 and sat>0.55: the cuff edges and rim) get val *= 1 - 0.45*clip(rel/3), a leather brown.
   - The result is blended in by weight. The body (205,69,75) becomes (235,124,32).
   - Hue choice:
     - 24 looks like pumpkin and blends with his skin (hue ~22).
     - 27 is my pick.
     - 30 is tangerine (246,144,42) and stands out more.
     - 17 or less looks red, like the player's gloves.
   - The gold fist on the palm stays. For a fully plain glove, run the same Coons step over x 202..289, y 771..844.

MENU: Tools/429 Game/Bonus/Pumpkin Man Boxing Gloves (disabled while playing or compiling)
1. Sources:
   - meshL and meshR = the MeshFilter.sharedMesh in Assets/Prefabs/Player/Gloves/Glove_Boxing_L.prefab and _R.prefab, which are Gloves.fbx "Glove_L" and "Glove_R".
   - baseMat = Assets/Data/Gloves/Glove_Boxing.mat.
   - tex = Assets/M_Textures/Gloves/Glove_Pumpkin_Man.png.
   - The pumpkin mesh from PumpkinPath, loaded the way Set Up does it (lines 103-106).
   - If anything is missing: LogError and change nothing.
2. Material, made only if missing:
   - mat = new Material(baseMat) { name = "Pumpkin_Man_Boxing_Glove_Mat" }
   - _BaseMap = tex, _MainTex = tex, _BaseColor = white
   - _EmissionMap = null, _EmissionColor = (0.004, 0.002, 0, 1)
   - then CreateAsset.
   - On every run: EnableKeyword("_EMISSION"), globalIlluminationFlags = RealtimeEmissive, SetDirty.
   - Smoothness 0.55 and metallic 0 carry over from baseMat, so the gloves look like glossy leather next to the matte pumpkins.
3. Open and rebuild:
   - root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab").
   - gloveR = max(pumpkin.bounds.extents.x, .z) * GloveSize = 0.309017 * 0.4 = 0.1236068. This is the same size as today.
   - For each of (Glove_L, meshL) and (Glove_R, meshR):
     - jiggle = root.transform.Find(name + "/Jiggle"). If it is missing, log an error and do not save.
     - DestroyImmediate the child named "Model".
     - Call BoxingGlove(jiggle, mesh, mat, gloveR).
4. BoxingGlove(jiggle, mesh, mat, gloveR):
   - b = mesh.bounds; s = 2*gloveR / b.size.z = 0.2472 / 0.1885 = 1.3115.
   - t = Child(jiggle, "Model", 0), with localRotation identity and localScale s.
   - localPosition = -b.center * s: L (0.0042, 0.0235, 0.0547), R (-0.0042, 0.0235, 0.0547). The glove's middle then sits on the glove point, as the pumpkin did.
   - MeshFilter = mesh. MeshRenderer.sharedMaterial = mat.
   - SphereCollider: center = b.center, radius = b.extents.z = 0.09425 local = 0.1236 m world.
   - At man scale 1 the glove is 0.194 x 0.231 x 0.247 m (the player's is 0.178 x 0.211 x 0.226).
   - Radius() at Awake = max(0.097, 0.1236) = 0.1236, so gloveRadius does not change. The sphere is exactly the ball of gloveRadius the code already assumes.
   - An alternative hit shape that follows the glove: a CapsuleCollider along Z, center b.center, height b.size.z, radius 0.081 local (0.106 m).
5. SaveAsPrefabAsset, then UnloadPrefabContents in a finally block. Log one line. Do not call Hook(), make no scene change, and do not save the scene.
6. In MakeMan's glove loop (lines 619-628), replace Model(...) and the localPosition line with BoxingGlove(jiggle, k == 0 ? meshL : meshR, boxingMat, gloveR).
   - That way a rerun of Set Up Pumpkin Sparring keeps the boxing gloves.
   - Keep GloveMaterial(), because the ropes use it.

ROTATION
Show() puts Euler(45,0,0) after the look at the eyes, a turn made for a pumpkin stem. On an unturned glove that would aim the knuckles 45 degrees below the eyes and point the cuff up and back.

- To have the knuckles face the player exactly at all times:
  - Model localRotation = Quaternion.Euler(-45f, 0f, 0f). This cancels the 45, so the knuckles (+Z) point straight at the eyes and the thumb (+Y) points up.
  - localPosition becomes -(Quaternion.Euler(-45,0,0) * b.center) * s.
  - Two costs:
    - Radius() then reads 0.707*(0.1236+0.1153) = 0.1689, which is 37% more. Punches stop 4.5 cm further short (6.6 cm on a haymaker), Hard's chin guard opens about 8 cm and blocks sit about 4 cm further out, unless Radius reads the sphere instead.
    - From the player's eye, a glove pointed straight at you shows only the round knuckle disc, so it looks like a ball.

- RECOMMENDED: keep the Model unturned and change Show() line 2717 to:
  ```
  var guard = g.side < 0f ? GuardTurnL : GuardTurnR;
  g.t.rotation = AngleAxis(g.spin) * Quaternion.LookRotation(at.normalized, Vector3.up) * Quaternion.Slerp(guard, Quaternion.identity, g.aim);
  ```
  - Add `static readonly Quaternion GuardTurnL = Quaternion.LookRotation(new Vector3(0f, 0.866f, 0.5f), Vector3.left)`, and GuardTurnR the same with Vector3.right. A 45-degree variant uses (0, 0.7071, 0.7071).
  - Add `public float aim;` to the Glove class.
  - In LateUpdate, before Show(g): `g.aim = Mathf.MoveTowards(g.aim, g.free ? 1f : 0f, dt * 6f);`
  - In guard, the knuckles point 60 degrees up, the thumbs point out, and the player sees the plain back of the hand (where the player's glove has its symbol), with the cuff and laces below. That is a real peek-a-boo guard.
  - On every wind-up and throw (g.free), the knuckle face turns onto the player within 1/6 s. So the knuckles face the player whenever it matters, and the turn is an extra tell.
  - Optional palm-down cross: use Quaternion.LookRotation(Vector3.forward, new Vector3(-g.side, 0f, 0f)) instead of identity.
  - No allocations. Update the comment about the stem.

ORDER
1. Finish the behaviour changes in PumpkinBoxer.cs and compile.
2. Run the Python command and let Unity import the PNG (Editor focused).
3. Compile the menu and the Show() change.
4. Run the menu outside Play mode.
5. Check in Prefab Mode: Glove_L/R > Jiggle > Model should have the Glove_L/Glove_R mesh, Pumpkin_Man_Boxing_Glove_Mat, and a SphereCollider of 0.09425.
6. Check in a gate fight: the back of the hand shows in guard, the knuckles turn on wind-ups, and the glow shows on each level.

## risks

- The prefab save will freeze the current Style values. The committed Pumpkin_Man.prefab has an old PumpkinBoxer block: it has no easy/hard/devil, glowAtRest, glowHidesSkin, swingTravel or swingShieldCost keys, so the code defaults are what plays today. The first SaveAsPrefabAsset (from the glove menu or from Set Up Pumpkin Sparring) writes the defaults compiled at that moment into the prefab. Any later edit to those field initializers then does nothing, without warning. Finish and compile the Easy/Hard/Expert behaviour changes first and run the glove menu last, or set the Style values through SerializedObject in a menu.
- Set Up Pumpkin Sparring destroys and rebuilds every child of the man on each run (SparringSetupMenu.cs line 513) and builds pumpkin gloves (lines 619-628). If only a separate glove menu is added, any rerun of Set Up Pumpkin Sparring puts the pumpkin gloves back. MakeMan's glove loop must call the same BoxingGlove() helper.
- Pumpkin_Man_Glove_Mat.mat is also the ring ropes' material (BoxingGateMenu.cs line 50, RopeMatPath). Retexturing, editing or deleting it changes or breaks the ropes. The gloves need their own new material, Pumpkin_Man_Boxing_Glove_Mat.
- Glove_Boxing.mat has no keywords and black emission. A plain copy would hide the tell glow, because SetColor on _EmissionColor does nothing in URP Lit without _EMISSION. URP's material inspector also turns _EMISSION off when the emission colour is exactly black. Use the near-black (0.004, 0.002, 0, 1), and call EnableKeyword("_EMISSION") on every run, as GloveMaterial() does.
- Radius() reads the world axis-aligned box of the first renderer at Awake and takes max(extents x, z). It stays 0.1236 only if the Model is unturned and the man spawns at yaw 0, which both spawners currently do (Quaternion.identity). Turning the Model (for example Euler(-45,0,0)) raises gloveRadius to 0.1689: punches stop 4.5 to 6.6 cm short, the chin guard opens about 8 cm and blocks sit about 4 cm further out. A man spawned at 45 degrees yaw would read 0.156.
- If only the menu runs and Show() is not changed, the 45-degree pumpkin-stem tilt points the glove's knuckles 45 degrees below the player's eyes and the cuff up and back. It looks like a fist dropping a punch, not a guard. The Show() turn (guard plus aim) is part of the swap.
- L/R pairing: the man's Glove_L (side -1) is HIS left hand and must get the left mesh, Glove_L. From the player's view it appears on the right. Swapping the meshes would point the thumbs inward and show the palms, with the gold fist icon, to the player in guard.
- The FBX X-flip assumption is not checked in Unity: my mesh numbers are in Unity space with FBX x negated. The menu takes s and the offset from mesh.bounds at run time, so the sizes stay correct either way. Only which side faces the player depends on it. Check once: in guard the plain back of the hand should face the player. If the palm with the gold fist shows, the L and R meshes are swapped.
- Do not reuse the player's Glove_Boxing_L/R prefabs as the man's glove objects. They carry the root scale 1.2 and a 'Punch Shape' capsule that Map() would record as a glove part. Take only their mesh and material.
- MakeGlove (material instance), Radius and Middle all use the FIRST renderer under Glove_L/R. Adding any other renderer under a glove (a glow sprite, particles or decal) would quietly take over the glow, the radius and the puff point.
- Gloves.fbx is not readable. mesh.bounds works in the Editor. A MeshCollider on the glove mesh would need build-time cooking, and the Jiggle squashes non-uniformly. The SphereCollider avoids both. The sphere rolls a little further than the pumpkin hull did when Down gives the glove a Rigidbody (angular damping 2.5, flat ring floor), so the risk is low. In guard the visible glove sticks out of the sphere by about 3 cm at the knuckle and cuff ends, so a grazing punch there goes through to whatever is behind.
- Colour: hue 27 (235,124,32) is close to the man's pumpkin skin (hue ~22, about (209,101,36)). The dark trims and smoothness 0.55 separate them, but in dim light they may blend. Hue 30 stands out more.
- Easy's tell glow (1, 0.42, 0.02) is the same hue family as an orange glove, as it already was with the pumpkin glove. Easy's tell reads by brightness (the base darkens to 20% while glowing) more than by colour. Hard (1, 0.16, 0) and Devil (1, 0.02, 0) look redder; the Super Man's purple reads best.
- The knuckle turn (g.aim) happens on every real punch but not on feints, because feints never set g.free. That suits Easy and Hard, but it lets a sharp player spot Expert's feints. The behaviour worker may want Devil feints to turn the knuckles too, or Devil to turn faster.
- Jiggle squashes along its local Y, which is the glove's thumb axis and points sideways in guard. A hit flattens the glove side to side, not along the punch. If that looks wrong, lower GloveJiggle.x from 0.28.
- The derived texture does not follow later repaints of Glove_Boxing.png. Rerun the script after a repaint; it stops if the symbol fill leaks, which signals a changed texture. Move SYMBOL_SEED if the symbol moves.
- Nothing here was run in Unity (read-only job). It needs an Editor check in Prefab Mode and in a gate fight, and later a headset check. Never edit .cs during Play mode, and never save the scene.
- Cost: the pair goes from 1,504 tris to 2,748 tris (1,374 per glove against pumpkin_1's 752), plus one 1024 texture and one material. That is negligible on Quest.
- Red Gloves in gate 2 (for the behaviour worker): kind id 'Boxing' (the Glove_Boxing_L/R prefabs, colour (0.8, 0.08, 0.06)) is the player's red gloves. BoxingGate.cs and SparringRound.cs make no Gloves calls today. Gloves.PickUp(Gloves.Find("Boxing")) returns early if that kind is already worn. Hot Hands stays off while the man runs (HotHands.cs line 203).

## otherLookNotes

- His gloves today are whole pumpkins: the same pumpkin_1 mesh and bedroom atlas as his body, at 0.4 size, with a cream _BaseColor (1, 0.967, 0.797). So the hands read as two more small pumpkins, not gloves, and Show() tilts their stems half at the player. Both hands use the same mesh. The boxing gloves give him a real left and a real right hand for the first time.
- The ring ropes use Pumpkin_Man_Glove_Mat, the bedroom atlas with a cream tint. A separate rope material would make them easier to restyle later; this job does not need it.
- The prefab's PumpkinBoxer data is from an old version of the script. It still holds blockChance, slipChance, counterChance, windUp, gap, longestCombo, comboChance, hooksFrom, moveSpeed, bounce, feintEvery, tauntEvery, knockdownAt and glowColour (1, 0.42, 0.08). The current code ignores all of them; glowColour is now a private runtime field (line 628) set only through GlowColour. The next save will drop these keys.
- Easy, Hard and Expert share one prefab and look the same. The only per-level look is the glow colour: Easy orange (1, 0.42, 0.02), Hard (1, 0.16, 0), Devil/Expert red (1, 0.02, 0), plus the Super Man's 1.15 size and purple (0.7, 0.12, 1) glow. glowStrength is 1.1, and the rest glow of 0.12 keeps the gloves faintly lit except when winded. Expert is the 'devil' Style in code (D1..D3 in BoxingGate's menByPick).
- A cheap way to give the levels their own look with no new assets: each glove has its own material copy (g.mat), and Tint multiplies the texture by g.skin every frame. A per-level g.skin (for example a darker skin for Expert) would make him look meaner. Hard's broken block health could darken or flash that one glove the same way.
- His gloves float with no arms, next to the shoulder pumpkins. On hooks and uppercuts the player will see the glove's cuff opening from below. The inside of the cuff is dark (recoloured to a dark brown-red), so it reads as a shadow.
- Sizes on screen: his glove is 0.247 m long, against the player's 0.226 (9% bigger, which fits his bigger body). The Super Man's is 0.284 and a haymaker's is 0.358. In Hard's chin guard the two gloves just touch (centres 0.227 m apart, each 0.231 wide across the thumb axis). In guard each glove stands about 0.31 m tall against the pumpkin's 0.2 to 0.25, so the chin guard hides about 5 cm more of the lower face.
- The new gloves will be glossier (smoothness 0.55, no normal map) than his matte pumpkins (smoothness 0, atlas normal map). That contrast helps the gloves read as leather.
- The prefab has the faces Face_Fight, Face_Taunt, Face_Dizzy, Face_Scared, Face_Tired and Face_Crazy, so Expert's taunts can already show Face_Taunt.
- Red vs orange reads well: in gate 2 the player wears the red 'Boxing' gloves (0.8, 0.08, 0.06) and the man wears orange (235,124,32). Hot Hands is off during the fight, so the player's gloves never turn red-hot and get confused with his.
- In the texture, the palm side keeps a small gold fist icon (x 202..289, y 771..844). It is not the anti-pumpkin symbol. In guard the palms face the man, so it is rarely seen; the same patch step can remove it.

