using System.Collections.Generic;
using Game.Inventory;
using UnityEditor;
using UnityEngine;

namespace Game.Story.Editor
{
    /// <summary>
    /// The green path's smoother ride, its pumpkin fish and the candy catch (user 2026-12-25,
    /// plan/game/429-Green-Path-Cloud-Fishing.md): Set Up makes the fish's look from the Dreamland's fish (which stays as it
    /// is) and the settings; the other three switch each part on or off. Safe to run again: the switches and any numbers
    /// changed by hand stay. No scene is touched. Not during Play.
    /// </summary>
    public static class CloudFishingMenu
    {
        private const string Menu = "Tools/429 Game/Story/Cloud Fishing/";
        private const string RideItem = Menu + "Smooth Ride (off = the old carry)", FishItem = Menu + "Pumpkin Fish", CandyItem = Menu + "Candy Catch (needs the fish)";
        private const string DreamFish = "Assets/Dreamland/Prefabs/Dream_Catch_Pumpkin_Fish.prefab";
        private const string FishPath = "Assets/Prefabs/Story/Cloud_Fish.prefab";
        private const string SettingsPath = "Assets/Resources/Cloud Fishing Settings.asset";
        private const string Sounds = "Assets/Dreamland/Sounds/", Puff = "Assets/Dreamland/Materials/Dream_Puff_Mat.mat";

        [MenuItem(Menu + "Set Up")]
        public static void SetUp()
        {
            var fish = MakeFish();
            var s = Settings(true);
            if (fish != null) s.fishPrefab = fish;
            if (s.splash == null) s.splash = AssetDatabase.LoadAssetAtPath<Material>(Puff);
            if (s.splashSound == null) s.splashSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "Cloud_Splash.wav");
            if (s.catchSound == null) s.catchSound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + "Chime_Catch.wav");
            var candies = new List<GameObject>();
            foreach (var path in CandyKinds.Paths)
            {
                var candy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (candy != null) candies.Add(candy);
                else Debug.LogWarning("[Cloud Fishing] No candy at " + path);
            }
            s.candies = candies.ToArray();
            Save(s);
            Debug.Log($"[Cloud Fishing] Set up: fish {(fish != null ? "made" : "MISSING")}, {candies.Count} candies; ride {On(s.SmoothRide)}, fish {On(s.Fish)}, candy {On(s.CandyCatch)}.");
        }

        // The Dreamland fish without its toy, pond, body and bumps: only what is seen.
        private static GameObject MakeFish()
        {
            var from = AssetDatabase.LoadAssetAtPath<GameObject>(DreamFish);
            if (from == null)
            {
                Debug.LogError("[Cloud Fishing] No fish at " + DreamFish);
                return null;
            }
            var go = Object.Instantiate(from);
            try
            {
                go.name = "Cloud_Fish";
                // (Again and again: some can't go before the ones that need them.)
                for (int round = 0; round < 8; round++)
                    foreach (var c in go.GetComponentsInChildren<Component>(true))
                        if (c != null && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter) && !Needed(c)) Object.DestroyImmediate(c);
                var fish = go.AddComponent<CloudFish>();
                var fins = new List<Transform>();
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = 0;
                    t.gameObject.tag = "Untagged";
                    if (t.name == "Tail") fish.tail = t;
                    else if (t.name.StartsWith("Fin")) fins.Add(t);
                }
                fish.fins = fins.ToArray();
                fish.looks = go.GetComponentsInChildren<Renderer>(true);
                foreach (var r in fish.looks)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                }
                int left = go.GetComponentsInChildren<MonoBehaviour>(true).Length - 1 + go.GetComponentsInChildren<Collider>(true).Length + go.GetComponentsInChildren<Rigidbody>(true).Length;
                if (left > 0 || fish.tail == null || fins.Count != 2)
                {
                    Debug.LogError($"[Cloud Fishing] The Dreamland's fish has changed ({left} parts left over, {fins.Count} fins): not saved.");
                    return null;
                }
                return PrefabUtility.SaveAsPrefabAsset(go, FishPath);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // Another part on it still needs this one (Require Component).
        private static bool Needed(Component c)
        {
            foreach (var other in c.GetComponents<Component>())
            {
                if (other == null || other == c) continue;
                foreach (RequireComponent need in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                    if ((need.m_Type0 != null && need.m_Type0.IsInstanceOfType(c)) || (need.m_Type1 != null && need.m_Type1.IsInstanceOfType(c)) ||
                        (need.m_Type2 != null && need.m_Type2.IsInstanceOfType(c))) return true;
            }
            return false;
        }

        [MenuItem(RideItem)]
        private static void Ride() => Flip(1);
        [MenuItem(FishItem)]
        private static void Fish() => Flip(2);
        [MenuItem(CandyItem)]
        private static void Candy() => Flip(3);

        [MenuItem(RideItem, true)]
        private static bool RideOn() => Tick(RideItem, 1);
        [MenuItem(FishItem, true)]
        private static bool FishOn() => Tick(FishItem, 2);
        [MenuItem(CandyItem, true)]
        private static bool CandyOn() => Tick(CandyItem, 3);

        private static bool Tick(string item, int which)
        {
            var s = Settings(false);
            UnityEditor.Menu.SetChecked(item, s != null && Read(s, which));
            return s != null && !Application.isPlaying;
        }

        private static bool Read(CloudFishingSettings s, int which)
        {
            using (var so = new SerializedObject(s))
                return so.FindProperty(which == 1 ? "smoothRide" : which == 2 ? "fish" : "candyCatch").boolValue;
        }

        private static void Flip(int which)
        {
            var s = Settings(true);
            s.Switch(Read(s, 1) != (which == 1), Read(s, 2) != (which == 2), Read(s, 3) != (which == 3));
            Save(s);
            Debug.Log($"[Cloud Fishing] Smooth ride {On(Read(s, 1))}, pumpkin fish {On(Read(s, 2))}, candy catch {On(Read(s, 3))}.");
        }

        private static CloudFishingSettings Settings(bool make)
        {
            var s = AssetDatabase.LoadAssetAtPath<CloudFishingSettings>(SettingsPath);
            if (s != null || !make) return s;
            s = ScriptableObject.CreateInstance<CloudFishingSettings>();
            AssetDatabase.CreateAsset(s, SettingsPath);
            return s;
        }

        private static void Save(CloudFishingSettings s)
        {
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
        }

        private static string On(bool on) => on ? "on" : "off";
    }
}
