using System.Collections.Generic;
using Game.Enemies;
using Game.PlayGround;
using Game.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.PlayGround.Editor
{
    /// <summary>
    /// Tools > 429 Game > PlayGround > Set Up Junkyard Bow Defence (user, 2026-12-05: the PLAN's Magic Bow defence, in gate
    /// 1's junkyard: flying slimes come at the pot out of the dark, shoot them from the light). Re-runnable, prefabs only
    /// (never the scene or GAMESTAGES):
    /// - Prefabs/Enemies/Slime_Pot_Diver: a variant of Slime_Bomber (made once): a bit bigger, glowing more, a bigger body
    ///   to hit, lives longer (set on every run).
    /// - Fire_Woods_n_Cauldron: Pot Divers on its root (its numbers are set only when it's added: a re-run only fills
    ///   missing links, so hand changes stay) and a Bow_Stand child with a Weapon Stand keeping the Magic Bow (placed only
    ///   when it's made).
    /// "Junkyard Bow Defence Off" takes both off the cauldron again (Slime_Pot_Diver stays).
    /// </summary>
    public static class JunkyardBowMenu
    {
        private const string CauldronPath = "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab";
        private const string BomberPath = "Assets/Prefabs/Enemies/Slime_Bomber.prefab";
        private const string DiverPath = "Assets/Prefabs/Enemies/Slime_Pot_Diver.prefab";
        private const string BowPath = "Assets/Prefabs/Weapon/Magic_Bow.prefab";
        private const string PuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab";
        private const string StandName = "Bow_Stand";

        // Where the bow floats, in metres from the cauldron's root, turned with it (x right, y up, z forward: the cauldron
        // faces the player as it comes): front-right, just past the fire's rocks (they reach 0.93 m), at hand height.
        private static readonly Vector3 StandAt = new(1.05f, 1.1f, 1.0f);

        // The diver's looks (Slime_Bomber is 0.45, body radius 0.14, glow 0.14, lives 16 s).
        private const float DiverScale = 0.65f;
        private const float DiverBodyRadius = 0.3f;
        private const float DiverGlow = 0.5f;
        private const float DiverLife = 40f;

        [MenuItem("Tools/429 Game/PlayGround/Set Up Junkyard Bow Defence")]
        public static void SetUp()
        {
            var log = new List<string>();
            var diver = MakeDiver(log);
            var bow = AssetDatabase.LoadAssetAtPath<GameObject>(BowPath);
            var puff = AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
            if (bow == null) log.Add("NO Magic_Bow at " + BowPath + " (Tools > 429 Game > Weapons > Build Magic Bow makes it)");
            if (puff == null) log.Add("no green puff at " + PuffPath + " (the bow appears without one)");

            var root = PrefabUtility.LoadPrefabContents(CauldronPath);
            try
            {
                if (root.GetComponent<CauldronDefence>() == null)
                {
                    Debug.LogWarning("[Junkyard Bow Defence] NO Cauldron Defence on " + CauldronPath + ": the cauldron was left as " +
                                     "it is.\n- " + string.Join("\n- ", log));
                    return;
                }
                var divers = root.GetComponent<PotDivers>();
                bool fresh = divers == null;
                if (fresh) divers = root.AddComponent<PotDivers>();
                var so = new SerializedObject(divers);
                var link = so.FindProperty("diver");
                if (diver != null && (fresh || link.objectReferenceValue == null)) link.objectReferenceValue = diver.GetComponent<SlimeBomber>();
                if (fresh)
                {
                    so.FindProperty("on").boolValue = true;
                    SetInts(so.FindProperty("mostAlive"), 2, 2, 3);
                    SetRanges(so.FindProperty("every"), new Vector2(7f, 10f), new Vector2(6f, 9f), new Vector2(5f, 8f));
                    so.FindProperty("firstAfter").floatValue = 6f;
                    so.FindProperty("ring").vector2Value = new Vector2(12f, 16f);
                    so.FindProperty("height").vector2Value = new Vector2(3f, 4.5f);
                    so.FindProperty("hoverHeight").floatValue = 1.2f;
                    so.FindProperty("hoverOut").vector2Value = new Vector2(0.9f, 1.3f);
                    so.FindProperty("hoverSeconds").floatValue = 1.8f;
                    so.FindProperty("landRadius").floatValue = 0.4f;
                    so.FindProperty("potDamage").floatValue = 2f;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                log.Add(fresh
                    ? "Pot Divers added (at most 2/2/3 out, one every 7-10/6-9/5-8 s, the first 6 s into a cook; 2 pot damage each)"
                    : "Pot Divers kept as they are (links checked)");

                var standObject = root.transform.Find(StandName);
                bool newStand = standObject == null;
                if (newStand)
                {
                    standObject = new GameObject(StandName).transform;
                    standObject.SetParent(root.transform, false);
                    float scale = Mathf.Max(0.0001f, root.transform.localScale.x);
                    standObject.localPosition = StandAt / scale;
                    standObject.localRotation = Quaternion.identity;
                    standObject.localScale = Vector3.one;
                }
                var stand = standObject.GetComponent<WeaponStand>();
                bool newStandComponent = stand == null;
                if (newStandComponent) stand = standObject.gameObject.AddComponent<WeaponStand>();
                var standSo = new SerializedObject(stand);
                var weapon = standSo.FindProperty("weapon");
                if (bow != null && weapon.objectReferenceValue == null) weapon.objectReferenceValue = bow.GetComponent<XRGrabInteractable>();
                var effect = standSo.FindProperty("appearEffect");
                if (puff != null && effect.objectReferenceValue == null) effect.objectReferenceValue = puff;
                standSo.ApplyModifiedPropertiesWithoutUndo();
                log.Add(newStand
                    ? $"Bow_Stand made: the Magic Bow floats {StandAt.z:0.##} m in front of the pot's middle and {StandAt.x:0.##} m to its right, {StandAt.y:0.##} m up"
                    : "Bow_Stand kept where it is (links checked)");

                PrefabUtility.SaveAsPrefabAsset(root, CauldronPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Junkyard Bow Defence] Set up (prefabs only; no scene save needed):\n- " + string.Join("\n- ", log));
        }

        [MenuItem("Tools/429 Game/PlayGround/Junkyard Bow Defence Off")]
        public static void Off()
        {
            var root = PrefabUtility.LoadPrefabContents(CauldronPath);
            var log = new List<string>();
            try
            {
                var divers = root.GetComponent<PotDivers>();
                if (divers != null)
                {
                    Object.DestroyImmediate(divers, true);
                    log.Add("Pot Divers removed");
                }
                var stand = root.transform.Find(StandName);
                if (stand != null)
                {
                    Object.DestroyImmediate(stand.gameObject, true);
                    log.Add("Bow_Stand removed");
                }
                if (log.Count > 0) PrefabUtility.SaveAsPrefabAsset(root, CauldronPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[Junkyard Bow Defence] Off: " + (log.Count > 0 ? string.Join(", ", log) : "nothing to take off") +
                      " (Slime_Pot_Diver kept).");
        }

        // Slime_Pot_Diver: made once as a variant of Slime_Bomber; its looks are set on every run.
        private static GameObject MakeDiver(List<string> log)
        {
            var bomber = AssetDatabase.LoadAssetAtPath<GameObject>(BomberPath);
            if (bomber == null)
            {
                log.Add("NO Slime_Bomber at " + BomberPath + ": no diver");
                return AssetDatabase.LoadAssetAtPath<GameObject>(DiverPath);
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DiverPath) == null)
            {
                var scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(bomber, scene);
                    instance.name = "Slime_Pot_Diver";
                    PrefabUtility.SaveAsPrefabAsset(instance, DiverPath);
                    log.Add("Slime_Pot_Diver made (a variant of Slime_Bomber)");
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
            var root = PrefabUtility.LoadPrefabContents(DiverPath);
            try
            {
                root.name = "Slime_Pot_Diver";
                root.transform.localScale = Vector3.one * DiverScale;
                var body = root.GetComponent<SphereCollider>();
                if (body != null) body.radius = DiverBodyRadius;
                var bomberBrain = root.GetComponent<SlimeBomber>();
                if (bomberBrain != null)
                {
                    var so = new SerializedObject(bomberBrain);
                    so.FindProperty("lifeSeconds").floatValue = DiverLife;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                var look = root.GetComponent<FlyingSlime>();
                if (look != null)
                {
                    var so = new SerializedObject(look);
                    so.FindProperty("glow").floatValue = DiverGlow;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(root, DiverPath);
                log.Add($"Slime_Pot_Diver: size {DiverScale} (bomber 0.45), body radius {DiverBodyRadius} (0.14), glow {DiverGlow} (0.14), lives {DiverLife:0} s (16)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(DiverPath);
        }

        private static void SetInts(SerializedProperty list, params int[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).intValue = values[i];
        }

        private static void SetRanges(SerializedProperty list, params Vector2[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).vector2Value = values[i];
        }
    }
}
