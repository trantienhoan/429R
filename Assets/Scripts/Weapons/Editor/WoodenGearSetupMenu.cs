using System.Collections.Generic;
using System.Linq;
using Game.Inventory;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Weapons > Set Up Wooden Sword And Shield (user, 2026-12-07: "I want to add a few more, like
    /// wooden sword and wooden shield, a weaker version of legendary sword and shield with no ability like the legendary
    /// has, but can still function and slash and block"). The user's picks: look C (their "Sword" and "Shield" in
    /// Bedroom_Walls.blend on the furniture atlas, Bedroom_Set_1_Mat), found in wooden-furniture drops, the weapon box
    /// (Random_Weapon) and the candy shop; the sword Medium (Power 1.5, Damage 2, Health 45, two hands x1.5), each block
    /// costs the shield 1 health.
    ///
    /// Models: Exports/Weapons_New/Wooden_Gear/export_wooden_gear.py writes Assets/Models/Weapons/Weapon_Wooden_Sword
    /// (.fbx | _Broken.fbx) and Weapon_Wooden_Shield(...) from the .blend (never saving it), lying like the legendary ones.
    /// Each weapon is a copy of Prefabs/Weapon/Hammer_Broom (grab, Gentle Far Grab, Held Swing Limit, WeaponPower, the
    /// wear Health FSM, furniture wear, smoke, sounds) with its own mesh, colliders, grip, numbers and broken pieces, like
    /// the frying pan and bat (PanAndBatSetupMenu). Nothing legendary: no grow, no glow or sparkles, no Air Blade, no
    /// countdown; they wear and break like the other weapons.
    ///   Sword: the legendary sword's grip (on the hilt just above the crossguard, blade along the hand's thumb side).
    ///   Shield: the legendary shield's grip (behind the middle, face forward) and Legendary Gear only for blocking (Grow
    ///   Scale 1, Life Seconds 0, Block Wear 1, a wood knock and a small puff; Sparkles Off When Picked off, or it would
    ///   switch off the break smoke).
    /// Running it again sets everything again (prefabs and items keep their GUIDs). "Wooden Sword And Shield: Take Out"
    /// takes them out of the shop, the weapon box and the wood drops (the prefabs stay).
    /// </summary>
    public static class WoodenGearSetupMenu
    {
        private const string Tag = "[Wooden Gear]";
        private const string BroomPath = "Assets/Prefabs/Weapon/Hammer_Broom.prefab";
        private const string BroomItemPath = "Assets/Data/Inventory/Items/Hammer_Broom.asset";
        private const string BroomBrokenPath = "Assets/Prefabs/Items/Broken_Stuffs/Broom_Broken_Part.prefab";
        private const string ShopPath = "Assets/Data/Shop/Candy Shop.asset";
        private const string RandomWeaponPath = "Assets/Prefabs/Random_Item/Random_Weapon.prefab";
        private const string WoodDropsPath = "Assets/Resources/Wood Weapon Drop Settings.asset";
        private const string AtlasMat = "Assets/Materials/Bedroom_Set_1_Mat.mat";
        private const string BlockSound = "Assets/Audio/SFX/wood_get_hit_1.wav";
        private const string BlockPuff = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";

        // The legendary ones' grips (Pie_Knight_Sword_Legendary / Pie_Knight_Shield_Legendary): the sword held on the
        // hilt this far above the crossguard (0.069 m on a 0.205 m hilt = 0.34 of it), turned (10, 0, 180); the shield
        // 0.085 m behind its middle, turned (0, 270, 0) when its back is +X.
        private const float SwordGripShare = 0.34f;
        private static readonly Vector3 SwordGripTurn = new(10f, 0f, 180f);
        private const float ShieldGripBehind = 0.085f;

        private class Spec
        {
            public string name, display;
            public float power, damage; public int thrownBonus;
            public float health, toughness, mass;
            public bool twoHanded; public float twoHandBoost;
            public int price; public float dropWeight;
            public bool shield;
            public string[] hitSounds = new string[0];
        }

        private static readonly Spec[] Specs =
        {
            // Medium (user's pick): a normal enemy at 6/10/14 m/s takes 4/4/6 (the legendary sword 6/9/9, the bat 4/6/6).
            new Spec { name = "Weapon_Wooden_Sword", display = "Wooden Sword", power = 1.5f, damage = 2f, thrownBonus = 1,
                health = 45f, toughness = 4f, mass = 500f, twoHanded = true, twoHandBoost = 1.5f, price = 14, dropWeight = 20f,
                hitSounds = new[] { "Assets/Audio/SFX/bat_hit_1.wav", "Assets/Audio/SFX/bat_hit_2.wav", "Assets/Audio/SFX/bat_hit_3.wav" } },
            // Hits like the legendary shield (Power 1, Damage 1); 40 health = about 40 blocks, fewer with hard knocks.
            new Spec { name = "Weapon_Wooden_Shield", display = "Wooden Shield", power = 1f, damage = 1f, thrownBonus = 1,
                health = 40f, toughness = 4f, mass = 500f, twoHanded = false, price = 12, dropWeight = 15f, shield = true,
                hitSounds = new[] { "Assets/Audio/SFX/wood_get_hit_1.wav", "Assets/Audio/SFX/wood_get_hit_2.wav" } },
        };

        [MenuItem("Tools/429 Game/Weapons/Set Up Wooden Sword And Shield")]
        public static void Run()
        {
            var notes = new List<string>();
            var items = new List<ItemDefinition>();
            // (Their new shapes, "46 New Wooden Sword And Shield", step aside and come back at the end.)
            bool newLook = ThemeNewWoodenGearMenu.IsOn;
            if (newLook) ThemeNewWoodenGearMenu.Off();
            foreach (var s in Specs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(s.name)) == null)
                {
                    notes.Add($"{s.name}: NO MODEL at {ModelPath(s.name)} (run Exports/Weapons_New/Wooden_Gear/export_wooden_gear.py)");
                    continue;
                }
                var broken = MakeBroken(s, notes);
                var prefab = MakeWeapon(s, broken, notes);
                var item = MakeItem(s, prefab, notes);
                if (item != null) items.Add(item);
            }
            SetShop(items, true, notes);
            SetRandomWeapon(items.Select(i => i.WorldPrefab).ToList(), true, notes);
            SetWoodDrops(true, notes);
            InventorySetupMenu.EnsureAssets();
            AssetDatabase.SaveAssets();
            if (newLook) notes.Add(ThemeNewWoodenGearMenu.Build());
            Debug.Log(Tag + " " + string.Join(" | ", notes));
        }

        [MenuItem("Tools/429 Game/Weapons/Set Up Wooden Sword And Shield", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Tools/429 Game/Weapons/Wooden Sword And Shield: Take Out")]
        private static void TakeOut()
        {
            var notes = new List<string>();
            var items = Specs.Select(s => AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemPath(s.name))).Where(i => i != null).ToList();
            SetShop(items, false, notes);
            SetRandomWeapon(Specs.Select(s => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(s.name))).Where(p => p != null).ToList(), false, notes);
            SetWoodDrops(false, notes);
            AssetDatabase.SaveAssets();
            Debug.Log(Tag + " Taken out (the prefabs and items stay): " + string.Join(" | ", notes));
        }

        [MenuItem("Tools/429 Game/Weapons/Wooden Sword And Shield: Take Out", true)]
        private static bool CanTakeOut() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static string ModelPath(string name) => $"Assets/Models/Weapons/{name}.fbx";
        private static string PrefabPath(string name) => $"Assets/Prefabs/Weapon/{name}.prefab";
        private static string ItemPath(string name) => $"Assets/Data/Inventory/Items/{name}.asset";

        private static T CopyOnce<T>(string from, string to) where T : Object
        {
            if (AssetDatabase.LoadAssetAtPath<T>(to) == null) AssetDatabase.CopyAsset(from, to);
            return AssetDatabase.LoadAssetAtPath<T>(to);
        }

        private static Bounds Fit(Vector3[] points, System.Func<Vector3, bool> keep)
        {
            var b = new Bounds();
            bool first = true;
            foreach (var p in points)
            {
                if (!keep(p)) continue;
                if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                else b.Encapsulate(p);
            }
            return b;
        }

        // ---- broken pieces: the broom's (its root FSM picks a crack sound; each piece falls, shrinks and goes)

        private static GameObject MakeBroken(Spec s, List<string> notes)
        {
            string path = $"Assets/Prefabs/Items/Broken_Stuffs/{s.name}_Broken_Part.prefab";
            CopyOnce<GameObject>(BroomBrokenPath, path);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Weapons/{s.name}_Broken.fbx");
            if (model == null)
            {
                notes.Add($"{s.name}_Broken: NO MODEL (the broom's pieces kept)");
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AtlasMat);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var template = root.transform.Cast<Transform>().FirstOrDefault(t => t.GetComponent<MeshFilter>() != null);
                var made = new List<GameObject>();
                foreach (var src in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    // Again: the piece made last time is used again, the broom's template only the first time.
                    var have = root.transform.Find(src.name);
                    var go = have != null ? have.gameObject : Object.Instantiate(template.gameObject, root.transform);
                    go.name = src.name;
                    go.transform.localPosition = model.transform.InverseTransformPoint(src.transform.position);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    go.GetComponent<MeshFilter>().sharedMesh = src.sharedMesh;
                    go.GetComponent<MeshRenderer>().sharedMaterials = new[] { mat };
                    var box = go.GetComponent<BoxCollider>();
                    box.center = src.sharedMesh.bounds.center;
                    box.size = Vector3.Max(src.sharedMesh.bounds.size, Vector3.one * 0.02f);
                    var rb = go.GetComponent<Rigidbody>();
                    if (rb != null) rb.mass = 1f;
                    made.Add(go);
                }
                foreach (var old in root.transform.Cast<Transform>().Where(t => t.GetComponent<MeshFilter>() != null && !made.Contains(t.gameObject)).ToList())
                    Object.DestroyImmediate(old.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                notes.Add($"{s.name}_Broken_Part: {made.Count} pieces");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // ---- the weapon: the broom with its own look, colliders, grip and numbers

        private static GameObject MakeWeapon(Spec s, GameObject broken, List<string> notes)
        {
            string path = PrefabPath(s.name);
            CopyOnce<GameObject>(BroomPath, path);
            var mesh = AssetDatabase.LoadAllAssetsAtPath(ModelPath(s.name)).OfType<Mesh>().First();
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.name = s.name;
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials = new[] { AssetDatabase.LoadAssetAtPath<Material>(AtlasMat) };

                var v = mesh.vertices;
                var boxes = root.GetComponents<BoxCollider>().Where(b => !b.isTrigger).ToArray();
                var attach = root.transform.Find("Attach");
                Vector3 smokeAt;
                string grip;
                if (!s.shield)
                {
                    // The sword lies blade down (-Y), hilt up, the crossguard (its widest row) along Z.
                    float wide = v.Max(p => Mathf.Abs(p.z));
                    var guardRows = v.Where(p => Mathf.Abs(p.z) > wide * 0.8f).ToArray();
                    float guardLow = guardRows.Min(p => p.y), guardHigh = guardRows.Max(p => p.y);
                    float top = v.Max(p => p.y);
                    var blade = Fit(v, p => p.y < guardLow);
                    var hilt = Fit(v, p => p.y >= guardLow);
                    boxes[0].center = blade.center; boxes[0].size = Vector3.Max(blade.size, Vector3.one * 0.03f);
                    boxes[1].center = hilt.center; boxes[1].size = Vector3.Max(hilt.size, Vector3.one * 0.03f);
                    var handle = Fit(v, p => p.y > guardHigh);
                    attach.localPosition = new Vector3(handle.center.x, guardHigh + (top - guardHigh) * SwordGripShare, handle.center.z);
                    attach.localRotation = Quaternion.Euler(SwordGripTurn);
                    smokeAt = blade.center;
                    grip = $"grip {attach.localPosition.y:0.000} m up (crossguard {guardLow:0.000}..{guardHigh:0.000}, hilt top {top:0.000}), blade {blade.size.y:0.00} m";
                }
                else
                {
                    // The shield stands in Y/Z; its grip bar sticks out behind (the side reaching furthest), the boss in front.
                    float back = Mathf.Sign(v.Max(p => p.x) + v.Min(p => p.x));
                    if (back == 0f) back = 1f;
                    float discBack = v.Where(p => new Vector2(p.y, p.z).magnitude > 0.15f).Max(p => p.x * back);
                    var face = Fit(v, p => p.x * back <= discBack + 0.003f);
                    var bar = Fit(v, p => p.x * back > discBack + 0.003f);
                    boxes[0].center = face.center; boxes[0].size = Vector3.Max(face.size, Vector3.one * 0.03f);
                    if (bar.size != Vector3.zero) { boxes[1].center = bar.center; boxes[1].size = Vector3.Max(bar.size, Vector3.one * 0.02f); }
                    else { Object.DestroyImmediate(boxes[1]); }
                    attach.localPosition = new Vector3(face.center.x + back * ShieldGripBehind, face.center.y, face.center.z);
                    attach.localRotation = Quaternion.Euler(0f, back > 0f ? 270f : 90f, 0f);
                    smokeAt = face.center;
                    grip = $"grip {ShieldGripBehind} m behind ({(back > 0 ? "+X" : "-X")}), face {face.size.y:0.00} x {face.size.z:0.00} m";
                }
                attach.localScale = Vector3.one;
                GripInTheFistMenu.IntoTheFist(root.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>());

                var smoke = root.transform.Find("Smoke_Blast");
                if (smoke != null) smoke.localPosition = smokeAt;

                // Its broken pieces.
                var spot = root.transform.Find("Broom_Broken_Part_Pos") ?? root.transform.Find(s.name + "_Broken_Part_Pos");
                spot.name = s.name + "_Broken_Part_Pos";
                foreach (var fsm in spot.GetComponents<PlayMakerFSM>())
                {
                    if (!fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                    foreach (var st in fsm.FsmStates)
                    {
                        st.LoadActions();
                        bool edit = false;
                        foreach (var make in st.Actions.OfType<CreateObject>()) { make.gameObject.Value = broken; edit = true; }
                        if (edit) st.SaveActions();
                    }
                }

                // Numbers.
                var wp = new SerializedObject(root.GetComponent<Game.Combat.WeaponPower>());
                wp.FindProperty("power").floatValue = s.power;
                wp.FindProperty("damage").floatValue = s.damage;
                wp.FindProperty("thrownBonus").intValue = s.thrownBonus;
                wp.FindProperty("stunSeconds").floatValue = 0f;
                wp.FindProperty("knockBackTimes").floatValue = 0f;
                var sounds = wp.FindProperty("hitSounds");
                sounds.arraySize = s.hitSounds.Length;
                for (int k = 0; k < s.hitSounds.Length; k++)
                    sounds.GetArrayElementAtIndex(k).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(s.hitSounds[k]);
                wp.ApplyModifiedPropertiesWithoutUndo();
                foreach (var fsm in root.GetComponents<PlayMakerFSM>())
                    if (fsm.FsmName == "Health") SetFsmFloat(fsm, "health", s.health);
                var hits = new SerializedObject(root.GetComponent<Game.Combat.EnemyHitDamage>());
                hits.FindProperty("toughness").floatValue = s.toughness;
                hits.ApplyModifiedPropertiesWithoutUndo();
                root.GetComponent<Rigidbody>().mass = s.mass;
                var two = root.GetComponent<Game.Weapons.TwoHandedGrip>();
                if (!s.twoHanded && two != null) Object.DestroyImmediate(two);
                else if (s.twoHanded)
                {
                    if (two == null) two = root.AddComponent<Game.Weapons.TwoHandedGrip>();
                    var t = new SerializedObject(two);
                    t.FindProperty("damageBoost").floatValue = s.twoHandBoost;
                    t.ApplyModifiedPropertiesWithoutUndo();
                }

                // The shield blocks (Legendary Gear without the legendary: no grow, no countdown, wears per block).
                var gear = root.GetComponent<Game.Weapons.LegendaryGear>();
                if (s.shield)
                {
                    if (gear == null) gear = root.AddComponent<Game.Weapons.LegendaryGear>();
                    var g = new SerializedObject(gear);
                    g.FindProperty("growScale").floatValue = 1f;
                    g.FindProperty("showWhileBig").arraySize = 0;
                    g.FindProperty("growSound").objectReferenceValue = null;
                    g.FindProperty("sparklesOffWhenPicked").boolValue = false;
                    g.FindProperty("blocks").boolValue = true;
                    g.FindProperty("blockMargin").floatValue = 12f;
                    g.FindProperty("blockSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(BlockSound);
                    g.FindProperty("blockEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BlockPuff);
                    g.FindProperty("blockEffectSize").floatValue = 0.35f;
                    g.FindProperty("sparksWhenHit").boolValue = false;
                    g.FindProperty("blockWear").floatValue = 1f;
                    g.FindProperty("lifeSeconds").floatValue = 0f;
                    g.FindProperty("candies").arraySize = 0;
                    g.FindProperty("poofEffect").objectReferenceValue = null;
                    g.FindProperty("poofSound").objectReferenceValue = null;
                    g.ApplyModifiedPropertiesWithoutUndo();
                }
                else if (gear != null) Object.DestroyImmediate(gear);

                PrefabUtility.SaveAsPrefabAsset(root, path);
                notes.Add($"{s.name}: power {s.power}, damage {s.damage}, health {s.health}, {(s.twoHanded ? "two hands x" + s.twoHandBoost : "one hand")}" +
                          (s.shield ? ", blocks (1 health each)" : "") + ", " + grip);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void SetFsmFloat(PlayMakerFSM fsm, string name, float value)
        {
            var so = new SerializedObject(fsm);
            var floats = so.FindProperty("fsm.variables.floatVariables");
            for (int i = 0; floats != null && i < floats.arraySize; i++)
            {
                var v = floats.GetArrayElementAtIndex(i);
                if (v.FindPropertyRelative("name").stringValue == name) v.FindPropertyRelative("value").floatValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- the item (inventory, shop), with an icon drawn from the prefab

        private static ItemDefinition MakeItem(Spec s, GameObject prefab, List<string> notes)
        {
            string path = ItemPath(s.name);
            var item = CopyOnce<ItemDefinition>(BroomItemPath, path);
            var so = new SerializedObject(item);
            so.FindProperty("id").stringValue = s.name;
            so.FindProperty("displayName").stringValue = s.display;
            so.FindProperty("worldPrefab").objectReferenceValue = prefab;
            so.FindProperty("icon").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            bool drawn = PrefabIconMaker.MakeNow(prefab, item);
            if (!drawn) PrefabIconMaker.Queue(prefab, item);
            notes.Add($"item {s.display}{(drawn ? " + icon" : " (icon queued)")}");
            return item;
        }

        private static void SetShop(List<ItemDefinition> items, bool add, List<string> notes)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ShopPath);
            var so = new SerializedObject(shop);
            var list = so.FindProperty("entries");
            foreach (var item in items)
            {
                var spec = Specs.First(x => x.name == item.name);
                int at = -1;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue == item) at = i;
                if (!add)
                {
                    if (at >= 0) list.DeleteArrayElementAtIndex(at);
                    notes.Add($"shop: {spec.display} {(at >= 0 ? "out" : "was not in")}");
                    continue;
                }
                if (at < 0) { at = list.arraySize; list.arraySize++; }
                var e = list.GetArrayElementAtIndex(at);
                e.FindPropertyRelative("item").objectReferenceValue = item;
                e.FindPropertyRelative("price").intValue = spec.price;
                e.FindPropertyRelative("stock").intValue = 0;
                notes.Add($"shop: {spec.display} {spec.price} candies");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shop);
        }

        // The weapon box picks from its FSM's array variable "WeaponArray" (its saved variables).
        private static void SetRandomWeapon(List<GameObject> prefabs, bool add, List<string> notes)
        {
            var root = PrefabUtility.LoadPrefabContents(RandomWeaponPath);
            try
            {
                foreach (var fsm in root.GetComponents<PlayMakerFSM>())
                {
                    var so = new SerializedObject(fsm);
                    var arrays = so.FindProperty("fsm.variables.arrayVariables");
                    for (int i = 0; arrays != null && i < arrays.arraySize; i++)
                    {
                        var v = arrays.GetArrayElementAtIndex(i);
                        if (v.FindPropertyRelative("name").stringValue != "WeaponArray") continue;
                        var refs = v.FindPropertyRelative("objectReferences");
                        for (int k = refs.arraySize - 1; k >= 0; k--)
                        {
                            var have = refs.GetArrayElementAtIndex(k).objectReferenceValue;
                            if (have != null && prefabs.Contains(have)) refs.DeleteArrayElementAtIndex(k);
                        }
                        if (add)
                        {
                            foreach (var p in prefabs)
                            {
                                refs.arraySize++;
                                refs.GetArrayElementAtIndex(refs.arraySize - 1).objectReferenceValue = p;
                            }
                        }
                        notes.Add($"weapon box: {refs.arraySize} weapons");
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, RandomWeaponPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Wooden furniture drops (Resources/Wood Weapon Drop Settings): the bat 45, broom 40, tool hammer 15, and these
        // (sword 20, shield 15). Set Up Wood Weapon Drops (WoodWeaponDropsMenu) holds the same rows.
        private static void SetWoodDrops(bool add, List<string> notes)
        {
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(WoodDropsPath);
            if (settings == null) { notes.Add("wood drops: NO settings"); return; }
            var so = new SerializedObject(settings);
            var list = so.FindProperty("weapons");
            foreach (var s in Specs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(s.name));
                if (prefab == null) continue;
                int at = -1;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).FindPropertyRelative("weapon").objectReferenceValue == prefab) at = i;
                if (!add)
                {
                    if (at >= 0) list.DeleteArrayElementAtIndex(at);
                    continue;
                }
                if (at < 0) { at = list.arraySize; list.arraySize++; }
                var row = list.GetArrayElementAtIndex(at);
                row.FindPropertyRelative("weapon").objectReferenceValue = prefab;
                row.FindPropertyRelative("weight").floatValue = s.dropWeight;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            var rows = new List<string>();
            for (int i = 0; i < list.arraySize; i++)
            {
                var row = list.GetArrayElementAtIndex(i);
                var w = row.FindPropertyRelative("weapon").objectReferenceValue;
                rows.Add((w != null ? w.name : "none") + " " + row.FindPropertyRelative("weight").floatValue);
            }
            notes.Add("wood drops: " + string.Join(", ", rows));
        }
    }
}
