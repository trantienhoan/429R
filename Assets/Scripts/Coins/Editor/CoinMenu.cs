using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Coins.Editor
{
    /// <summary>Tools > 429 Game > Clover Coins: makes the settings (once; the numbers in it are never changed again) and wires its pictures.</summary>
    public static class CoinMenu
    {
        private const string AssetPath = "Assets/Resources/" + CoinSettings.ResourceName + ".asset";
        private const string IconPath = "Assets/Data/Coins/Clover_Coin.png", ModelPath = "Assets/Data/Coins/Clover_Coin.prefab";
        private const string BootPath = "Assets/Data/Coins/Winged_Boot.png", LevelSoundPath = "Assets/Audio/SFX/levelup.wav";

        [MenuItem("Tools/429 Game/Clover Coins/Set Up Or Select The Settings")]
        public static void SetUp()
        {
            var set = AssetDatabase.LoadAssetAtPath<CoinSettings>(AssetPath);
            if (set == null)
            {
                Directory.CreateDirectory("Assets/Resources");
                set = ScriptableObject.CreateInstance<CoinSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }
            // (Only what's empty: whatever was chosen there stays.)
            if (set.icon == null) set.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconPath);
            if (set.model == null) set.model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (set.paidSound == null) set.paidSound = Game.Adventure.AdventureSettings.I.offers.paidSound;
            if (set.endurance.icon == null) set.endurance.icon = AssetDatabase.LoadAssetAtPath<Sprite>(BootPath);
            if (set.endurance.sound == null) set.endurance.sound = AssetDatabase.LoadAssetAtPath<AudioClip>(LevelSoundPath);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            Selection.activeObject = set;
            Debug.Log($"[Clover Coins] {AssetPath}: pay {(set.pay ? "on" : "off")}, icon {(set.icon != null ? set.icon.name : "none")}, sound {(set.paidSound != null ? set.paidSound.name : "none")}.");
        }

        [MenuItem("Tools/429 Game/Clover Coins/Show The Playtest Log")]
        public static void ShowLog()
        {
            if (File.Exists(CoinLog.FilePath)) EditorUtility.RevealInFinder(CoinLog.FilePath);
            else Debug.Log("[Clover Coins] No playtest log yet: finish one of the games first.");
        }
    }
}
