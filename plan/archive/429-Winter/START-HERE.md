# 429 • The Winter That Wouldn’t End
## Claude Code • quick integration pass

Deliver four Christmas story images first. Reuse the existing frames, holiday swap system, enemy rigs and weapon prefabs. No new campaign states, currency, mandatory puzzles or map scene. Preserve concurrent edits. Review local instructions, working tree and game scene. Compare existing Christmas picture-pack work before adding another selector. Do not overwrite Halloween, Tangled, Sled Ride or previous Christmas pictures.

### 1 • Place the four clues

The route below follows Exports/Tests/PlayThroughBot_2026-12-17_0936.md. Those are observed landmarks in an older run with shortcuts, not a requirement to restore old gameplay. Verify local GAMESTAGES, active spawners, regular and shortened Adventure plus checkpoint entry in Assets/Scenes/2 Game Scene.unity. Use the actual activated room to choose art. The bot counts the tutorial as a room. Do not bind to its room numbers.

| Existing landmark | Existing kit under Assets/Prefabs/Bases | Christmas art and player discovery |
|---|---|---|
| Opening and Walk Tuttorial | Rooftop_Base_Kit | Use Reference/Opening.png for the palette and fairy gesture. Preserve actual opening timing and capture. |
| BRM_COME / MiniBR_MagicTable | Bedroom_Kit_Base, Mini | 01-Scarf. The Fairy once loved the snowman. Prefer the existing storage puzzle Picture_Hang_4_Broken. |
| 2.5 - BR / BR_Magic_Table | Bedroom_Kit_Base, Big | 02-Spring. He sees a spring drawing with his empty scarf. Assign to a reachable square picture near the bed. |
| 3 - LivingRoom / LR - Chaos | Livingroom_Kit_Base, Living | 03-Coal. The coal creates bugs. Use a visible square frame near the sitting area. |
| Scale LR / Jenga Tower | Livingroom_Kit_Base, Play | 04-Shadow. The toy castle reveals the world beneath it. Prefer Picture_Hang_8_Broken if present. Otherwise use a compatible wide intact frame. |
| Rooftop_ON / BOSS | Rooftop_Base_Kit and pumpkin_boss_Z | Return the scarf and violet coal to the visible boss. Let the pine tree resolve the green roots motif. Do not start or skip battles from art code. |

The map is a portrait illustration of the story, not a new walkable layout. Read clockwise from upper left. Keep the existing rooftop cross, Runner approach, gates and navigation. For a fast in-game map, use a fit-inside image in a portrait-compatible existing optional book or board with a Clover backing. Never stretch it into a square or replace an instruction board. If no suitable surface exists keep it as a reference until later.

### 2 • Prepare textures and wire the live owners

1. Extract outside the repo. The four upright PNG masters in Paintings are the only puzzle inputs. Keep Reference outside Assets. If the branch already has a seasonal converter, prefer that. Otherwise copy Editor/WinterPaintings429.cs into Assets/Editor/429Winter/ and run Tools > 429 Game > Christmas > Prepare story paintings in Edit Mode. Select Paintings. This uncompiled helper creates six texture files plus two candidate materials when templates exist. It refuses a nonempty output folder. It does not save scenes, wire prefabs or edit the public picture pool. Inspect imports and keep generated GUIDs. Do not regenerate by deleting live assets.
2. Inspect ChristmasThemeSetup.cs, ThemeHolidayJigsawMenu.cs, PuzzlePicturesMenu.cs, RandomPuzzlePicture.cs, PicturePuzzle.cs and PuzzlePicturePool.cs. The reviewed _4_Broken has WallHungProp and PicturePuzzle with no direct RandomPuzzlePicture. The intact _4 has a separate Lair portrait. Use the derived 01-Scarf.mat only on the holiday canvas slots of _4_Broken. Leave intact _4 unchanged.
3. The reviewed _8_Broken has RandomPuzzlePicture, turned enabled, keepOwnPainting off and a 1.7775 frame aspect. Its Awake calls Pick. Check the actual seasonal override and whether the component is enabled. Use ONE owner per spawn. For RandomPuzzlePicture.Show use upright 04-Shadow plus 04-Shadow_Turned (transpose). For a direct holiday material use the 04-Shadow.mat copy with 04-Shadow_CW (clockwise). The static holiday material and random path use different UV signs. Never stack conversions. Do not ship an unused variant through Resources.
4. Assign the chapter picture deterministically on the first eligible story frame for each relevant room. For later optional copies keep the holiday alternatives. Do not globally replace all copies of a prefab. Respect the current theme reset, re-enable, spawn and pooling hooks. Never call Show on every frame. Keep the same art for all loose pieces and solved state. Verify both sizes with the local piece counts, expected 3×3 and 7×4.
5. Intact Picture_Hang_1, _2, _3 and _8 in Assets/Prefabs/Items/Deco have WallHungProp, a body and a collider. Preserve those, the Health FSM, frame wood, backs and hooks. Confirm which instances spawn. The holiday setup handles _1–3 separately from broken frames. For shared atlases, copy only the painting UV island into a Christmas-only atlas copy. If a room variant has no compatible frame, reuse a supported intact frame at an existing wall anchor with its normal drop and cleanup. Never require solving a new puzzle. Preserve earlier event art as optional alternatives. No runtime file loading or global random-pool contamination.

