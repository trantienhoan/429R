using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Combat;
using Game.Rooms;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.EditorTools
{
    /// <summary>
    /// The castle doors (plan/art/Doors/README.md, 2026-12-26): the six room doors and their frames wear the new model, crack
    /// as they are hit, answer a gentle knock and break into matching pieces, and the four skull-and-candle doors of
    /// Door_1-4_Set match them. Tools > 429 Game > Art > Castle Doors > Put Them In: the doors themselves (their colliders,
    /// bodies, FSMs, health, wobble, secret rooms, coins, fall edges) are untouched. Each door's old mesh is switched off
    /// and a "Castle_Look" child shows instead; the doorway's wall stops drawing its wooden trim and a "Castle_Frame" child
    /// shows; the door breaks into a variant of its old pieces with new meshes. What was there is written down in
    /// Tools/Art/Castle_Doors/old_looks.json, and Back To The Old Doors puts it back. Safe to run again: it finds its own
    /// children and changes nothing twice. The Build ... Kit Room menus call Dress at their end, so a rebuilt room keeps
    /// the castle doors.
    /// The model: Tools/Art/Castle_Doors (Blender, build.sh).
    /// </summary>
    public static class CastleDoorMenu
    {
        private const string Menu = "Tools/429 Game/Art/Castle Doors/";
        private const string ModelPath = "Assets/Models/Castle_Doors/Castle_Doors.fbx", SkullMeshPath = "Assets/Models/Castle_Doors/Castle_Skull_Door.asset";
        private const string Textures = "Assets/M_Textures/Castle_Doors/", MaterialPath = "Assets/Materials/Castle_Doors/Castle_Door_Mat.mat";
        private const string RecordPath = "Tools/Art/Castle_Doors/old_looks.json", SettingsPath = "Assets/Resources/" + CastleDoorSettings.ResourceName + ".asset";
        private const string BedroomKit = "Assets/Prefabs/Bases/Bedroom_Kit_Base.prefab", LivingKit = "Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab";
        private const string Broken = "Assets/Prefabs/Items/Broken_Stuffs/", SkullSet = "Assets/Prefabs/Player/Door_1-4_Set.prefab";
        private const string Chained = Broken + "Bedroom_Door_Break_Drop.prefab", Unchained = Broken + "Bedroom_Door_Break_Drop_No_Chain.prefab";
        private const string LookName = "Castle_Look", FrameName = "Castle_Frame", StandName = "Castle_Stand";

        /// <summary>One door: where it is, which look it wears, and where that stands in its doorway (metres).</summary>
        private class Spec
        {
            public string room, door, set, frame = "Frame";
            public CastleDoor.Kind kind;
            // The middle of the leaf and of the frame, the planks' front and the frame's front, in the doorway's space.
            public float leafX = -1.5f, frameX = -1.5f, front, frameFront;
            // The pieces it broke into before (the Shortcut_Door's had a chain it never wore).
            public string oldDrop = Chained;
        }

        // The Secret_Door keeps the user's own place (2026-11-24): 5.1 mm from the latch-side jamb.
        private static readonly Spec[] Doors =
        {
            new() { room = BedroomKit, door = "Secret_Door", set = "Mini", kind = CastleDoor.Kind.Lucky, front = 0.055f, frameFront = 0.098f, leafX = -1.4934f, oldDrop = Unchained },
            new() { room = BedroomKit, door = "Chained_Door", set = "Big", kind = CastleDoor.Kind.Forgotten, front = 0.055f, frameFront = 0.098f },
            new() { room = BedroomKit, door = "Locked_Door", set = "Big", kind = CastleDoor.Kind.WC, front = 0.055f, frameFront = 0.098f, frame = "Frame_Danger" },
            new() { room = LivingKit, door = "Shortcut_Door", set = "Living", kind = CastleDoor.Kind.Lucky, front = 0.10f, frameFront = 0.125f, leafX = -1.4985f, frameX = -1.4985f },
            new() { room = LivingKit, door = "Double_Door", set = "Living", kind = CastleDoor.Kind.Royal, front = 0.10f, frameFront = 0.125f, frame = "Frame_Big" },
            new() { room = LivingKit, door = "X_Door", set = "Living", kind = CastleDoor.Kind.Abyss, front = 0.10f, frameFront = 0.125f, frame = "Frame_Danger", leafX = -1.4985f, frameX = -1.4985f },
        };

        [Serializable]
        private class Look
        {
            public string prefab, part, name, mesh;
            public string[] materials;
        }

        [Serializable]
        private class Record
        {
            public bool on;
            public List<Look> looks = new();
        }

        [MenuItem(Menu + "Put Them In")]
        public static void PutInMenu() => Debug.Log("[Castle Doors] " + PutIn());

        [MenuItem(Menu + "Back To The Old Doors")]
        public static void BackMenu() => Debug.Log("[Castle Doors] " + Back());

        /// <summary>The castle doors are in now.</summary>
        public static bool IsOn => ReadRecord().on;

        public static string PutIn()
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null) return "No model at " + ModelPath + ".";
            var notes = new List<string>();
            SetModel();
            SetTextures();
            Mat();
            Settings();
            foreach (CastleDoor.Kind kind in Enum.GetValues(typeof(CastleDoor.Kind))) Drop(kind, notes);
            var record = ReadRecord();
            foreach (string room in new[] { BedroomKit, LivingKit })
            {
                var root = PrefabUtility.LoadPrefabContents(room);
                try
                {
                    Dress(root, room, record, notes);
                    PrefabUtility.SaveAsPrefabAsset(root, room);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Skulls(record, notes);
            record.on = true;
            WriteRecord(record);
            AssetDatabase.SaveAssets();
            return string.Join(", ", notes) + ".";
        }

        /// <summary>The kit rooms' builders call this at their end: the room they just built gets its castle doors again, if
        /// they're in.</summary>
        public static void Dress(GameObject room, string path, List<string> notes)
        {
            var record = ReadRecord();
            if (!record.on || AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath) == null) return;
            Dress(room, path, record, notes);
            WriteRecord(record);
        }

        private static void Dress(GameObject room, string path, Record record, List<string> notes)
        {
            var model = Model();
            var mat = Mat();
            // A room just built again: what was written down about the one before no longer fits.
            if (room.GetComponentInChildren<CastleDoor>(true) == null) record.looks.RemoveAll(l => l.prefab == path);
            foreach (var spec in Doors.Where(d => d.room == path))
            {
                var door = room.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == spec.door && t.parent != null && t.parent.GetComponent<MeshRenderer>() != null);
                if (door == null)
                {
                    notes.Add("no " + spec.door);
                    continue;
                }
                var way = door.parent;

                // Its old look: written down and switched off.
                var jiggle = door.Find("Jiggle");
                var worn = jiggle != null ? jiggle.Find("Door_Mesh") : door;
                var filter = worn.GetComponent<MeshFilter>();
                var renderer = worn.GetComponent<MeshRenderer>();
                if (filter.sharedMesh != null)
                {
                    Write(record, path, room.transform, worn, filter.sharedMesh, renderer);
                    filter.sharedMesh = null;
                    renderer.enabled = false;
                }
                // The doorway's wall without its wooden trim (the mesh's second part isn't drawn without a material).
                var wall = way.GetComponent<MeshRenderer>();
                if (wall.sharedMaterials.Length > 1)
                {
                    Write(record, path, room.transform, way, way.GetComponent<MeshFilter>().sharedMesh, wall);
                    wall.sharedMaterials = new[] { wall.sharedMaterials[0] };
                }

                // The new look, in the shut door's place, unscaled whatever the door's own scale is.
                var look = Child(jiggle != null ? jiggle : door, LookName, door.gameObject.layer);
                var ajar = door.localRotation;
                door.localRotation = Quaternion.identity;
                look.SetPositionAndRotation(way.TransformPoint(new Vector3(spec.leafX, 0f, spec.front)), way.rotation);
                var s = look.parent.lossyScale;
                look.localScale = new Vector3(way.lossyScale.x / s.x, way.lossyScale.y / s.y, way.lossyScale.z / s.z);
                door.localRotation = ajar;

                var body = Child(look, "Body", door.gameObject.layer);
                string name = spec.kind.ToString();
                var leaf = Part(body, "Leaf", model, name + "_Leaf", mat, renderer);
                var cracks = Part(body, "Cracks", model, name + "_Cracks_1", mat, renderer);
                cracks.gameObject.SetActive(false);
                Transform hangs, chain;
                float sag, drop = 0f;
                if (spec.kind == CastleDoor.Kind.Lucky)
                {
                    hangs = Part(body, "Ring", model, "Lucky_Ring", mat, renderer);
                    chain = Part(body, "Strap", model, "Lucky_Strap", mat, renderer);
                    sag = 4.5f;
                }
                else
                {
                    hangs = Part(body, "Lock", model, name + "_Lock", mat, renderer);
                    chain = Part(body, "Chain", model, name + "_Chain", mat, renderer);
                    float lean = spec.kind == CastleDoor.Kind.WC ? 13f : spec.kind == CastleDoor.Kind.Abyss ? 12f : 0f;
                    hangs.localRotation = Quaternion.Euler(0f, 0f, lean);
                    bool royal = spec.kind == CastleDoor.Kind.Royal;
                    sag = royal ? 0.7f : 0.22f;
                    drop = royal ? 0.021f : sag * (chain.localPosition.y - hangs.localPosition.y + 0.034f);
                }
                var coin = spec.kind == CastleDoor.Kind.Lucky ? Part(body, "Coin", model, "Lucky_Coin", mat, renderer) : null;
                var roll = spec.kind == CastleDoor.Kind.WC ? Part(body, "Roll", model, "WC_Roll", mat, renderer) : null;
                bool danger = spec.kind == CastleDoor.Kind.WC || spec.kind == CastleDoor.Kind.Abyss;
                var chevrons = danger ? Part(body, "Chevrons", model, name + "_Chevrons", mat, renderer) : null;

                if (!look.TryGetComponent(out CastleDoor castle)) castle = look.gameObject.AddComponent<CastleDoor>();
                var so = new SerializedObject(castle);
                so.FindProperty("kind").intValue = (int)spec.kind;
                so.FindProperty("hits").objectReferenceValue = door.GetComponent<EnemyHitDamage>();
                so.FindProperty("pieces").objectReferenceValue = door.Find("Door_Break_Drop_Pos").gameObject;
                so.FindProperty("roomSet").stringValue = spec.set;
                so.FindProperty("size").vector2Value = new Vector2(spec.kind == CastleDoor.Kind.Royal ? 1.063f : 0.5335f, 1.907f);
                so.FindProperty("body").objectReferenceValue = body.gameObject;
                so.FindProperty("cracks").objectReferenceValue = cracks.GetComponent<MeshFilter>();
                Fill(so.FindProperty("crackLooks"), Enumerable.Range(1, 3).Select(i => (UnityEngine.Object)MeshOf(model, $"{name}_Cracks_{i}")));
                so.FindProperty("hangs").objectReferenceValue = hangs;
                so.FindProperty("chain").objectReferenceValue = chain;
                so.FindProperty("sag").floatValue = sag;
                so.FindProperty("sagDrop").floatValue = drop;
                so.FindProperty("coin").objectReferenceValue = coin;
                so.FindProperty("roll").objectReferenceValue = roll;
                so.FindProperty("chevrons").objectReferenceValue = chevrons;
                Fill(so.FindProperty("glows"), new[] { leaf, chevrons }.Where(t => t != null).Select(t => (UnityEngine.Object)t.GetComponent<MeshRenderer>()));
                so.ApplyModifiedPropertiesWithoutUndo();

                var frame = Part(way, FrameName, model, spec.frame, mat, wall);
                frame.localPosition = new Vector3(spec.frameX, 0f, spec.frameFront);
                bool repointed = Repoint(door.gameObject, spec.oldDrop, NewDrop(spec.kind));
                notes.Add($"{spec.door} {name}{(repointed ? " + pieces" : "")}");
            }
        }

        public static string Back()
        {
            if (EditorApplication.isPlaying) return "Stop Play first.";
            var record = ReadRecord();
            if (record.looks.Count == 0) return "Nothing written down in " + RecordPath + ".";
            var notes = new List<string>();
            foreach (var group in record.looks.GroupBy(l => l.prefab))
            {
                var root = PrefabUtility.LoadPrefabContents(group.Key);
                int changed = 0;
                try
                {
                    // Ours go first: the written-down places are the ones without them (they were added last).
                    foreach (var mine in root.GetComponentsInChildren<Transform>(true).Where(t => t.name is LookName or FrameName or StandName).ToArray())
                        UnityEngine.Object.DestroyImmediate(mine.gameObject);
                    foreach (var look in group)
                    {
                        var part = PartAt(root.transform, look.part);
                        if (part == null || part.name != look.name)
                        {
                            notes.Add($"{group.Key}: {look.name} isn't where it was");
                            continue;
                        }
                        if (part.TryGetComponent(out SkinnedMeshRenderer skin)) skin.sharedMesh = At<Mesh>(look.mesh);
                        else part.GetComponent<MeshFilter>().sharedMesh = At<Mesh>(look.mesh);
                        var renderer = part.GetComponent<Renderer>();
                        renderer.sharedMaterials = look.materials.Select(At<Material>).ToArray();
                        renderer.enabled = true;
                        // (The skull doors are a model's: the same mesh as the model's is no change of theirs.)
                        if (renderer is SkinnedMeshRenderer && PrefabUtility.IsPartOfPrefabInstance(renderer))
                            foreach (string field in new[] { "m_Mesh", "m_Materials", "m_Enabled" })
                                if (new SerializedObject(renderer).FindProperty(field) is { prefabOverride: true } changedField) PrefabUtility.RevertPropertyOverride(changedField, InteractionMode.AutomatedAction);
                        changed++;
                    }
                    foreach (var spec in Doors.Where(d => d.room == group.Key))
                        if (root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == spec.door) is { } door) Repoint(door.gameObject, NewDrop(spec.kind), spec.oldDrop);
                    PrefabUtility.SaveAsPrefabAsset(root, group.Key);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                notes.Add($"{Path.GetFileNameWithoutExtension(group.Key)} {changed}");
            }
            record.on = false;
            WriteRecord(record);
            AssetDatabase.SaveAssets();
            return "Back: " + string.Join(", ", notes) + ".";
        }

        // ---- The broken pieces ----

        // The Lucky doors break without a chain, the others with it.
        private static string BaseDrop(CastleDoor.Kind kind) => kind == CastleDoor.Kind.Lucky ? Unchained : Chained;
        private static string NewDrop(CastleDoor.Kind kind) => $"{Broken}Castle_Door_Drop_{kind}.prefab";

        // A variant of the old pieces: only the meshes and materials are new, and two pieces can be picked up. Bodies,
        // boxes, places, FSMs, hidden pieces and pumpkins come from the old prefab.
        private static void Drop(CastleDoor.Kind kind, List<string> notes)
        {
            string path = NewDrop(kind);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                var copy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BaseDrop(kind)));
                copy.name = Path.GetFileNameWithoutExtension(path);
                PrefabUtility.SaveAsPrefabAsset(copy, path);
                UnityEngine.Object.DestroyImmediate(copy);
            }
            var model = Model();
            var mat = Mat();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int done = 0;
                for (int i = 1; i <= 13; i++)
                {
                    var piece = root.transform.Find($"Bedroom_Base_Z_Door.{i:000}");
                    var mesh = MeshOf(model, $"Drop_{kind}_{i:00}");
                    if (piece == null || mesh == null)
                    {
                        notes.Add($"{kind}: no piece {i}");
                        continue;
                    }
                    piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                    piece.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat };
                    done++;
                }
                // One broad plank, and the lock (the Lucky doors': the ring, their lock doesn't show).
                Grabbable(root.transform.Find("Bedroom_Base_Z_Door.012"), 1.1f, true);
                Grabbable(root.transform.Find(kind == CastleDoor.Kind.Lucky ? "Bedroom_Base_Z_Door.005" : "Bedroom_Base_Z_Door.001"), 1.8f, false);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                notes.Add($"{kind} breaks into {done}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Picked up and thrown like the game's other loose things (Balance Throw Weight's numbers for its size); it hits
        // like a book: 1, thrown 2.
        private static void Grabbable(Transform piece, float boost, bool heavy)
        {
            if (!piece.TryGetComponent(out XRGrabInteractable grab)) grab = piece.gameObject.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.useDynamicAttach = true;
            grab.reinitializeDynamicAttachEverySingleGrab = true;
            grab.attachEaseInTime = 0.42f;
            grab.smoothPosition = heavy;
            grab.smoothPositionAmount = heavy ? 6f : 8f;
            grab.throwOnDetach = true;
            grab.throwVelocityScale = boost;
            grab.trackScale = false;
            grab.retainTransformParent = false;
            grab.farAttachMode = InteractableFarAttachMode.Near;
            if (!piece.TryGetComponent(out WeaponPower _)) piece.gameObject.AddComponent<WeaponPower>();
            if (!piece.TryGetComponent(out DoorPiece mine)) mine = piece.gameObject.AddComponent<DoorPiece>();
            var so = new SerializedObject(mine);
            so.FindProperty("dropAndGone").objectReferenceValue = piece.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Drop and Gone");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // The prefab every FSM in here makes when it breaks: another one instead.
        private static bool Repoint(GameObject root, string from, string to)
        {
            var was = AssetDatabase.LoadAssetAtPath<GameObject>(from);
            var now = AssetDatabase.LoadAssetAtPath<GameObject>(to);
            if (was == null || now == null) return false;
            bool any = false;
            foreach (var fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                var so = new SerializedObject(fsm);
                bool mine = false;
                for (var p = so.GetIterator(); p.Next(true);)
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == was)
                    {
                        p.objectReferenceValue = now;
                        mine = true;
                    }
                if (mine) so.ApplyModifiedPropertiesWithoutUndo();
                any |= mine;
            }
            return any;
        }

        // ---- The four skull-and-candle doors (Door_1-4_Set) ----

        // Their frame and leaf are one skinned mesh on two bones (the leaf's swings open): the new one takes the same bones,
        // so the clip, the collider and the skull stay as they are.
        private static void Skulls(Record record, List<string> notes)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SkullSet) == null) return;
            var model = Model();
            var mat = Mat();
            var root = PrefabUtility.LoadPrefabContents(SkullSet);
            int done = 0;
            try
            {
                Mesh mesh = null;
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.name.StartsWith("Door_") && s.name.EndsWith("_Frame")))
                {
                    bool worn = skin.sharedMesh != null && AssetDatabase.GetAssetPath(skin.sharedMesh) == SkullMeshPath;
                    if (!worn) Write(record, SkullSet, root.transform, skin.transform, skin.sharedMesh, skin);
                    if (mesh == null) mesh = worn ? SkullMesh(model, skin.sharedMesh, skin.bones) : SkullMesh(model, At<Mesh>(record.looks.First(l => l.prefab == SkullSet).mesh), skin.bones);
                    skin.sharedMesh = mesh;
                    skin.sharedMaterials = new[] { mat };
                    // The skull's little brass plate, on the ground under it.
                    var skull = skin.transform.parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Skull_And_Candle");
                    if (skull != null)
                    {
                        var stand = Part(skull.parent, StandName, model, "Skull_Stand", mat, skin);
                        var foot = skin.transform.parent;
                        var at = foot.InverseTransformPoint(skull.position);
                        stand.SetPositionAndRotation(foot.TransformPoint(new Vector3(at.x, 0f, at.z)), foot.rotation);
                        stand.SetAsLastSibling();
                    }
                    done++;
                }
                PrefabUtility.SaveAsPrefabAsset(root, SkullSet);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            notes.Add($"{done} skull doors");
        }

        private static Mesh SkullMesh(GameObject model, Mesh old, Transform[] bones)
        {
            // The old mesh's space: out of the wall along x, up y, along the wall z (the model's: along the wall -x, out z).
            var turn = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 0f));
            int frameBone = Array.FindIndex(bones, b => b.name == "Bone"), leafBone = Array.FindIndex(bones, b => b.name == "Bone.001");
            var binds = old.bindposes;
            var joined = new Mesh { name = "Castle_Skull_Door" };
            var parts = new[] { "Skull_Frame", "Skull_Leaf" }.Select(n => new CombineInstance { mesh = MeshOf(model, n), transform = turn * Local(model.transform.Find(n)) }).ToArray();
            joined.CombineMeshes(parts, true, true);
            int frameCount = parts[0].mesh.vertexCount;
            joined.boneWeights = Enumerable.Range(0, joined.vertexCount).Select(i => new BoneWeight { boneIndex0 = i < frameCount ? frameBone : leafBone, weight0 = 1f }).ToArray();
            joined.bindposes = binds;
            var made = AssetDatabase.LoadAssetAtPath<Mesh>(SkullMeshPath);
            if (made == null)
            {
                AssetDatabase.CreateAsset(joined, SkullMeshPath);
                return joined;
            }
            EditorUtility.CopySerialized(joined, made);
            UnityEngine.Object.DestroyImmediate(joined);
            return made;
        }

        // ---- Parts ----

        private static GameObject Model() => AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        private static Mesh MeshOf(GameObject model, string name) => model.transform.Find(name) is { } t ? t.GetComponent<MeshFilter>().sharedMesh : null;
        private static Matrix4x4 Local(Transform t) => Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);

        private static Transform Child(Transform parent, string name, int layer)
        {
            var child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            child.gameObject.layer = layer;
            return child;
        }

        // A part of the model where the model has it, drawn like the old look it stands in for.
        private static Transform Part(Transform parent, string name, GameObject model, string mesh, Material mat, Renderer like)
        {
            var from = model.transform.Find(mesh);
            var part = Child(parent, name, like.gameObject.layer);
            part.localPosition = from.localPosition;
            part.localRotation = from.localRotation;
            part.localScale = from.localScale;
            if (!part.TryGetComponent(out MeshFilter filter)) filter = part.gameObject.AddComponent<MeshFilter>();
            if (!part.TryGetComponent(out MeshRenderer renderer)) renderer = part.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = from.GetComponent<MeshFilter>().sharedMesh;
            renderer.sharedMaterials = new[] { mat };
            renderer.shadowCastingMode = like.shadowCastingMode;
            renderer.receiveShadows = like.receiveShadows;
            renderer.lightProbeUsage = like.lightProbeUsage;
            renderer.reflectionProbeUsage = like.reflectionProbeUsage;
            renderer.renderingLayerMask = like.renderingLayerMask;
            return part;
        }

        private static void Fill(SerializedProperty list, IEnumerable<UnityEngine.Object> things)
        {
            var all = things.ToArray();
            list.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
        }

        // ---- The model's, textures', material's and sounds' settings ----

        private static void SetModel()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            if (importer.materialImportMode == ModelImporterMaterialImportMode.None && importer.animationType == ModelImporterAnimationType.None && !importer.isReadable && !importer.importCameras) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = importer.importLights = importer.importVisibility = importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
        }

        private static void SetTextures()
        {
            foreach (var (file, size) in new[] { ("Castle_Door", 2048), ("Castle_Door_Normal", 2048), ("Castle_Door_Glow", 1024) })
            {
                if (AssetImporter.GetAtPath(Textures + file + ".png") is not TextureImporter importer) continue;
                bool normal = file.EndsWith("Normal");
                var android = importer.GetPlatformTextureSettings("Android");
                if (importer.maxTextureSize == size && android.overridden && android.maxTextureSize == size / 2 && importer.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default)) continue;
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = size;
                importer.anisoLevel = 4;
                android.overridden = true;
                android.maxTextureSize = size / 2;
                android.format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }

        // One material for every door, frame and broken piece. (There already: its numbers are the user's to change.)
        private static Material Mat()
        {
            var made = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (made != null) return made;
            Directory.CreateDirectory(Path.GetDirectoryName(MaterialPath));
            made = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Castle_Door_Mat", enableInstancing = true };
            made.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Castle_Door.png"));
            made.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Castle_Door_Normal.png"));
            made.EnableKeyword("_NORMALMAP");
            made.SetFloat("_Smoothness", 0.22f);
            made.SetFloat("_Metallic", 0f);
            made.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Castle_Door_Glow.png"));
            made.SetColor("_EmissionColor", new Color(1.1f, 1.1f, 1.1f, 1f));
            made.EnableKeyword("_EMISSION");
            made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            AssetDatabase.CreateAsset(made, MaterialPath);
            return made;
        }

        // The switches and the sounds: only clips the game already has. (There already: left as the user has it.)
        private static void Settings()
        {
            if (AssetDatabase.LoadAssetAtPath<CastleDoorSettings>(SettingsPath) != null) return;
            const string Sfx = "Assets/Audio/SFX/", Dream = "Assets/Dreamland/Sounds/", Kenney = "Assets/Audio/Kenney Audio/kenney_interface-sounds/Audio/";
            var made = ScriptableObject.CreateInstance<CastleDoorSettings>();
            var so = new SerializedObject(made);
            so.FindProperty("tick").objectReferenceValue = Clip(Sfx + "wood_get_hit_2.wav");
            var answers = so.FindProperty("answers");
            var all = new (CastleDoor.Kind kind, string breaks, (string clip, float after, float volume)[] notes)[]
            {
                (CastleDoor.Kind.Lucky, null, new[] { (Dream + "Bell_Ding.wav", 0f, 0.4f) }),
                (CastleDoor.Kind.Forgotten, null, new[] { (Sfx + "sofa_hit_2.wav", 0f, 0.55f), (Sfx + "sofa_hit_2.wav", 0.24f, 0.45f) }),
                (CastleDoor.Kind.WC, Dream + "Cloud_Splash.wav", new[] { (Kenney + "drop_003.ogg", 0f, 0.5f), (Dream + "Cast_Whoosh.wav", 0.12f, 0.35f) }),
                (CastleDoor.Kind.Royal, null, new[] { (Sfx + "bone_bonk_2.wav", 0f, 0.6f), (Sfx + "bone_bonk_2.wav", 0.24f, 0.5f) }),
                (CastleDoor.Kind.Abyss, null, new[] { (Sfx + "whoosh.wav", 0f, 0.35f), (Sfx + "rock_hit_1.wav", 0.18f, 0.3f), (Sfx + "rock_hit_1.wav", 0.34f, 0.16f), (Sfx + "rock_hit_1.wav", 0.48f, 0.07f) }),
            };
            answers.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                var answer = answers.GetArrayElementAtIndex(i);
                answer.FindPropertyRelative("kind").intValue = (int)all[i].kind;
                answer.FindPropertyRelative("breakClip").objectReferenceValue = all[i].breaks != null ? Clip(all[i].breaks) : null;
                answer.FindPropertyRelative("breakVolume").floatValue = 0.6f;
                var notes = answer.FindPropertyRelative("notes");
                notes.arraySize = all[i].notes.Length;
                for (int n = 0; n < all[i].notes.Length; n++)
                {
                    var note = notes.GetArrayElementAtIndex(n);
                    note.FindPropertyRelative("clip").objectReferenceValue = Clip(all[i].notes[n].clip);
                    note.FindPropertyRelative("after").floatValue = all[i].notes[n].after;
                    note.FindPropertyRelative("volume").floatValue = all[i].notes[n].volume;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(made, SettingsPath);

            static AudioClip Clip(string path)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) Debug.LogWarning("[Castle Doors] No sound at " + path);
                return clip;
            }
        }

        // ---- Written down ----

        private static Record ReadRecord() => File.Exists(RecordPath) ? JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath)) : new Record();
        private static void WriteRecord(Record record) => File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));

        private static void Write(Record record, string prefab, Transform root, Transform part, Mesh mesh, Renderer renderer)
        {
            string at = PartOf(root, part);
            record.looks.RemoveAll(l => l.prefab == prefab && l.part == at);
            record.looks.Add(new Look { prefab = prefab, part = at, name = part.name, mesh = IdOf(mesh), materials = renderer.sharedMaterials.Select(IdOf).ToArray() });
        }

        private static string PartOf(Transform root, Transform part)
        {
            string path = "";
            for (var t = part; t != root; t = t.parent) path = t.GetSiblingIndex() + (path.Length > 0 ? "/" + path : "");
            return path;
        }

        private static Transform PartAt(Transform root, string path)
        {
            if (path.Length == 0) return root;
            foreach (string bit in path.Split('/'))
            {
                int i = int.Parse(bit);
                if (i >= root.childCount) return null;
                root = root.GetChild(i);
            }
            return root;
        }

        private static string IdOf(UnityEngine.Object thing) =>
            thing != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(thing, out string guid, out long id) ? guid + ":" + id : "";

        private static T At<T>(string id) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            var bits = id.Split(':');
            long file = long.Parse(bits[1]);
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(bits[0])).OfType<T>()
                .FirstOrDefault(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out _, out long other) && other == file);
        }
    }
}
