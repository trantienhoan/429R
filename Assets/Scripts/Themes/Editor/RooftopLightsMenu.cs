using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Themes;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// The rooftop's candle and lantern post in the game's style (owner, 2026-12-29: "the candle in rooftop stage, help me re-new
    /// it to our style"; GPT's sheet plan/art/429-Whack-and-Rooftop.png). Tools > 429 Game > Themes > Rooftop Lights: New Look
    /// gives Candle_Fat an ivory candle on a navy dish, and Rooftop_Pole_Light and what it breaks into a navy post with gold bands,
    /// scrolls and small ivory candles; between them hangs a clover lantern at Christmas and the old carved pumpkin otherwise (two
    /// parts, theme rows). Only meshes and materials change: colliders, flames, lights, sounds and FSMs stay. What the parts wore
    /// before is written down in Tools/Art/Rooftop_Lights/old_looks.json, and Old Look puts it back. Made by
    /// Tools/Art/Rooftop_Lights/model.py. Safe to run again.
    /// Lantern Falls With Its Post (owner, 2026-12-30: "Let the lantern fall when its post breaks") adds Let It Fall to the post's
    /// Health FSM, state Activate Parts: the lantern's Rigidbody is frozen in place, so it used to stay in the air, spinning.
    /// Lantern Stays In The Air takes it out again. Neither look changes it.
    /// </summary>
    public static class RooftopLightsMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Rooftop Lights: ";
        public const string ModelPath = "Assets/Models/Rooftop/Lights/Rooftop_Lights.fbx";
        /// <summary>The stool's and the workbench's own finish: vertex colours.</summary>
        public const string FinishPath = "Assets/Themes/Christmas/Materials/Greenheart_Mat.mat";
        private const string RecordPath = "Tools/Art/Rooftop_Lights/old_looks.json", Note = "Rooftop Lights";
        private const string CandlePath = "Assets/Prefabs/Light/Candle_Fat.prefab", PostPath = "Assets/Prefabs/Light/Rooftop_Pole_Light.prefab";
        private const string DropPath = "Assets/Prefabs/Items/Broken_Stuffs/Rooftop_Pole_Light_Drop.prefab", PumpkinMatPath = "Bedroom_Set_1_Mat";
        private const string Clover = "Clover_Lantern", Pumpkin = "Pumpkin_Lantern", Hanging = "Rooftop_Pole_Light_Part";

        // Prefab, part, its new mesh.
        private static readonly (string prefab, string part, string mesh)[] Parts =
        {
            (CandlePath, "Candle_Fat", "Candle_Ivory"),
            (PostPath, "Rooftop_Pole_Light", "Lantern_Post"),
            (PostPath, Hanging, "Lantern_Hanging"),
            (DropPath, "Rooftop_Pole_Light_Drop.000", "Lantern_Post_Low"),
            (DropPath, "Rooftop_Pole_Light_Drop.001", "Lantern_Arm"),
            (DropPath, "Rooftop_Pole_Light_Drop.002", "Lantern_Post_High"),
        };

        [Serializable]
        private class Look
        {
            public string part, mesh;
            public string[] materials;
        }

        [Serializable]
        private class Record
        {
            public List<Look> looks = new();
        }

        [MenuItem(MenuPath + "New Look")]
        private static void NewMenu() => Debug.Log("[Rooftop Lights] " + NewLook());

        [MenuItem(MenuPath + "Old Look")]
        private static void OldMenu() => Debug.Log("[Rooftop Lights] " + OldLook());

        [MenuItem(MenuPath + "New Look", true)]
        [MenuItem(MenuPath + "Old Look", true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(MenuPath + "Lantern Falls With Its Post")]
        private static void FallsMenu() => Debug.Log("[Rooftop Lights] " + LanternFalls(true));

        [MenuItem(MenuPath + "Lantern Stays In The Air")]
        private static void StaysMenu() => Debug.Log("[Rooftop Lights] " + LanternFalls(false));

        [MenuItem(MenuPath + "Lantern Falls With Its Post", true)]
        [MenuItem(MenuPath + "Lantern Stays In The Air", true)]
        private static bool CanRunLantern() => CanRun();

        public static string LanternFalls(bool falls)
        {
            if (!CanRun()) return "Stop Play first.";
            var root = PrefabUtility.LoadPrefabContents(PostPath);
            try
            {
                var fsm = root.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Health");
                var lantern = root.transform.Find(Hanging);
                if (fsm != null && !fsm.Fsm.Initialized) fsm.Fsm.Init(fsm);
                var breaks = fsm != null ? fsm.Fsm.GetState("Activate Parts") : null;
                if (breaks == null || lantern == null) return "No Health > Activate Parts or no " + Hanging + " in " + PostPath + ": nothing changed.";
                breaks.LoadActions();
                if (breaks.Actions.OfType<LetItFall>().Any() == falls) return falls ? "The lantern falls already." : "The lantern stays in the air already.";
                if (falls)
                {
                    // After Set Parent: by then it's off the post, which is gone in the next state.
                    var fall = new LetItFall();
                    fall.Reset();
                    fall.gameObject = new FsmOwnerDefault { OwnerOption = OwnerDefaultOption.SpecifyGameObject, GameObject = new FsmGameObject { Value = lantern.gameObject } };
                    breaks.Actions = breaks.Actions.Append(fall).ToArray();
                }
                else breaks.Actions = breaks.Actions.Where(a => a is not LetItFall).ToArray();
                breaks.SaveActions();
                EditorUtility.SetDirty(fsm);
                PrefabUtility.SaveAsPrefabAsset(root, PostPath);
                return falls ? "The lantern falls when its post breaks." : "The lantern stays in the air when its post breaks.";
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>One of the model's meshes by name.</summary>
        public static Mesh MeshOf(string name)
        {
            ImportSettings();
            return AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().FirstOrDefault(m => m.name == name);
        }

        public static string NewLook()
        {
            if (!CanRun()) return "Stop Play first.";
            var finish = AssetDatabase.LoadAssetAtPath<Material>(FinishPath);
            var missing = Parts.Select(p => p.mesh).Append(Clover).Append(Pumpkin).Where(m => MeshOf(m) == null).ToList();
            if (finish == null || missing.Count > 0) return $"No {FinishPath} or no {string.Join(", ", missing)} in {ModelPath}: nothing changed.";
            var record = File.Exists(RecordPath) ? JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath)) : new Record();
            Material pumpkin = null;
            string said = Change((root, spec, filter, look) =>
            {
                if (AssetDatabase.GetAssetPath(filter.sharedMesh) != ModelPath)
                {
                    record.looks.RemoveAll(l => l.part == spec.part);
                    record.looks.Add(new Look { part = spec.part, mesh = IdOf(filter.sharedMesh), materials = look.sharedMaterials.Select(IdOf).ToArray() });
                }
                if (spec.part == Hanging)
                {
                    pumpkin = look.sharedMaterials.FirstOrDefault(m => m != null && m.name == PumpkinMatPath);
                    if (pumpkin == null) pumpkin = record.looks.First(l => l.part == Hanging).materials.Select(At<Material>).FirstOrDefault(m => m != null && m.name == PumpkinMatPath);
                    Hang(filter.transform, look, Clover, new[] { finish }, false);
                    Hang(filter.transform, look, Pumpkin, new[] { finish, pumpkin }, true);
                }
                filter.sharedMesh = MeshOf(spec.mesh);
                look.sharedMaterials = new[] { finish };
                return spec.part + " new";
            });
            File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            ThemeMenu.SetRows(pack, PostPath, new List<ThemeSwap> { Row(Clover, true), Row(Pumpkin, false) });
            AssetDatabase.SaveAssets();
            return said + $"pumpkin in {(pumpkin != null ? pumpkin.name : "NO MATERIAL")}, theme now {ThemeMenu.Current}, the pack has {pack.swaps.Count} rows.";
        }

        public static string OldLook()
        {
            if (!CanRun()) return "Stop Play first.";
            if (!File.Exists(RecordPath)) return "Nothing written down in " + RecordPath + ".";
            var record = JsonUtility.FromJson<Record>(File.ReadAllText(RecordPath));
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            var post = AssetDatabase.LoadAssetAtPath<GameObject>(PostPath);
            int rows = ThemeMenu.RemoveRows(pack, pack.swaps.Where(r => r.asset == post && r.note == Note).ToList());
            string said = Change((root, spec, filter, look) =>
            {
                var was = record.looks.FirstOrDefault(l => l.part == spec.part);
                var mesh = was != null ? At<Mesh>(was.mesh) : null;
                if (mesh == null) return spec.part + " isn't written down";
                foreach (string name in new[] { Clover, Pumpkin })
                    if (spec.part == Hanging && filter.transform.Find(name) is { } old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                filter.sharedMesh = mesh;
                look.sharedMaterials = was.materials.Select(At<Material>).ToArray();
                return spec.part + " old";
            });
            AssetDatabase.SaveAssets();
            return said + rows + " theme rows removed.";
        }

        private static string Change(Func<GameObject, (string prefab, string part, string mesh), MeshFilter, MeshRenderer, string> dress)
        {
            string said = "";
            foreach (var group in Parts.GroupBy(p => p.prefab))
            {
                var root = PrefabUtility.LoadPrefabContents(group.Key);
                try
                {
                    foreach (var spec in group)
                    {
                        var part = root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == spec.part || (f.gameObject == root && spec.part == Path.GetFileNameWithoutExtension(spec.prefab)));
                        said += part == null || !part.TryGetComponent(out MeshRenderer look) ? "NO " + spec.part + ", " : dress(root, spec, part, look) + ", ";
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, group.Key);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            return said;
        }

        private static void Hang(Transform on, MeshRenderer like, string name, Material[] mats, bool shown)
        {
            if (on.Find(name) != null) return;
            var go = new GameObject(name) { layer = on.gameObject.layer };
            go.transform.SetParent(on, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshOf(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = like.shadowCastingMode;
            r.receiveShadows = like.receiveShadows;
            go.SetActive(shown);
        }

        private static ThemeSwap Row(string name, bool on) => new()
        {
            path = Hanging + "/" + name, component = "GameObject", property = "m_IsActive", kind = ThemeValueKind.Active, themeFloat = on ? 1f : 0f, note = Note,
        };

        // Vertex colours only: no materials, no animation.
        private static void ImportSettings()
        {
            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer || importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = importer.importCameras = importer.importLights = importer.importBlendShapes = importer.importVisibility = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importTangents = ModelImporterTangents.None;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        private static string IdOf(UnityEngine.Object thing) =>
            thing != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(thing, out string guid, out long id) ? guid + ":" + id : "";

        private static T At<T>(string id) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(id)) return null;
            var bits = id.Split(':');
            return AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(bits[0])).OfType<T>()
                .FirstOrDefault(a => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out _, out long id2) && id2 == long.Parse(bits[1]));
        }
    }
}
