using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Leveling;
using UnityEditor;
using UnityEngine;

namespace Game.Combat.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Items > Set Up Knight Armor Hunt (user 2026-11-26: "hide all Knight's armor in random place ...
    /// each part give an amount of extra armor, armor break first then health ... extra stats for that run"; the sword and
    /// shield are the legendary weapons, found to grab, never eaten for stats). Re-runnable: it makes only what's missing
    /// and never overwrites your edits:
    /// - Prefabs/Items/Knight_Armor/Knight_Armor_Helmet, _Chest, _Bracers, _Boots: the armor set's meshes
    ///   (Models/Knight_Armors, from Knight_429.blend) in its material, a soft light, a touch trigger and a Knight Armor
    ///   Pickup;
    /// - Resources/Knight Armor Settings: the 4 pieces (the permanent numbers, see below), the legendary sword and shield, the glint, puff, sounds and icon;
    /// - a Knight Armor Chest on the 5 seed piece chests (Treasure_Chest_and_Seed_*).
    /// Prefabs and assets only: nothing in the scene (the Knight Armor Hider makes itself in Play).
    ///
    /// Tools > 429 Game > Items > Knight Armor: Rarer, With Its Grab (user 2026-11-26: "spawn too many ... make them
    /// really rare", "Armor thing should have green aura like the sword and shield", "make the armor act like candies,
    /// let's player can grab and eat it", the sword and shield back once fixed, "even rarer than the rest of armor";
    /// her flowers out). Re-runnable; sets:
    /// - Knight Armor Settings: Room Chance 0.08, Weapon Room Chance 0.03, Chest Chance 0.1, the legendary sword and
    ///   shield as the weapons, no keepsakes;
    /// - the 4 pickups: no touch bubble; a box round the model, a candy's grab (velocity tracking, held where grabbed), put
    ///   on by walking over them (Walk Over, since 2026-12-30: plan/game/429-Armor-Wraps-and-Magic-Candies.md); the legendary
    ///   sword's green aura (GrowthParticles) at their size.
    /// Knight Armor: Walk Over It / Eat It (Before): only that switch, on the 4 pickups. The mending crystals and her lost
    /// things never have it.
    ///
    /// Tools > 429 Game > Items > Set Up Permanent Armor (owner 2026-12-28: "I want them to be permanent items",
    /// docs/429-Permanent-Armor.md). Re-runnable: the permanent numbers, the chances of every source and the bad-luck rules,
    /// and the green crystals that mend the armor once every piece is owned (Knight_Armor_Mend_Small, _Large, _Secret).
    /// Armor Numbers: Permanent = Helmet 10, Chest 20, Bracers 10, Boots 10 and 1, 1, 1, 2 points; Armor Numbers: Old = 15, 25,
    /// 15, 15 and 2 points each. Only the numbers: the pieces stay permanent with both.
    /// Armor Chances: Slower (a trial, GPT's review of 2026-12-29: the set came in 3 to 4 runs, 5 to 10 are wanted) and Armor
    /// Chances: Before: how often a seed chest, a mini boss, a secret room and the last boss hold a piece. Nothing else.
    /// </summary>
    public static class KnightArmorMenu
    {
        private const string Tag = "[Knight Armor]";
        private const string SettingsPath = "Assets/Resources/Knight Armor Settings.asset";
        private const string PickupFolder = "Assets/Prefabs/Items/Knight_Armor";
        private const string Items = "Assets/Prefabs/Items/";
        private const string Sfx = "Assets/Audio/SFX/";
        // The armor set (Knight_429.blend): its meshes and its material. (The old Pie_Knight_* item prefabs show a seed
        // now, not the armor.)
        private const string Models = "Assets/Models/Knight_Armors/";
        private const string ArmorMaterial = "Assets/Materials/Knight_Armour_Sword_Shield_Mat.mat";

        // id, model (Models/Knight_Armors), stat, size (longest side, metres), and its armor and points: permanent, old
        private static readonly (string id, string model, Stat stat, float size, float armor, float points, float oldArmor, float oldPoints)[] Pieces =
        {
            ("Helmet", "Pie_Knight_Helmet", Stat.Toughness, 0.42f, 10f, 1f, 15f, 2f),
            ("Chest", "Pie_Knight_Chest_Piece", Stat.MaxHealth, 0.42f, 20f, 1f, 25f, 2f),
            ("Bracers", "Pie_Knight_Bracer", Stat.FistSize, 0.32f, 10f, 1f, 15f, 2f),
            ("Boots", "Pie_Knight_Boots", Stat.MoveSpeed, 0.34f, 10f, 2f, 15f, 2f),
        };
        private static readonly string[] Weapons = { "Pie_Knight_Sword_Legendary", "Pie_Knight_Shield_Legendary" };
        private static readonly string[] Chests =
            { "Treasure_Chest_and_Seed_Bracer", "Treasure_Chest_and_Seed_Shield", "Treasure_Chest_and_Seed_Head",
              "Treasure_Chest_and_Seed_Chest", "Treasure_Chest_and_Seed_Boot" };

        [MenuItem("Tools/429 Game/Items/Set Up Knight Armor Hunt")]
        public static void SetUp()
        {
            var done = new List<string>();
            var pickups = new Dictionary<string, GameObject>();
            foreach (var piece in Pieces) pickups[piece.id] = MakePickup(piece.id, piece.model, piece.size, done);
            MakeSettings(pickups, done);
            MarkChests(done);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} " + (done.Count > 0 ? string.Join("; ", done) : "everything was already set up") +
                      ". Prefabs and assets only: no scene change.");
        }

        [MenuItem("Tools/429 Game/Items/Set Up Knight Armor Hunt", true)]
        [MenuItem("Tools/429 Game/Items/Knight Armor: Rarer, With Its Grab", true)]
        [MenuItem("Tools/429 Game/Items/Set Up Permanent Armor", true)]
        [MenuItem("Tools/429 Game/Items/Armor Numbers: Permanent (10, 20, 10, 10)", true)]
        [MenuItem("Tools/429 Game/Items/Armor Numbers: Old (15, 25, 15, 15)", true)]
        [MenuItem("Tools/429 Game/Items/Armor Chances: Slower (5, 5, 25, 10)", true)]
        [MenuItem("Tools/429 Game/Items/Armor Chances: Before (10, 10, 50, 25)", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // User 2026-11-26 (see the class notes).
        private const float RoomChance = 0.08f, WeaponRoomChance = 0.03f;

        /// <summary>How often a seed chest, a mini boss, a secret room and the last boss hold a missing piece.</summary>
        public struct Chances
        {
            public string name;
            public float chest, miniBoss, secret, boss;
            public bool Are(KnightArmorSettings s) => Mathf.Approximately(s.ChestChance, chest) && Mathf.Approximately(s.MiniBossChance, miniBoss) &&
                                                      Mathf.Approximately(s.SecretRoomChance, secret) && Mathf.Approximately(s.FinalBossChance, boss);
            public void Put(KnightArmorSettings on)
            {
                var so = new SerializedObject(on);
                so.FindProperty("chestChance").floatValue = chest;
                so.FindProperty("miniBossChance").floatValue = miniBoss;
                so.FindProperty("secretRoomChance").floatValue = secret;
                so.FindProperty("finalBossChance").floatValue = boss;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        public static readonly Chances Slower = new() { name = "slower", chest = 0.05f, miniBoss = 0.05f, secret = 0.25f, boss = 0.1f };
        public static readonly Chances Before = new() { name = "before", chest = 0.1f, miniBoss = 0.1f, secret = 0.5f, boss = 0.25f };
        private const string MouthTag = "Mouth";
        // The green aura: the legendary sword's (its size fits a 0.6 m thing; smaller pieces get a smaller one).
        private const string AuraSource = Items + "Pie_Knight_Sword_Legendary.prefab";
        private const string AuraName = "GrowthParticles";

        [MenuItem("Tools/429 Game/Items/Knight Armor: Rarer, With Its Grab")]
        public static void RarerWithGrab()
        {
            var done = new List<string>();
            var settings = AssetDatabase.LoadAssetAtPath<KnightArmorSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{Tag} No {SettingsPath}: run Set Up Knight Armor Hunt first.");
                return;
            }
            var so = new SerializedObject(settings);
            so.FindProperty("roomChance").floatValue = RoomChance;
            so.FindProperty("weaponRoomChance").floatValue = WeaponRoomChance;
            var weapons = Weapons.Select(n => (Object)AssetDatabase.LoadAssetAtPath<GameObject>(Items + n + ".prefab")).Where(w => w != null).ToArray();
            SetList(so.FindProperty("weapons"), weapons);
            SetList(so.FindProperty("keepsakes"), new Object[0]);
            // Not in spider webs: the 2026-11-26 run hid the legendary sword in one (9 webs looked like a room's set).
            var skip = so.FindProperty("skipNames");
            bool hasWeb = false;
            for (int i = 0; i < skip.arraySize; i++) hasWeb |= skip.GetArrayElementAtIndex(i).stringValue == "Web";
            if (!hasWeb)
            {
                skip.arraySize++;
                skip.GetArrayElementAtIndex(skip.arraySize - 1).stringValue = "Web";
                done.Add("never in webs");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            done.Add($"room chance {RoomChance}, weapon room chance {WeaponRoomChance}; " +
                     $"weapons {string.Join(", ", weapons.Select(w => w.name))}; no keepsakes (her flowers out)");

            foreach (var piece in Pieces)
            {
                string path = $"{PickupFolder}/Knight_Armor_{piece.id}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    done.Add($"no {path}");
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    done.Add(root.name + ": " + MakeEdible(root, piece.size, true));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Rarer, with its grab: {string.Join("; ", done)}. Prefabs and assets only: no scene change.");
        }

        // ---------------------------------------------------------------------------------- walk over it (2026-12-30)
        private const string WalkMenu = "Tools/429 Game/Items/Knight Armor: Walk Over It", EatMenu = "Tools/429 Game/Items/Knight Armor: Eat It (Before)";

        [MenuItem(WalkMenu)] public static void WalkOverIt() => SetWalkOver(true);
        [MenuItem(EatMenu)] public static void EatIt() => SetWalkOver(false);
        [MenuItem(WalkMenu, true)] private static bool WalkCan() { Menu.SetChecked(WalkMenu, IsWalkOver() == true); return CanRun(); }
        [MenuItem(EatMenu, true)] private static bool EatCan() { Menu.SetChecked(EatMenu, IsWalkOver() == false); return CanRun(); }

        /// <summary>All 4 pieces are put on by walking over them (true), none is (false), or some are (null).</summary>
        public static bool? IsWalkOver()
        {
            int on = 0, all = 0;
            foreach (var piece in Pieces)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PickupFolder}/Knight_Armor_{piece.id}.prefab");
                if (prefab == null || !prefab.TryGetComponent(out KnightArmorPickup pickup)) continue;
                all++;
                if (new SerializedObject(pickup).FindProperty("walkOver").boolValue) on++;
            }
            return on == all ? true : on == 0 ? false : null;
        }

        private static void SetWalkOver(bool on)
        {
            var done = new List<string>();
            foreach (var piece in Pieces)
            {
                string path = $"{PickupFolder}/Knight_Armor_{piece.id}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || !prefab.TryGetComponent(out KnightArmorPickup pickup)) { done.Add("no " + path); continue; }
                var so = new SerializedObject(pickup);
                so.FindProperty("walkOver").boolValue = on;
                if (so.ApplyModifiedPropertiesWithoutUndo()) { PrefabUtility.SavePrefabAsset(prefab); done.Add(piece.id); }
            }
            Debug.Log($"{Tag} Armor pieces are {(on ? "put on by walking over them" : "eaten at the mouth, as before")}. Changed: {(done.Count > 0 ? string.Join(", ", done) : "nothing")}.");
        }

        // ---------------------------------------------------------------------------------- permanent armor (2026-12-28)

        [MenuItem("Tools/429 Game/Items/Armor Numbers: Permanent (10, 20, 10, 10)")]
        public static void PermanentNumbers() => Numbers(false);

        [MenuItem("Tools/429 Game/Items/Armor Numbers: Old (15, 25, 15, 15)")]
        public static void OldNumbers() => Numbers(true);

        [MenuItem("Tools/429 Game/Items/Armor Chances: Slower (5, 5, 25, 10)")]
        public static void SlowerChances() => Give(Slower);

        [MenuItem("Tools/429 Game/Items/Armor Chances: Before (10, 10, 50, 25)")]
        public static void ChancesBefore() => Give(Before);

        private static void Give(Chances chances)
        {
            var settings = AssetDatabase.LoadAssetAtPath<KnightArmorSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{Tag} No {SettingsPath}: run Set Up Knight Armor Hunt first.");
                return;
            }
            chances.Put(settings);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"{Tag} Armor chances, {chances.name}: seed chest {chances.chest}, mini boss {chances.miniBoss}, secret room {chances.secret}, last boss {chances.boss}.");
        }

        private static void Numbers(bool old)
        {
            var settings = AssetDatabase.LoadAssetAtPath<KnightArmorSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{Tag} No {SettingsPath}: run Set Up Knight Armor Hunt first.");
                return;
            }
            var so = new SerializedObject(settings);
            var said = new List<string>();
            var list = so.FindProperty("pieces");
            for (int i = 0; i < list.arraySize; i++)
            {
                var p = list.GetArrayElementAtIndex(i);
                foreach (var piece in Pieces)
                {
                    if (p.FindPropertyRelative("id").stringValue != piece.id) continue;
                    float armor = old ? piece.oldArmor : piece.armor, points = old ? piece.oldPoints : piece.points;
                    p.FindPropertyRelative("armor").floatValue = armor;
                    p.FindPropertyRelative("points").floatValue = points;
                    said.Add($"{piece.id} {armor:0} armor, {points:0} {piece.stat}");
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            Debug.Log($"{Tag} Armor numbers, {(old ? "old" : "permanent")}: {string.Join("; ", said)}.");
        }

        private const string CrystalMeshes = Models + "Armor_Crystals.asset";
        private const string CrystalMaterial = "Assets/Materials/Armor_Crystal_Mat.mat";

        // What mends the armor: its name, the armor it gives back, and its longest side (metres).
        private static readonly (string id, float armor, float size)[] Mends = { ("Small", 5f, 0.16f), ("Large", 15f, 0.24f), ("Secret", 25f, 0.3f) };

        [MenuItem("Tools/429 Game/Items/Set Up Permanent Armor")]
        public static void SetUpPermanent()
        {
            var settings = AssetDatabase.LoadAssetAtPath<KnightArmorSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"{Tag} No {SettingsPath}: run Set Up Knight Armor Hunt first.");
                return;
            }
            Numbers(false);
            Slower.Put(settings);
            var so = new SerializedObject(settings);
            so.FindProperty("roomChance").floatValue = RoomChance;
            so.FindProperty("fatPumpkinChance").floatValue = 0.03f;
            so.FindProperty("dryRooms").intValue = 6;
            so.FindProperty("dryRoomChance").floatValue = 0.16f;
            so.FindProperty("dryChestChance").floatValue = 0.2f;
            so.FindProperty("sureRooms").intValue = 10;
            var mends = so.FindProperty("mends");
            mends.arraySize = Mends.Length;
            for (int i = 0; i < Mends.Length; i++)
            {
                var m = mends.GetArrayElementAtIndex(i);
                m.FindPropertyRelative("id").stringValue = Mends[i].id;
                m.FindPropertyRelative("armor").floatValue = Mends[i].armor;
                m.FindPropertyRelative("pickup").objectReferenceValue = MakeCrystal(Mends[i].id, Mends[i].size);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Permanent armor is set up: furniture {RoomChance}, chest {Slower.chest}, secret room {Slower.secret}, mini boss {Slower.miniBoss}, fat pumpkin " +
                      $"0.03, last boss {Slower.boss}; " + "0.16 and 0.2 after 6 dry rooms, for sure after 10; crystals Small +5, Large +15, Secret +25. " +
                      "Prefabs and assets only: no scene change.");
        }

        private static GameObject MakeCrystal(string id, float size)
        {
            string path = $"{PickupFolder}/Knight_Armor_Mend_{id}.prefab";
            var root = new GameObject("Knight_Armor_Mend_" + id);
            try
            {
                var model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                var mesh = CrystalMesh(id);
                var box = mesh.bounds;
                float scale = size / Mathf.Max(box.size.x, box.size.y, box.size.z);
                model.transform.localScale = Vector3.one * scale;
                model.transform.localPosition = -box.center * scale;
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                var look = model.AddComponent<MeshRenderer>();
                look.sharedMaterial = CrystalLook();
                look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var so = new SerializedObject(root.AddComponent<KnightArmorPickup>());
                so.FindProperty("pieceId").stringValue = KnightArmorSettings.MendPrefix + id;
                so.ApplyModifiedPropertiesWithoutUndo();
                MakeEdible(root, size, false);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Material CrystalLook()
        {
            var look = AssetDatabase.LoadAssetAtPath<Material>(CrystalMaterial);
            if (look != null) return look;
            look = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Armor_Crystal_Mat" };
            look.SetColor("_BaseColor", new Color(0.16f, 0.72f, 0.4f));
            look.SetFloat("_Smoothness", 0.55f);
            look.SetFloat("_Metallic", 0f);
            // A little of its own light: the rooms are dark.
            look.EnableKeyword("_EMISSION");
            look.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            look.SetColor("_EmissionColor", new Color(0.04f, 0.2f, 0.1f));
            AssetDatabase.CreateAsset(look, CrystalMaterial);
            return look;
        }

        // Six-sided crystals, flat faces: one, one with a small one beside it, or a cluster of four for the secret rooms.
        private static Mesh CrystalMesh(string id)
        {
            foreach (var kept in AssetDatabase.LoadAllAssetsAtPath(CrystalMeshes))
                if (kept is Mesh had && had.name == id) return had;
            var points = new List<Vector3>();
            void Add(Vector3 foot, float radius, float height, Vector3 lean)
            {
                var turn = Quaternion.Euler(lean);
                Vector3 At(int side, float r, float y) =>
                    foot + turn * new Vector3(Mathf.Cos(side * Mathf.PI / 3f) * r, y, Mathf.Sin(side * Mathf.PI / 3f) * r);
                Vector3 top = foot + turn * new Vector3(0f, height, 0f), bottom = foot;
                for (int i = 0; i < 6; i++)
                {
                    Vector3 a = At(i, radius, height * 0.22f), b = At(i + 1, radius, height * 0.22f);
                    Vector3 c = At(i, radius * 0.86f, height * 0.72f), d = At(i + 1, radius * 0.86f, height * 0.72f);
                    points.AddRange(new[] { bottom, a, b, a, c, d, a, d, b, c, top, d });
                }
            }
            Add(Vector3.zero, 0.26f, 1f, Vector3.zero);
            if (id != "Small") Add(new Vector3(0.2f, 0.04f, 0.06f), 0.17f, 0.62f, new Vector3(8f, 0f, -24f));
            if (id == "Secret")
            {
                Add(new Vector3(-0.2f, 0.03f, 0.04f), 0.18f, 0.72f, new Vector3(6f, 0f, 26f));
                Add(new Vector3(0.02f, 0.02f, -0.2f), 0.15f, 0.55f, new Vector3(-28f, 0f, 0f));
            }
            var mesh = new Mesh { name = id };
            mesh.SetVertices(points);
            mesh.SetTriangles(Enumerable.Range(0, points.Count).ToArray(), 0);
            mesh.SetUVs(0, points.Select(p => new Vector2(p.x, p.y)).ToArray());
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (AssetDatabase.LoadAssetAtPath<Mesh>(CrystalMeshes) == null) AssetDatabase.CreateAsset(mesh, CrystalMeshes);
            else AssetDatabase.AddObjectToAsset(mesh, CrystalMeshes);
            return mesh;
        }

        private static void SetList(SerializedProperty list, Object[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // Like a candy: grabbed with a hand (held where it was grabbed, comes to the hand from afar). An armor piece is put on by
        // walking over it, anything else is eaten at the mouth. Floats (kinematic) until it is first grabbed; the pickup lets it fall after. And the green aura. Re-runnable.
        private static string MakeEdible(GameObject root, float size, bool piece)
        {
            var notes = new List<string>();
            // The old touch bubble goes: a bubble this big would be eaten a hand's width from the mouth.
            foreach (var bubble in root.GetComponents<SphereCollider>())
            {
                if (!bubble.isTrigger) continue;
                Object.DestroyImmediate(bubble);
                notes.Add("touch bubble removed");
            }

            // A box round the model: what the hand grabs, what lies on the floor, what touches the mouth.
            if (ModelBounds(root, out var bounds))
            {
                if (!root.TryGetComponent(out BoxCollider box)) box = root.AddComponent<BoxCollider>();
                box.isTrigger = false;
                box.center = bounds.center;
                box.size = bounds.size;
                notes.Add($"box {bounds.size.x:F2} x {bounds.size.y:F2} x {bounds.size.z:F2} m");
            }

            if (!root.TryGetComponent(out Rigidbody body)) body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.mass = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            // A candy's grab (Candy_1's XR Grab Interactable values).
            if (!root.TryGetComponent(out UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab))
                grab = root.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var g = new SerializedObject(grab);
            g.FindProperty("m_InteractionLayers.m_Bits").intValue = 1;
            g.FindProperty("m_DistanceCalculationMode").intValue = 1;   // collider position
            g.FindProperty("m_SelectMode").intValue = 0;                // one hand
            g.FindProperty("m_MovementType").intValue = 0;              // velocity tracking
            g.FindProperty("m_UseDynamicAttach").boolValue = true;      // held where it was grabbed
            g.FindProperty("m_MatchAttachPosition").boolValue = true;
            g.FindProperty("m_MatchAttachRotation").boolValue = true;
            g.FindProperty("m_SnapToColliderVolume").boolValue = true;
            g.FindProperty("m_ReinitializeDynamicAttachEverySingleGrab").boolValue = true;
            g.FindProperty("m_AttachEaseInTime").floatValue = 0.42f;
            g.FindProperty("m_ThrowOnDetach").boolValue = true;
            g.FindProperty("m_ThrowVelocityScale").floatValue = 1.5f;
            g.FindProperty("m_ForceGravityOnDetach").boolValue = false;
            g.FindProperty("m_RetainTransformParent").boolValue = true;
            g.FindProperty("m_FarAttachMode").intValue = 1;             // a far grab brings it to the hand
            g.ApplyModifiedPropertiesWithoutUndo();
            notes.Add("grab like a candy");

            if (root.TryGetComponent(out KnightArmorPickup pickup))
            {
                var p = new SerializedObject(pickup);
                p.FindProperty("touchTag").stringValue = MouthTag;
                p.FindProperty("walkOver").boolValue = piece;
                p.ApplyModifiedPropertiesWithoutUndo();
                notes.Add(piece ? "put on by walking over it" : "eaten at the mouth");
            }

            // The green aura of the legendary sword, made over each run of the menu.
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(AuraSource);
            var sourceAura = source != null ? source.transform.Find(AuraName) : null;
            if (sourceAura == null) notes.Add($"no {AuraName} in {AuraSource} (no aura)");
            else
            {
                var old = root.transform.Find(AuraName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var aura = Object.Instantiate(sourceAura.gameObject, root.transform, false);
                aura.name = AuraName;
                aura.transform.localPosition = Vector3.zero;
                aura.transform.localRotation = sourceAura.localRotation;
                aura.transform.localScale = sourceAura.localScale * Mathf.Clamp(size / 0.6f, 0.6f, 1f);
                aura.SetActive(true);
                notes.Add($"green aura x{aura.transform.localScale.x:F3}");
            }
            return string.Join(", ", notes);
        }

        // The model's meshes together, in the root's own space.
        private static bool ModelBounds(GameObject root, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponent<MeshRenderer>() == null) continue;
                var local = filter.sharedMesh.bounds;
                var m = toRoot * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return any;
        }

        // The pickup: the armor set's own mesh and material (never the old items' FSM: it sets GAMESTAGES' gear bools,
        // the rooms' progress).
        private static GameObject MakePickup(string id, string modelName, float size, List<string> done)
        {
            string path = $"{PickupFolder}/Knight_Armor_{id}.prefab";
            string source = Models + modelName + ".fbx";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // Kept as it is when it shows the armor set's mesh (made over, same file, only when it shows something else:
            // the first version of this menu copied the old items, which show a seed now).
            if (existing != null && (fbx == null || ShowsModel(existing, source))) return existing;
            if (fbx == null)
            {
                Debug.LogWarning($"{Tag} Missing {source}: no {id} pickup.");
                return null;
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(ArmorMaterial);
            if (material == null) Debug.LogWarning($"{Tag} Missing {ArmorMaterial}: the {id} keeps the model's own material.");
            Directory.CreateDirectory(PickupFolder);

            var root = new GameObject("Knight_Armor_" + id);
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            foreach (var look in fbx.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = look is SkinnedMeshRenderer skin ? skin.sharedMesh
                    : look.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh == null) continue;
                var part = new GameObject(look.name);
                part.transform.SetParent(model, false);
                // Where it sits in the model (the model's root at the origin).
                var m = fbx.transform.worldToLocalMatrix * look.transform.localToWorldMatrix;
                part.transform.localPosition = m.GetColumn(3);
                part.transform.localRotation = m.rotation;
                part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = material != null
                    ? Enumerable.Repeat(material, Mathf.Max(1, mesh.subMeshCount)).ToArray()
                    : look.sharedMaterials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Centred on the root, its longest side Size metres.
            var bounds = new Bounds();
            bool any = false;
            foreach (var look in model.GetComponentsInChildren<MeshRenderer>())
            {
                var b = look.bounds;
                if (!any) { bounds = b; any = true; }
                else bounds.Encapsulate(b);
            }
            if (any)
            {
                float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                float scale = longest > 0.0001f ? size / longest : 1f;
                model.localScale = Vector3.one * scale;
                model.localPosition = -bounds.center * scale;
            }

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.55f);
            glow.intensity = 1.5f;
            glow.range = 1.5f;
            glow.shadows = LightShadows.None;

            var pickup = root.AddComponent<KnightArmorPickup>();
            var so = new SerializedObject(pickup);
            so.FindProperty("pieceId").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            // Grabbed like a candy, put on by walking over it, in the green aura.
            MakeEdible(root, size, true);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            done.Add("made " + path);
            return saved;
        }

        private static bool ShowsModel(GameObject prefab, string modelPath)
        {
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && AssetDatabase.GetAssetPath(filter.sharedMesh) == modelPath) return true;
            return false;
        }

        private static void MakeSettings(Dictionary<string, GameObject> pickups, List<string> done)
        {
            var settings = AssetDatabase.LoadAssetAtPath<KnightArmorSettings>(SettingsPath);
            if (settings == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
                settings = ScriptableObject.CreateInstance<KnightArmorSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                done.Add("made " + SettingsPath);
            }
            var so = new SerializedObject(settings);

            var pieces = so.FindProperty("pieces");
            if (pieces.arraySize == 0)
            {
                pieces.arraySize = Pieces.Length;
                for (int i = 0; i < Pieces.Length; i++)
                {
                    var p = pieces.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("id").stringValue = Pieces[i].id;
                    p.FindPropertyRelative("armor").floatValue = Pieces[i].armor;
                    p.FindPropertyRelative("stat").intValue = (int)Pieces[i].stat;
                    p.FindPropertyRelative("points").floatValue = Pieces[i].points;
                }
                done.Add("pieces Helmet 10 + Toughness, Chest 20 + Max Health, Bracers 10 + Fist Size, Boots 10 + Move Speed");
            }
            // Empty pickup slots are filled (a re-run after a pickup prefab was made).
            for (int i = 0; i < pieces.arraySize; i++)
            {
                var p = pieces.GetArrayElementAtIndex(i);
                var slot = p.FindPropertyRelative("pickup");
                string id = p.FindPropertyRelative("id").stringValue;
                if (slot.objectReferenceValue == null && pickups.TryGetValue(id, out var prefab) && prefab != null)
                    slot.objectReferenceValue = prefab;
            }

            FillList(so, "weapons", Weapons.Select(n => (Object)AssetDatabase.LoadAssetAtPath<GameObject>(Items + n + ".prefab")), done);
            FillOne(so, "glint", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lana Studio/Hyper Casual FX/Prefabs/Sparkle/Sparkle_ellow.prefab"), done);
            FillOne(so, "foundPuff", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab"), done);
            FillOne(so, "foundSound", Clip("A_magical_glowing.wav"), done);
            FillOne(so, "equipSound", Clip("A_magic_armored_fist.wav"), done);
            FillList(so, "hitSounds", new Object[] { Clip("metal_hit_1.wav"), Clip("metal_hit_2.wav") }, done);
            FillOne(so, "breakSound", Clip("glass_break_1.wav"), done);
            var icon = AssetDatabase.LoadAllAssetsAtPath("Assets/Images/Knight_Helmet_Bar.png").OfType<Sprite>().FirstOrDefault();
            FillOne(so, "icon", icon, done);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        private static void MarkChests(List<string> done)
        {
            foreach (var name in Chests)
            {
                string path = Items + "Chest/" + name + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogWarning($"{Tag} Missing {path} (skipped).");
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponent<KnightArmorChest>() != null) continue;
                    root.AddComponent<KnightArmorChest>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    done.Add(name + " can hold one");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static AudioClip Clip(string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + file);
            if (clip == null) Debug.LogWarning($"{Tag} Missing {Sfx}{file}.");
            return clip;
        }

        private static void FillOne(SerializedObject so, string field, Object value, List<string> done)
        {
            var p = so.FindProperty(field);
            if (p == null || p.objectReferenceValue != null || value == null) return;
            p.objectReferenceValue = value;
            done.Add($"{field} = {value.name}");
        }

        private static void FillList(SerializedObject so, string field, IEnumerable<Object> values, List<string> done)
        {
            var p = so.FindProperty(field);
            if (p == null || p.arraySize > 0) return;
            var list = values.Where(v => v != null).ToArray();
            if (list.Length == 0) return;
            p.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            done.Add($"{field} = {string.Join(", ", list.Select(v => v.name))}");
        }
    }
}
