using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Balls.EditorTools
{
    /// <summary>
    /// 429R gate 3, 2026-12-07 (user: "check gate 3 environment, we actually do not need too many mountains on the side,
    /// check gate 1 field to feel the darkness then remove the mountains on gate 3, add effect on the special move of
    /// those balls, make it super sonic effect, break the air when the special move activate"). Both menus change only
    /// the Ball_Valley prefab (Assets/Prefabs/BallValley/Ball_Valley.prefab), never the scene; safe to run again.
    /// - Gate 3: No Mountains + Dark Night: the stage's Hide Mountains and Dark Night on (BALLS' mountain ring goes; the
    ///   game's own night sky, a dark fog and a dim moon, as in gate 1's junkyard). The Dark ... numbers stay as they are on
    ///   the prefab (tune them there). ... Off: both off, the valley's old look back.
    /// - Gate 3: Supersonic Special Move: the stage's Sonic Boom on (see SonicBoom.cs) and the boom's sounds added to its
    ///   sound list (explosion_small_1/2, whoosh from Assets/Audio/SFX). ... Off: Sonic Boom off (the sounds stay listed).
    /// - Gate 3: Darker Night (moon 0.25): user 2026-12-07 "make it darker, use the moon 0.25 version": Dark Sun Intensity
    ///   0.25 and Dark Ambient (0.05, 0.055, 0.08); fog unchanged. ... Off: the first dark night back (moon 0.5, ambient
    ///   0.09, 0.1, 0.14).
    /// </summary>
    public static class BallValleyNightMenu
    {
        private const string Root = "Tools/429 Game/Ball Valley/";
        private const string NightItem = Root + "Gate 3: No Mountains + Dark Night";
        private const string NightOffItem = Root + "Gate 3: No Mountains + Dark Night Off";
        private const string SonicItem = Root + "Gate 3: Supersonic Special Move";
        private const string SonicOffItem = Root + "Gate 3: Supersonic Special Move Off";
        private const string DarkerItem = Root + "Gate 3: Darker Night (moon 0.25)";
        private const string DarkerOffItem = Root + "Gate 3: Darker Night Off (moon 0.5)";
        private const string Log = "[BallValley]";
        private static readonly string[] SonicSounds = { "explosion_small_1", "explosion_small_2", "whoosh" };

        [MenuItem(NightItem)]
        private static void NightOn() => Night(true);

        [MenuItem(NightOffItem)]
        private static void NightOff() => Night(false);

        [MenuItem(SonicItem)]
        private static void SonicOn() => Sonic(true);

        [MenuItem(SonicOffItem)]
        private static void SonicOff() => Sonic(false);

        [MenuItem(DarkerItem)]
        private static void DarkerOn() => Darker(true);

        [MenuItem(DarkerOffItem)]
        private static void DarkerOff() => Darker(false);

        [MenuItem(NightItem, true)]
        [MenuItem(NightOffItem, true)]
        [MenuItem(SonicItem, true)]
        [MenuItem(SonicOffItem, true)]
        [MenuItem(DarkerItem, true)]
        [MenuItem(DarkerOffItem, true)]
        private static bool CanRun() => !EditorApplication.isPlaying;

        public static bool Night(bool on)
        {
            return Edit(stage =>
            {
                stage.hideMountains = on;
                stage.darkNight = on;
                return $"Hide Mountains {on}, Dark Night {on} (moon {stage.darkSunIntensity}, ambient {stage.darkAmbient}, fog " +
                       $"{stage.darkFogColour} {stage.darkFogStart}-{stage.darkFogEnd} m; the valley's own: moon {stage.sunIntensity}, " +
                       $"ambient {stage.ambient}, no fog)";
            });
        }

        /// <summary>The dark night's moon and ambient: darker (0.25) or the first one (0.5). Dark Night itself is set by
        /// Gate 3: No Mountains + Dark Night; this changes only its two numbers.</summary>
        public static bool Darker(bool on)
        {
            return Edit(stage =>
            {
                stage.darkSunIntensity = on ? 0.25f : 0.5f;
                stage.darkAmbient = on ? new Color(0.05f, 0.055f, 0.08f) : new Color(0.09f, 0.1f, 0.14f);
                return $"Dark Night moon {stage.darkSunIntensity}, ambient {stage.darkAmbient} (Dark Night is " +
                       $"{(stage.darkNight ? "on" : "OFF: run Gate 3: No Mountains + Dark Night")}; fog unchanged)";
            });
        }

        public static bool Sonic(bool on)
        {
            return Edit(stage =>
            {
                stage.sonicBoom = on;
                var list = (stage.sounds ?? new BallValleyStage.NamedSound[0]).ToList();
                var added = new List<string>();
                var missing = new List<string>();
                foreach (var name in SonicSounds)
                {
                    if (list.Any(s => s.name == name && s.clip != null)) continue;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/" + name + ".wav");
                    if (clip == null) { missing.Add(name); continue; }
                    list.RemoveAll(s => s.name == name);
                    list.Add(new BallValleyStage.NamedSound { name = name, clip = clip });
                    added.Add(name);
                }
                stage.sounds = list.ToArray();
                return $"Sonic Boom {on} (ball size {stage.sonicBallSize}, player size {stage.sonicPlayerSize}, shake within " +
                       $"{stage.sonicShakeNear} m); sounds added: {(added.Count > 0 ? string.Join(", ", added) : "none (already there)")}" +
                       (missing.Count > 0 ? "; NO FILE: " + string.Join(", ", missing) : "");
            });
        }

        private static bool Edit(System.Func<BallValleyStage, string> change)
        {
            if (EditorApplication.isPlaying) { Debug.LogError($"{Log} Stop play mode first; nothing changed."); return false; }
            string path = BallValleyMenu.PrefabPath;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogError($"{Log} No {path}: run Tools > 429 Game > Ball Valley > Set Up Ball Valley first. Nothing changed.");
                return false;
            }
            var root = PrefabUtility.LoadPrefabContents(path);
            string note;
            bool saved;
            try
            {
                var stage = root.GetComponent<BallValleyStage>();
                if (stage == null)
                {
                    Debug.LogError($"{Log} {path} has no Ball Valley Stage. Nothing changed.");
                    return false;
                }
                note = change(stage);
                PrefabUtility.SaveAsPrefabAsset(root, path, out saved);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            if (!saved)
            {
                Debug.LogError($"{Log} Could not save {path}.");
                return false;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log} {path}: {note}. Prefab only: the scene is untouched.", AssetDatabase.LoadAssetAtPath<GameObject>(path));
            return true;
        }
    }
}