### 3 • Paint over existing enemies and equipment

Reference/Enemies-and-Weapons.png is an art target, not a UV texture. Work only on seasonal renderer slots, texture copies and existing attachment points. Keep face art, current gameplay and holiday visibility rules. No mesh replacement required for the first pass.

| Prefab paths relative to Assets/Prefabs | Keep | Fast visual change |
|---|---|---|
| Enemies/pumpkin_boss_Z | PumpkinBossBrain, SnowArmChain, existing hit zones and animated stack | Red scarf, one violet coal button, gold trim on the existing holiday hat. Use the actual existing summon moment for a brief emission pulse. No extra spawn. |
| Enemies/Enemies_Smarter/Spider_Smarter and Spider_Normal | Rig, jaw, Web_Ball and existing snow material variants | Holly, dark joints and larger eye contrast. Keep Spider_Smol_3 on its own UV set. |
| Same folder, Cockroach_Smarter and Cockroach_Normal | Existing antennae and face leap | Dark hooked tips, blue-white icicle edge on existing shell. |
| Same folder, Bee_Smarter and Bee_Normal | WingBuzz, flight clips, sting | Emphasize paired red bands and cool ice point. |
| Weapon/Weapon_Wooden_Sword | Grip, attach, damage, broken part and two-hand logic | Paint green center with exposed wood edge and gold guard. Preserve distinction from Legendary sword. |
| Weapon/Weapon_Candy_Cane | Existing hook and break pieces, shop and drops | Add a green grip and small clover. Preserve red-white spiral. |
| Weapon/Hammer_Tool | Existing Tool_Hammer_Armature, TriggeredBoost and hit geometry | Gold head paint and green wrap. Do not reshape to match the illustrated claw. |
| Items/Pie_Knight_Shield_On_Hand | Existing hand equipment, one collider | Match the gold rim and three-leaf badge. Do not turn this into an independent pickup. |

The three normal bugs are variant prefabs. Resolve inherited renderers in Unity before touching shared sources. All three Smarter prefabs contain SpiderBrain. ThemeMiniBossMenu.cs gives red looks to seasonal giants and PumpkinButt bosses. Preserve these and rare, merged and custom face variants. For common materials used in unrelated modes, scope changes at the holiday instance. Skip new lights, dynamic shadows and new AI.

### 4 • Prove it works

- Capture all four room views at player height. Compare original and solved paintings, one loose piece, and frame backs. 01 Fairy left and mitten bottom right. 02 lamp left, coal bottom right. 03 armchair left. 04 Knight left and running bug right. Fix mirrored or rotated art at the relevant converter only.
- Check broken frame, wall drop, room exit, restart, checkpoint, Christmas → Halloween → Christmas, previous art selection and pooled re-entry. No purple coal or story pictures leaking into Halloween. Test weapon grips, throws, break pieces and boss hit registration. Check both eyes and profiler against baseline.
- Report changed paths, actual local prefab mapping, screenshots and remaining VR checks. Retain original GUIDs and backups. Roll back by reverting only this pass's bindings before removing unused generated assets. Do not publish or push.
