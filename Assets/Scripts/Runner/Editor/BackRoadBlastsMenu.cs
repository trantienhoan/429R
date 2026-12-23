using Game.Runner;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Runner > Back Road Barrel Blasts And Bugs / ... Off (user 2026-12-09: "After 1 minutes of
    /// running max speed distant, sometime them barrels can be exploded from afar and bugs come out and run toward
    /// Player's direction, stay on its lane"). Re-runnable; prefab only (Rooftop_Base_Z's Back Road Runner), no scene:
    /// - On: the bug = the Cockroach's look (its model and run only, theme look kept), the blast = yellow flash, small
    ///   smoke puff and the confetti burst (pooled), the bang = explosion_big_1, a fist punch on a bug = fist_bump_punch;
    ///   blasts start 60 s into the chase. The row that blows up is on the player's path, timed by Bug Dodge Seconds
    ///   (user: "the bugs would spawn on the path which Player will have to choose ... they can barely dodge"). Blast
    ///   Chance 0.8, Blast Every 3 s (user: "make blasts happen more often"). A bug run into leaps on the face (Bug Face
    ///   Jump; the house roach's screech, bite and hit sounds) until slapped or punched off.
    ///   Since 2026-12-24 where, how often and how many comes from Back Road Pacing (by distance); the 60 s, the chance, the
    ///   3 s and the 2-3 bugs written here only count with its New Pacing off.
    /// - Off: Blast After Seconds -1 (no blasts, no bugs made); the rest is kept.
    /// The barrel rows' spacing (Row Gap Start / End / Metres, Dodge Seconds) lives on the same component; this menu
    /// leaves it as it is.
    /// </summary>
    public static class BackRoadBlastsMenu
    {
        private const string Tag = "[Back Road]";
        private const string RooftopPath = "Assets/Prefabs/Bases/Rooftop_Base_Z.prefab";
        private const string BugPath = "Assets/Prefabs/Enemies/Cockroach.prefab";
        private const string SoundPath = "Assets/Audio/SFX/explosion_big_1.wav";
        private const string PunchSoundPath = "Assets/Audio/SFX/fist_bump_punch.wav";   // the fists' own punch-hit sound
        // The house roaches' own sounds (Cockroach_Smarter): the face leap's screech, its bite, its hit.
        private const string FaceLandPath = "Assets/Audio/SFX/cockroach_screech.wav";
        private const string BitePath = "Assets/Audio/SFX/bug_Attack.wav";
        private const string KnockPath = "Assets/Audio/SFX/bug_get_hit_1.wav";
        private static readonly string[] EffectPaths =
        {
            "Assets/Lana Studio/Hyper Casual FX/Prefabs/Flash/Flash_round_yellow.prefab",
            "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab",
            "Assets/Lana Studio/Hyper Casual FX/Prefabs/Confetti/Hit_Blast.prefab",   // last: also the bug's pop
        };

        [MenuItem("Tools/429 Game/Runner/Back Road Barrel Blasts And Bugs")]
        public static string On() => Apply(true);

        [MenuItem("Tools/429 Game/Runner/Back Road Barrel Blasts And Bugs Off")]
        public static string Off() => Apply(false);

        private static string Apply(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var bug = AssetDatabase.LoadAssetAtPath<GameObject>(BugPath);
            var sound = AssetDatabase.LoadAssetAtPath<AudioClip>(SoundPath);
            if (on && bug == null) return Log($"no {BugPath}: nothing changed.");
            var root = PrefabUtility.LoadPrefabContents(RooftopPath);
            try
            {
                var runner = root.GetComponent<BackRoadRunner>();
                if (runner == null) return Log("Rooftop_Base_Z has no Back Road Runner: nothing changed.");
                var so = new SerializedObject(runner);
                var after = so.FindProperty("blastAfterSeconds");
                if (after == null) return Log("Back Road Runner has no blast settings yet (compile first): nothing changed.");
                if (on)
                {
                    after.floatValue = 60f;
                    so.FindProperty("bugLook").objectReferenceValue = bug;
                    so.FindProperty("blastSound").objectReferenceValue = sound;
                    var punch = AssetDatabase.LoadAssetAtPath<AudioClip>(PunchSoundPath);
                    so.FindProperty("punchSound").objectReferenceValue = punch;
                    // User 2026-12-09 "make blasts happen more often": chance 0.35 -> 0.8 a row (a blast about every 6-7 s).
                    so.FindProperty("blastChance").floatValue = 0.8f;
                    so.FindProperty("blastEvery").floatValue = 3f;
                    so.FindProperty("bugFaceJump").boolValue = true;
                    so.FindProperty("faceLandSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(FaceLandPath);
                    so.FindProperty("biteSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(BitePath);
                    so.FindProperty("knockSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(KnockPath);
                    var fx = so.FindProperty("blastEffects");
                    fx.arraySize = EffectPaths.Length;
                    int found = 0;
                    for (int i = 0; i < EffectPaths.Length; i++)
                    {
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EffectPaths[i]);
                        fx.GetArrayElementAtIndex(i).objectReferenceValue = prefab;
                        if (prefab != null) found++;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, RooftopPath);
                    var bugs = so.FindProperty("bugsPerBlast").vector2IntValue;
                    return Log($"Rooftop_Base_Z: barrel blasts ON from 60 s into the chase. The row after the next one blows up in the " +
                               $"player's path lane (chance {so.FindProperty("blastChance").floatValue}, at most one every " +
                               $"{so.FindProperty("blastEvery").floatValue} s), timed so the first bug meets the player " +
                               $"{so.FindProperty("bugDodgeSeconds").floatValue} s after the next row; {bugs.x}-{bugs.y} bugs ({bug.name} look; the old pacing's numbers: by distance see Back Road Pacing) " +
                               $"at {so.FindProperty("bugSpeed").floatValue} m/s; a fist punch pops one; one run into leaps on the face until slapped off. Effects {found}/{EffectPaths.Length}, " +
                               $"blast sound {(sound != null ? sound.name : "none")}, punch sound {(punch != null ? punch.name : "none")}. No scene change.");
                }
                after.floatValue = -1f;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, RooftopPath);
                return Log("Rooftop_Base_Z: barrel blasts OFF (Blast After Seconds -1). No scene change.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [MenuItem("Tools/429 Game/Runner/Back Road Barrel Blasts And Bugs", true)]
        [MenuItem("Tools/429 Game/Runner/Back Road Barrel Blasts And Bugs Off", true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static string Log(string message)
        {
            string s = $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
