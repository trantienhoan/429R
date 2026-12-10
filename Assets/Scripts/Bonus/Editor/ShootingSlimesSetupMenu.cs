using System.Collections.Generic;
using Game.Enemies;
using Game.Gates;
using Game.PlayGround;
using Game.Weapons;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Bonus.Editor
{
    /// <summary>
    /// Tools > 429 Game > Gates > Set Up Shooting Slimes (user 2026-12-10: gate 1's special stage after the cook, in place
    /// of Paint Bees and the Fairy Ring last stand). Re-runnable, prefabs only (never the scene or GAMESTAGES):
    /// - Prefabs/Bonus/Shooting_Slimes: made once (Start Spot, Bow Stand Easy / Hard with the Magic Bow); every run fills
    ///   only empty links, so numbers changed by hand stay;
    /// - Fire_Woods_n_Cauldron: Cauldron Defence's Shooting Slimes = the stage, its Fairy Ring emptied (the last stand off).
    /// "Shooting Slimes Off" empties the cauldron's link and puts the Fairy Ring back (the stage prefab stays).
    /// </summary>
    public static class ShootingSlimesSetupMenu
    {
        private const string StagePath = "Assets/Prefabs/Bonus/Shooting_Slimes.prefab";
        private const string CauldronPath = "Assets/Prefabs/PlayGround/Fire_Woods_n_Cauldron.prefab";
        private const string GiantPath = "Assets/Prefabs/Bonus/Paint_Giant_Slime.prefab";
        private const string BomberPath = "Assets/Prefabs/Enemies/Slime_Bomber.prefab";
        private const string BowPath = "Assets/Prefabs/Weapon/Magic_Bow.prefab";
        private const string StandPuffPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff_Green.prefab";
        private const string SkyPath = "Assets/Prefabs/Bases/Bonus_Stage_Sky.prefab";
        private const string FloorPath = "Assets/Themes/Christmas/Materials/Room_Snow_Floor_Mat_Xmas.mat";
        private const string BigSmokePath = "Assets/Prefabs/Effects/Smoke/Smoke_Puff_Burst_Out.prefab";
        private const string SplitPath = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Five_Puffs.prefab";
        private const string PiecePath = "Assets/Prefabs/Items/Chest/Seed_Chest.prefab";
        private const string WinPath = "Assets/Prefabs/Light/Firework_Win.prefab";
        private const string FairyRingPath = "Assets/Prefabs/Bowling/Fairy_Ring.prefab";
        private const string FontGuid = "cb4516ac98eb5854ea4d7a8f558eb4da";
        private const string Sfx = "Assets/Audio/SFX/";

        // The bows float in front of the player, left Easy, right Hard, at hand height.
        private static readonly Vector3 EasyAt = new(-0.55f, 1.15f, 0.8f);
        private static readonly Vector3 HardAt = new(0.55f, 1.15f, 0.8f);

        [MenuItem("Tools/429 Game/Gates/Set Up Shooting Slimes")]
        public static void SetUp()
        {
            var log = new List<string>();
            var stage = MakeStage(log);
            if (stage == null)
            {
                Debug.LogWarning("[Shooting Slimes] Not set up:\n- " + string.Join("\n- ", log));
                return;
            }
            Hook(stage, log);
            AssetDatabase.SaveAssets();
            Debug.Log("[Shooting Slimes] Set up (prefabs only; no scene save needed):\n- " + string.Join("\n- ", log));
        }

        [MenuItem("Tools/429 Game/Gates/Shooting Slimes Off")]
        public static void Off()
        {
            var root = PrefabUtility.LoadPrefabContents(CauldronPath);
            try
            {
                var defence = root.GetComponent<CauldronDefence>();
                if (defence == null) return;
                var so = new SerializedObject(defence);
                so.FindProperty("shootingSlimes").objectReferenceValue = null;
                var ring = AssetDatabase.LoadAssetAtPath<GameObject>(FairyRingPath);
                if (ring != null) so.FindProperty("fairyRing").objectReferenceValue = ring.GetComponent<FairyRing>();
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CauldronPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Shooting Slimes] Off: the cauldron's cook ends as before (the Fairy Ring last stand is back).");
        }

        private static ShootingSlimesStage MakeStage(List<string> log)
        {
            bool fresh = AssetDatabase.LoadAssetAtPath<GameObject>(StagePath) == null;
            GameObject root;
            if (fresh)
            {
                root = new GameObject("Shooting_Slimes");
            }
            else root = PrefabUtility.LoadPrefabContents(StagePath);
            try
            {
                var stage = root.GetComponent<ShootingSlimesStage>();
                if (stage == null) stage = root.AddComponent<ShootingSlimesStage>();
                var start = Child(root.transform, "Start Spot", Vector3.zero);
                var easy = Stand(root.transform, "Bow Stand Easy", EasyAt, log);
                var hard = Stand(root.transform, "Bow Stand Hard", HardAt, log);

                var so = new SerializedObject(stage);
                Fill(so, "startSpot", start);
                Fill(so, "easyStand", easy);
                Fill(so, "hardStand", hard);
                Fill(so, "giant", Load<GameObject>(GiantPath)?.GetComponent<GiantSlime>(), log, GiantPath);
                Fill(so, "bomber", Load<GameObject>(BomberPath)?.GetComponent<SlimeBomber>(), log, BomberPath);
                Fill(so, "sky", Load<GameObject>(SkyPath), log, SkyPath);
                Fill(so, "floorMaterial", Load<Material>(FloorPath), log, FloorPath);
                Fill(so, "font", Load<TMPro.TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid)), log, "the Socake font");
                Fill(so, "bigSmoke", Load<GameObject>(BigSmokePath), log, BigSmokePath);
                Fill(so, "splitEffect", Load<GameObject>(SplitPath), log, SplitPath);
                Fill(so, "piece", Load<GameObject>(PiecePath), log, PiecePath);
                Fill(so, "pieceEffect", Load<GameObject>(StandPuffPath), log, StandPuffPath);
                Fill(so, "winEffect", Load<GameObject>(WinPath), log, WinPath);
                Fill(so, "song", Load<AudioClip>(Sfx + "Pumpkin_Pillow_Party.wav"), log, "Pumpkin_Pillow_Party.wav");
                Fill(so, "countSound", Load<AudioClip>(Sfx + "count_down.wav"), log, "count_down.wav");
                Fill(so, "goSound", Load<AudioClip>(Sfx + "whoosh.wav"), log, "whoosh.wav");
                Fill(so, "splitSound", Load<AudioClip>(Sfx + "Balloon_Pop.wav"), log, "Balloon_Pop.wav");
                Fill(so, "pieceSound", Load<AudioClip>(Sfx + "A_magical_glowing.wav"), log, "A_magical_glowing.wav");
                Fill(so, "winSound", Load<AudioClip>(Sfx + "A_gentle_miracle_sound_1.wav"), log, "A_gentle_miracle_sound_1.wav");
                so.ApplyModifiedPropertiesWithoutUndo();
                // The bows wait hidden until the player comes.
                if (easy != null) easy.gameObject.SetActive(false);
                if (hard != null) hard.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, StagePath);
                log.Add(fresh ? StagePath + " made" : StagePath + " kept (empty links filled)");
                return AssetDatabase.LoadAssetAtPath<GameObject>(StagePath).GetComponent<ShootingSlimesStage>();
            }
            finally
            {
                if (fresh) Object.DestroyImmediate(root);
                else PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Hook(ShootingSlimesStage stage, List<string> log)
        {
            var root = PrefabUtility.LoadPrefabContents(CauldronPath);
            try
            {
                var defence = root.GetComponent<CauldronDefence>();
                if (defence == null)
                {
                    log.Add("NO Cauldron Defence on " + CauldronPath + ": not hooked");
                    return;
                }
                var so = new SerializedObject(defence);
                so.FindProperty("shootingSlimes").objectReferenceValue = stage;
                so.FindProperty("fairyRing").objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CauldronPath);
                log.Add("Fire_Woods_n_Cauldron: the cook ends in Shooting Slimes (Fairy Ring last stand off)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Transform Child(Transform root, string name, Vector3 at)
        {
            var child = root.Find(name);
            if (child != null) return child;
            child = new GameObject(name).transform;
            child.SetParent(root, false);
            child.localPosition = at;
            child.localRotation = Quaternion.identity;
            return child;
        }

        private static WeaponStand Stand(Transform root, string name, Vector3 at, List<string> log)
        {
            var child = Child(root, name, at);
            var stand = child.GetComponent<WeaponStand>();
            if (stand == null) stand = child.gameObject.AddComponent<WeaponStand>();
            var so = new SerializedObject(stand);
            var bow = Load<GameObject>(BowPath);
            if (bow == null) log.Add("NO Magic_Bow at " + BowPath);
            Fill(so, "weapon", bow != null ? bow.GetComponent<XRGrabInteractable>() : null);
            Fill(so, "appearEffect", Load<GameObject>(StandPuffPath));
            so.ApplyModifiedPropertiesWithoutUndo();
            return stand;
        }

        private static T Load<T>(string path) where T : Object => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);

        private static void Fill(SerializedObject so, string field, Object value, List<string> log = null, string what = null)
        {
            var property = so.FindProperty(field);
            if (property == null)
            {
                log?.Add("no field " + field);
                return;
            }
            if (property.objectReferenceValue != null) return;
            if (value == null)
            {
                log?.Add("missing: " + (what ?? field) + " (" + field + " left empty)");
                return;
            }
            property.objectReferenceValue = value;
        }
    }
}
