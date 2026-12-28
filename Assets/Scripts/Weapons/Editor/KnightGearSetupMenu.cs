using System.Collections.Generic;
using Game.Combat;
using Game.Inventory;
using Game.Shopping;
using Game.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>Menu commands for the knight's legendary sword and shield and for bullets (Tools > 429 Game > Weapons).</summary>
    public static class KnightGearSetupMenu
    {
        private const string SwordToken = "Assets/Prefabs/Items/Pie_Knight_Sword.prefab";
        private const string ShieldToken = "Assets/Prefabs/Items/Pie_Knight_Shield.prefab";
        private const string SwordPath = "Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab";
        private const string ShieldPath = "Assets/Prefabs/Items/Pie_Knight_Shield_Legendary.prefab";
        private const int Price = 100;
        // How often each comes up against the other legendary specials (equal). How often a legendary comes up at all is
        // the catalog's Legendary Chance (10%, 50% in the boss fight).
        private const float Chance = 1f;
        private const float BossChance = 1f;

        private const string PoofEffect = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string BlockEffect = "Assets/Lana Studio/Hyper Casual FX/Prefabs/Confetti/Hit_Blast.prefab";
        private const string PoofSound = "Assets/Audio/SFX/bubble_pop_1.wav";
        private const string BlockSound = "Assets/Audio/SFX/metal_object_hit_1.wav";
        private const string GrowSound = "Assets/Audio/SFX/whoosh.wav";
        private const string CandyFolder = "Assets/Prefabs/Items/Breakable";

        // The legendary sword hits like nothing else: its best hit does 12 (a fist's does 5, a hammer's 8).
        private const float SwordPower = 2.5f;
        // (3 since the whole-number damage.)
        private const float SwordDamage = 3f;
        // A shield bash is a medium hit.
        private const float ShieldDamage = 0.8f;
        // They don't wear out; their time limit is what ends them.
        private const float Unbreakable = 99999f;

        private static readonly string[] Bullets =
        {
            "Assets/Prefabs/Weapon/Elon_Bullet.prefab",
            "Assets/Prefabs/Weapon/Bus_Boong_Bullet.prefab",
            "Assets/Prefabs/Weapon/Boong_Skull_Bullet.prefab",
        };

        /// <summary>
        /// Makes the shop's legendary sword and shield: variants of the knight's gear tokens (Pie_Knight_Sword/Shield,
        /// which the chests still use as gear pick-ups) that are real weapons. Picked up, not collected; hold the trigger
        /// to grow them to twice the size; unbreakable, but they turn into candies 210 s after they're first picked up;
        /// the sword hits hardest of all, the shield blocks. Then lists both as rare legendary special offers for 100 each.
        /// Running it again updates them.
        /// </summary>
        [MenuItem("Tools/429 Game/Weapons/Make Legendary Knight Gear")]
        public static void MakeLegendaryKnightGear()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogError("[Knight Gear] Close the prefab you're editing (Prefab Mode) first, then run it again.");
                return;
            }

            var notes = new List<string>();
            if (!MakeVariant(SwordToken, SwordPath, SetUpSword, notes) | !MakeVariant(ShieldToken, ShieldPath, SetUpShield, notes))
            {
                Debug.LogError("[Knight Gear] " + string.Join("; ", notes));
                return;
            }

            var sword = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
            var shield = AssetDatabase.LoadAssetAtPath<GameObject>(ShieldPath);
            var swordItem = MakeItem(sword, "Knight Sword");
            var shieldItem = MakeItem(shield, "Knight Shield");

            var catalog = FindCatalog();
            if (catalog != null)
            {
                bool changed = catalog.EditorSetSpecial(swordItem, Price, Chance, BossChance, true) |
                              catalog.EditorSetSpecial(shieldItem, Price, Chance, BossChance, true);
                if (changed)
                {
                    EditorUtility.SetDirty(catalog);
                    notes.Add($"both are legendary special offers in '{catalog.name}' for {Price}");
                }
            }
            else notes.Add("WARNING: no shop catalog found, add them to the specials by hand");

            InventorySetupMenu.EnsureAssets();
            Selection.activeObject = sword;
            Debug.Log("[Knight Gear] Done: " + string.Join("; ", notes) + ".");
        }

        [MenuItem("Tools/429 Game/Weapons/Make Legendary Knight Gear", true)]
        [MenuItem("Tools/429 Game/Weapons/Fix Legendary Gear Grip", true)]
        private static bool CanMakeLegendaryKnightGear()
        {
            return !EditorApplication.isPlaying;
        }

        // User 2026-11-26: "The sword and shield behave weird, hard to use, check their attach and collider." They kept
        // the gear tokens' body: 999 kg with its centre of mass set 4.2 m off (below the sword, above the shield), so the
        // hand's velocity tracking turned them round that far point: they swung, lagged and overshot. Now as the bat,
        // broom and pan: 500 kg, the centre of mass worked out from the colliders. (The tokens themselves keep theirs.)
        private const float WeaponMass = 500f;
        // The shield's front (the clover, its -X) faced the hand's side: pointed at an enemy, the hand held it edge-on.
        // Now the front faces where the hand points (the knuckles), its top up.
        // Where the fist holds them (measured in Play with both hands, 2026-12-27; docs/429-arsenal-and-grips-progress.md).
        // The sword: the middle of the free handle, between the guard's collar (y 0.32) and the pommel (0.42); its blade leans
        // forward of the hand's up as it always did. The shield had nothing to hold: a bar behind its middle, this far off its
        // back, so the knuckles clear it.
        private static readonly Vector3 SwordHandle = new(0.008f, 0.372f, 0f);
        private const float SwordLean = 10.2f;
        private const float ShieldBarGap = 0.065f;
        // Both alike, in either hand: the palm from the controller's own point, and how closed the hand is.
        private static readonly Vector3 Palm = new(0f, 0.02f, -0.077f);
        private const float Closed = 0.85f;
        private const string ShieldBar = "Grip Bar", ShieldBarPath = "Assets/Models/Knight_Armors/Pie_Knight_Shield_Bar.asset";

        /// <summary>Tools > 429 Game > Weapons > Fix Legendary Gear Grip: only the body and grip fixes (re-runnable).</summary>
        [MenuItem("Tools/429 Game/Weapons/Fix Legendary Gear Grip")]
        public static void FixLegendaryGearGrip()
        {
            var notes = new List<string>();
            foreach (var (path, shield) in new[] { (SwordPath, false), (ShieldPath, true) })
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    notes.Add($"no {path}");
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    string note = root.name + ": " + FixBody(root);
                    note += ", " + (shield ? FixShieldGrip(root) : FixSwordGrip(root));
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    notes.Add(note);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log("[Knight Gear] Grip fixed: " + string.Join("; ", notes) + ". Prefabs only.");
        }

        private static string FixBody(GameObject root)
        {
            var body = root.GetComponent<Rigidbody>();
            if (body == null) return "no body";
            var so = new SerializedObject(body);
            so.FindProperty("m_Mass").floatValue = WeaponMass;
            so.FindProperty("m_ImplicitCom").boolValue = true;
            so.FindProperty("m_ImplicitTensor").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return $"{WeaponMass} kg, centre of mass from its colliders";
        }

        private static string FixSwordGrip(GameObject root)
        {
            var grab = root.GetComponent<XRGrabInteractable>();
            var attach = grab != null ? grab.attachTransform : null;
            if (attach == null || attach.parent != root.transform) return "no grip (unchanged)";
            // The hand's up is the blade's way (-Y), its front the edge (+Z), which is a chop's way.
            attach.SetLocalPositionAndRotation(SwordHandle, Quaternion.Euler(SwordLean, 0f, 180f));
            HoldByHandle(root, Vector3.down);
            // The other hand holds it right where it is. (Moved onto the nearest collider, and the handle has none, a hand
            // under the first one had the guard over it instead: the sword turned upside down.)
            grab.snapToColliderVolume = false;
            // One hand lets go: the other has it by the handle too, not wherever it took hold.
            if (root.TryGetComponent(out TwoHandedGrip two))
            {
                var settings = new SerializedObject(two);
                settings.FindProperty("keepGripWhenOneLetsGo").boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            return $"grip in the middle of its handle, blade {SwordLean} degrees forward";
        }

        private static void HoldByHandle(GameObject root, Vector3 thumbSide)
        {
            // (XR Interaction's own, which it adds itself to a thing without one; the sword has it from Two Handed Grip.)
            if (!root.TryGetComponent(out XRGeneralGrabTransformer _)) root.AddComponent<XRGeneralGrabTransformer>();
            if (!root.TryGetComponent(out HandOnHandle hold)) hold = root.AddComponent<HandOnHandle>();
            var settings = new SerializedObject(hold);
            settings.FindProperty("thumbSide").vector3Value = thumbSide;
            settings.FindProperty("palm").vector3Value = Palm;
            settings.FindProperty("closed").floatValue = Closed;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string FixShieldGrip(GameObject root)
        {
            var grab = root.GetComponent<XRGrabInteractable>();
            var attach = grab != null ? grab.attachTransform : null;
            var shield = root.transform.Find("Pie_Knight_Shield");
            var box = shield != null ? shield.GetComponent<BoxCollider>() : null;
            if (attach == null || attach.parent != root.transform || box == null) return "no grip or shield collider (grip unchanged)";
            // The shield's back (its +X side) behind its middle, in the root's space.
            var toRoot = root.transform.worldToLocalMatrix * box.transform.localToWorldMatrix;
            var mid = toRoot.MultiplyPoint3x4(box.center);
            var plate = shield.GetComponent<MeshFilter>().sharedMesh;
            float back = BackAt(plate, toRoot, mid);
            attach.localPosition = new Vector3(back + ShieldBarGap, mid.y, mid.z);
            attach.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            HoldByHandle(root, Vector3.up);
            return $"grip {ShieldBarGap * 100f:F1} cm behind its back, on {MakeBar(root, shield, plate, toRoot, attach.localPosition)}";
        }

        // The plate's surface straight behind a point of it (+X).
        private static float BackAt(Mesh mesh, Matrix4x4 toRoot, Vector3 at)
        {
            var points = mesh.vertices;
            var corners = mesh.triangles;
            float back = float.MinValue;
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = toRoot.MultiplyPoint3x4(points[corners[i]]), b = toRoot.MultiplyPoint3x4(points[corners[i + 1]]),
                        c = toRoot.MultiplyPoint3x4(points[corners[i + 2]]);
                float area = (b.y - a.y) * (c.z - a.z) - (c.y - a.y) * (b.z - a.z);
                if (Mathf.Abs(area) < 1e-9f) continue;
                float u = ((at.y - a.y) * (c.z - a.z) - (c.y - a.y) * (at.z - a.z)) / area;
                float v = ((b.y - a.y) * (at.z - a.z) - (at.y - a.y) * (b.z - a.z)) / area;
                if (u >= 0f && v >= 0f && u + v <= 1f) back = Mathf.Max(back, a.x + u * (b.x - a.x) + v * (c.x - a.x));
            }
            return back;
        }

        // What the hand holds the shield by: an upright bar with an arm to the plate at each end, one closed piece of 14 quads, in
        // the leather of the sword's handle (the same material). It goes and breaks with the plate it's on, and has no collider.
        private static string MakeBar(GameObject root, Transform shield, Mesh plate, Matrix4x4 toRoot, Vector3 at)
        {
            const float half = 0.1f, thick = 0.024f, wide = 0.032f;
            // (The arms go this far into the plate, which isn't flat.)
            const float into = 0.008f;
            float front = at.x - thick * 0.5f, behind = at.x + thick * 0.5f, z = wide * 0.5f;
            float BackOf(float y) => BackAt(plate, toRoot, new Vector3(0f, at.y + y, at.z)) - into;
            float top = BackOf(half - thick * 0.5f), low = BackOf(-half + thick * 0.5f);
            // The C seen from its side (x, y), round it.
            var c = new[]
            {
                new Vector2(low, -half), new Vector2(behind, -half), new Vector2(behind, half), new Vector2(top, half),
                new Vector2(top, half - thick), new Vector2(front, half - thick), new Vector2(front, -half + thick), new Vector2(low, -half + thick),
            };
            var leather = Leather();
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var corners = new List<int>();
            var toShield = shield.worldToLocalMatrix * root.transform.localToWorldMatrix;
            void Quad(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(q - p, r - p), outward) < 0f) (q, s) = (s, q);
                int n = points.Count;
                foreach (var corner in new[] { p, q, r, s }) points.Add(toShield.MultiplyPoint3x4(new Vector3(corner.x, at.y + corner.y, at.z + corner.z)));
                uvs.Add(new Vector2(leather.xMin, leather.yMin));
                uvs.Add(new Vector2(leather.xMin, leather.yMax));
                uvs.Add(new Vector2(leather.xMax, leather.yMax));
                uvs.Add(new Vector2(leather.xMax, leather.yMin));
                corners.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            for (int i = 0; i < c.Length; i++)
            {
                Vector2 a = c[i], b = c[(i + 1) % c.Length], along = b - a;
                // (Counter-clockwise: outside is to the right of the way round.)
                Quad(new Vector3(a.x, a.y, -z), new Vector3(b.x, b.y, -z), new Vector3(b.x, b.y, z), new Vector3(a.x, a.y, z), new Vector3(along.y, -along.x, 0f));
            }
            foreach (float side in new[] { -z, z })
            {
                Vector3 P(int i) => new(c[i].x, c[i].y, side);
                foreach (var (a, b, d, e) in new[] { (0, 1, 6, 7), (1, 2, 5, 6), (2, 3, 4, 5) })
                    Quad(P(a), P(b), P(d), P(e), new Vector3(0f, 0f, side));
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShieldBarPath);
            bool made = mesh == null;
            if (made) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Pie_Knight_Shield_Bar";
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(corners, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(mesh, ShieldBarPath);
            else EditorUtility.SetDirty(mesh);

            var bar = shield.Find(ShieldBar);
            if (bar == null)
            {
                bar = new GameObject(ShieldBar, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                bar.SetParent(shield, false);
                bar.gameObject.layer = shield.gameObject.layer;
            }
            bar.GetComponent<MeshFilter>().sharedMesh = mesh;
            var look = bar.GetComponent<MeshRenderer>();
            var plateLook = shield.GetComponent<MeshRenderer>();
            look.sharedMaterials = new[] { plateLook.sharedMaterial };
            look.shadowCastingMode = plateLook.shadowCastingMode;
            look.receiveShadows = plateLook.receiveShadows;
            return $"a bar of {points.Count / 4} faces";
        }

        // Where the sword's handle is on the picture both share: the faces of its free part.
        private static Rect Leather()
        {
            var sword = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
            var mesh = sword.transform.Find("Sword").GetComponent<MeshFilter>().sharedMesh;
            var points = mesh.vertices;
            var uv = mesh.uv;
            var corners = mesh.triangles;
            float most = 0f;
            var best = new Rect(0f, 0f, 0f, 0f);
            for (int i = 0; i < corners.Length; i += 3)
            {
                Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]];
                if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) < 0.3f || Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > 0.43f) continue;
                float area = Vector3.Cross(b - a, c - a).sqrMagnitude;
                if (area <= most) continue;
                most = area;
                // Round the middle of its biggest face, so nothing beside it comes in.
                Vector2 ua = uv[corners[i]], ub = uv[corners[i + 1]], uc = uv[corners[i + 2]], mid = (ua + ub + uc) / 3f;
                var size = (Vector2.Max(ua, Vector2.Max(ub, uc)) - Vector2.Min(ua, Vector2.Min(ub, uc))) * 0.3f;
                best = new Rect(mid - size * 0.5f, size);
            }
            return best;
        }

        /// <summary>
        /// Adds Ignore Shooter to the guns' bullets, so a bullet appearing against its gun doesn't knock the gun out of
        /// place in the hand.
        /// </summary>
        [MenuItem("Tools/429 Game/Weapons/Stop Bullets Hitting Their Gun")]
        public static void StopBulletsHittingTheirGun()
        {
            var done = new List<string>();
            foreach (var path in Bullets)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponent<IgnoreShooter>() != null) continue;
                    root.AddComponent<IgnoreShooter>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    done.Add(root.name);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            Debug.Log(done.Count > 0 ? $"[Bullets] Ignore Shooter added to {string.Join(", ", done)}." : "[Bullets] Every bullet already has Ignore Shooter.");
        }

        // A variant of the gear token, made once, then set up (again) in place.
        private static bool MakeVariant(string tokenPath, string path, System.Action<GameObject> setUp, List<string> notes)
        {
            var token = AssetDatabase.LoadAssetAtPath<GameObject>(tokenPath);
            if (token == null)
            {
                notes.Add($"'{tokenPath}' is missing");
                return false;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                // Built in a preview scene, so the open scene isn't touched.
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var copy = (GameObject)PrefabUtility.InstantiatePrefab(token, scene);
                    PrefabUtility.SaveAsPrefabAsset(copy, path);
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
                notes.Add($"made '{path}'");
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                SetUpCommon(root);
                setUp(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return true;
        }

        // A weapon, not a gear pick-up: grabbable, not collected on touch, falls like other things, never breaks, and its
        // trigger no longer swaps models (Legendary Gear grows it instead).
        private static void SetUpCommon(GameObject root)
        {
            root.tag = "Weapon";
            var grab = root.GetComponent<XRGrabInteractable>();
            grab.enabled = true;
            var serialized = new SerializedObject(grab);
            foreach (var events in new[] { "m_Activated", "m_Deactivated" })
            {
                var calls = serialized.FindProperty(events + ".m_PersistentCalls.m_Calls");
                for (int i = 0; i < calls.arraySize; i++)
                    calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_CallState").intValue = 0; // Off
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (var fsm in root.GetComponents<PlayMakerFSM>())
            {
                // The token's "picked up = collected" FSM (it sets the GAMESTAGES gear and shrinks away).
                if (fsm.FsmName == "Rotate and Wait") fsm.enabled = false;
                if (fsm.FsmName == "Health")
                {
                    var health = fsm.FsmVariables.FindFsmFloat("health");
                    if (health != null) health.Value = Unbreakable;
                }
            }

            var body = root.GetComponent<Rigidbody>();
            body.isKinematic = false;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            FixBody(root);

            if (!root.TryGetComponent(out LegendaryGear gear)) gear = root.AddComponent<LegendaryGear>();
            var settings = new SerializedObject(gear);
            SetArray(settings.FindProperty("candies"), Candies());
            settings.FindProperty("poofEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PoofEffect);
            settings.FindProperty("poofSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(PoofSound);
            settings.FindProperty("growSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(GrowSound);
            settings.FindProperty("growSeconds").floatValue = 0.4f;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // The small sword shows; the big copy's mesh and collider are switched off, leaving its glow and light to show
        // while the sword is big.
        private static void SetUpSword(GameObject root)
        {
            var big = root.transform.Find("Pie_Knight_Sword");
            big.gameObject.SetActive(false);
            foreach (var renderer in big.GetComponents<Renderer>()) renderer.enabled = false;
            foreach (var collider in big.GetComponents<Collider>()) collider.enabled = false;

            SetWeaponPower(root, SwordPower, SwordDamage);
            var settings = new SerializedObject(root.GetComponent<LegendaryGear>());
            SetArray(settings.FindProperty("showWhileBig"), new Object[] { big.gameObject });
            settings.FindProperty("blocks").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            FixSwordGrip(root);
            FixSwordPickUp(root);
        }

        /// <summary>
        /// The legendary sword is picked up only by a hand right at it (0.25 m), never pulled over from afar (boss balance
        /// plan, 2026-12-26). The ordinary swords still come to the hand.
        /// </summary>
        [MenuItem("Tools/429 Game/Weapons/Legendary Sword Only From Near")]
        public static void LegendarySwordOnlyFromNear()
        {
            var root = PrefabUtility.LoadPrefabContents(SwordPath);
            try
            {
                FixSwordPickUp(root);
                PrefabUtility.SaveAsPrefabAsset(root, SwordPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Knight Gear] The legendary sword is picked up only from near.");
        }

        private static void FixSwordPickUp(GameObject root)
        {
            if (!root.TryGetComponent(out Game.PlayGround.NearGrabOnly near)) near = root.AddComponent<Game.PlayGround.NearGrabOnly>();
            var settings = new SerializedObject(near);
            settings.FindProperty("reach").floatValue = 0.25f;
            settings.FindProperty("fromTheHand").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // The token shows a seed; the real shield is its big copy, shown always. Its light is on while it's big.
        private static void SetUpShield(GameObject root)
        {
            var seed = root.transform.Find("Shield");
            if (seed != null) seed.gameObject.SetActive(false);
            var shield = root.transform.Find("Pie_Knight_Shield");
            shield.gameObject.SetActive(true);
            var light = shield.Find("Point Light");

            SetWeaponPower(root, 1f, ShieldDamage);
            var settings = new SerializedObject(root.GetComponent<LegendaryGear>());
            SetArray(settings.FindProperty("showWhileBig"), light != null ? new Object[] { light.gameObject } : new Object[0]);
            settings.FindProperty("blocks").boolValue = true;
            settings.FindProperty("blockSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(BlockSound);
            settings.FindProperty("blockEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(BlockEffect);
            settings.ApplyModifiedPropertiesWithoutUndo();
            FixShieldGrip(root);
        }

        private static void SetWeaponPower(GameObject root, float power, float damage)
        {
            if (!root.TryGetComponent(out WeaponPower weapon)) weapon = root.AddComponent<WeaponPower>();
            weapon.Power = power;
            weapon.Damage = damage;
        }

        private static ItemDefinition MakeItem(GameObject prefab, string displayName)
        {
            var item = SetupUtility.GetOrCreateItemForPrefab(prefab);
            var serialized = new SerializedObject(item);
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(item);
            return item;
        }

        private static Object[] Candies()
        {
            var list = new List<Object>();
            foreach (int i in Game.Inventory.CandyKinds.Numbers)
            {
                var candy = AssetDatabase.LoadAssetAtPath<GameObject>($"{CandyFolder}/Candy_{i}.prefab");
                if (candy != null) list.Add(candy);
            }
            return list.ToArray();
        }

        private static void SetArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static ShopCatalog FindCatalog()
        {
            var guids = AssetDatabase.FindAssets("t:" + nameof(ShopCatalog));
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<ShopCatalog>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}
