using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Rooms > Room Choice Hats (docs/clover-choices/429-Witch-Hats.md): the look of the three hats on the
    /// hat tables (Hat_Blue, Hat_Green, Hat_Black). The models are the user's: Tools/Art/WitchHats/Room_Choice_Hats.blend,
    /// written to Unity by export_hats.py next to it.
    /// - Check: says what Apply would change, and changes nothing.
    /// - Apply: import settings, one material for all three, then on each prefab's root the mesh, the material and the
    ///   collider's shape, and its glow (GrowthParticles) off (user, 2026-12-24: "remove the aura glow of them hats, they are
    ///   too much and not needed"). Nothing else: lifting a hat still chooses the room, and the names, FSMs, sounds, weight
    ///   and grabbing stay as they are. What isn't known is reported and kept. Run again: nothing changes.
    /// - Back To The Old Hats: the first meshes, material and glow again (their files are kept; the cloth hanger wears them too).
    /// </summary>
    public static class RoomChoiceHatsMenu
    {
        private const string Tag = "[Room Choice Hats]";
        private const string Root = "Tools/429 Game/Rooms/Room Choice Hats/";
        public const string Folder = "Assets/Models/RoomChoiceHats/";
        public const string MaterialPath = Folder + "Room_Hat_Mat.mat";
        private const string PalettePath = Folder + "Room_Hat_Palette.png";
        private const string OldMaterialPath = "Assets/Materials/Bedroom_Set_2_Mat.mat";
        private const string OldFolder = "Assets/Models/Livingroom_Stuffs/";

        // Each hat: its colour, the model it showed first, and the model its collider had (blue's was green's).
        private static readonly (string colour, string look, string shape)[] Hats =
        {
            ("Blue", "Hat_Coal", "Hat_Green"), ("Green", "Hat_Green", "Hat_Green"), ("Black", "Hat_Black", "Hat_Black"),
        };

        public static string PrefabPath(string colour) => $"Assets/Prefabs/Items/Hat_{colour}.prefab";
        public static string ModelPath(string colour) => $"{Folder}Room_Hat_{colour}.fbx";

        [MenuItem(Root + "Check (Changes Nothing)", false, 0)]
        private static void CheckMenu() => Run(false);

        [MenuItem(Root + "Apply", false, 1)]
        private static void ApplyMenu() => Run(true);

        [MenuItem(Root + "Back To The Old Hats", false, 20)]
        private static void BackMenu() => Run(true, true);

        /// <summary>Check or apply (or go back). Returns what it said.</summary>
        public static string Run(bool apply, bool back = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning($"{Tag} Not in Play mode or while scripts compile. Nothing changed.");
                return "busy";
            }
            var job = new Job { apply = apply, back = back };
            try
            {
                if (job.Prepare()) foreach (var h in Hats) job.Hat(h.colour, h.look, h.shape);
            }
            catch (Exception e) { job.Odd("Stopped: " + e); }
            return job.End();
        }

        private class Job
        {
            public bool apply, back;
            private readonly StringBuilder said = new();
            private int changes, right, odd;
            private Material mine, old;

            private void Change(string what) { changes++; said.AppendLine((apply ? "  changed: " : "  would change: ") + what); }
            public void Odd(string what) { odd++; said.AppendLine("  LOOK AT: " + what); }

            public string End()
            {
                string s = $"{Tag} {(apply ? back ? "Back to the old hats" : "Apply" : "Check")}: {changes} {(apply ? "changed" : "to change")}, {right} right already, {odd} to look at.\n{said}";
                if (odd > 0) Debug.LogWarning(s); else Debug.Log(s);
                return s;
            }

            public bool Prepare()
            {
                old = AssetDatabase.LoadAssetAtPath<Material>(OldMaterialPath);
                if (old == null) { Odd($"no {OldMaterialPath}. Nothing was done."); return false; }
                mine = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
                if (back) return true;
                Palette();
                if (mine == null)
                {
                    Change($"{MaterialPath}: made");
                    if (apply) mine = MakeMaterial();
                }
                foreach (var h in Hats) Import(ModelPath(h.colour));
                if (apply && mine == null) { Odd("the hats' material could not be made. Nothing else was done."); return false; }
                return true;
            }

            private void Palette()
            {
                if (AssetImporter.GetAtPath(PalettePath) is not TextureImporter t) { Odd($"no {PalettePath}"); return; }
                if (t.sRGBTexture && !t.mipmapEnabled && t.wrapMode == TextureWrapMode.Clamp && t.filterMode == FilterMode.Bilinear &&
                    t.textureCompression == TextureImporterCompression.Uncompressed && t.alphaSource == TextureImporterAlphaSource.None) { right++; return; }
                Change($"{PalettePath}: import settings");
                if (!apply) return;
                t.sRGBTexture = true;
                t.mipmapEnabled = false;                    // (flat patches of colour: a small one would mix the columns)
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.alphaSource = TextureImporterAlphaSource.None;
                t.SaveAndReimport();
            }

            // The old hats' shine; lit by a little of its own colour, so black still shows on the wood in a dark room.
            private static Material MakeMaterial()
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Room_Hat_Mat", enableInstancing = true };
                var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
                m.SetTexture("_BaseMap", palette);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", 0.25f);
                m.SetTexture("_EmissionMap", palette);
                m.SetColor("_EmissionColor", new Color(0.12941177f, 0.12941177f, 0.12941177f));
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                AssetDatabase.CreateAsset(m, MaterialPath);
                AssetDatabase.SaveAssetIfDirty(m);
                return AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            }

            private void Import(string path)
            {
                if (AssetImporter.GetAtPath(path) is not ModelImporter m) { Odd($"no {path}"); return; }
                var slot = new AssetImporter.SourceAssetIdentifier(typeof(Material), "Room_Hat_Mat");
                bool mapped = m.GetExternalObjectMap().TryGetValue(slot, out var to) && to != null && to == mine;
                if (mapped && !m.importAnimation && m.animationType == ModelImporterAnimationType.None && !m.importCameras && !m.importLights && !m.importBlendShapes &&
                    m.importTangents == ModelImporterTangents.None && m.importNormals == ModelImporterNormals.Import && !m.isReadable) { right++; return; }
                Change($"{path}: import settings");
                if (!apply) return;
                m.animationType = ModelImporterAnimationType.None;
                m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = m.importVisibility = false;
                m.importNormals = ModelImporterNormals.Import;
                m.importTangents = ModelImporterTangents.None;
                m.isReadable = false;
                m.AddRemap(slot, mine);
                m.SaveAndReimport();
            }

            private static Mesh MeshOf(string path, string name = null) =>
                AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => name == null || m.name == name);

            /// <summary>Gives one hat its look and its collider's shape (these three fields only, on the prefab's root), and its glow off.</summary>
            public void Hat(string colour, string look, string shape)
            {
                string path = PrefabPath(colour), name = "Hat_" + colour;
                var hat = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (hat == null) { Odd($"no {path}"); return; }
                Mesh oldLook = MeshOf(OldFolder + look + ".fbx"), oldShape = MeshOf(OldFolder + shape + ".fbx");
                Mesh newLook = MeshOf(ModelPath(colour), "Room_Hat_" + colour), newShape = MeshOf(ModelPath(colour), $"Room_Hat_{colour}_Collider");
                if (oldLook == null || oldShape == null || !back && (newLook == null || newShape == null)) { Odd($"{name}: a model is missing. Left as it is."); return; }
                if (!hat.TryGetComponent(out MeshFilter f) || !hat.TryGetComponent(out MeshRenderer r) || !hat.TryGetComponent(out MeshCollider c))
                { Odd($"{name}: no mesh, renderer or mesh collider on its root. Left as it is."); return; }
                // Only a look it was given before: a hat somebody changed by hand is kept.
                bool known = (f.sharedMesh == oldLook || newLook != null && f.sharedMesh == newLook) && (c.sharedMesh == oldShape || newShape != null && c.sharedMesh == newShape) &&
                             r.sharedMaterials.Length == 1 && (r.sharedMaterial == old || mine != null && r.sharedMaterial == mine) && c.convex && !c.isTrigger;
                if (!known) { Odd($"{name}: its mesh, material or collider isn't one of the hats' ({Name(f.sharedMesh)}, {Name(r.sharedMaterial)}, {Name(c.sharedMesh)}). Left as it is."); return; }

                int before = changes;
                Set(f, "m_Mesh", back ? oldLook : newLook, $"{name}: mesh");
                Set(r, "m_Materials.Array.data[0]", back ? old : mine, $"{name}: material");
                Set(c, "m_Mesh", back ? oldShape : newShape, $"{name}: collider");
                Glow(hat, name);
                if (apply && changes > before) AssetDatabase.SaveAssetIfDirty(hat);
            }

            // Kept in the prefab, switched off: Hat_Aura (the arena's Recipe_Hat) is copied from Hat_Black's.
            private void Glow(GameObject hat, string name)
            {
                var glow = hat.transform.Find("GrowthParticles");
                if (glow == null) { Odd($"{name}: no GrowthParticles child"); return; }
                if (glow.gameObject.activeSelf == back) { right++; return; }
                Change($"{name}: glow {(back ? "on" : "off")}");
                if (!apply) return;
                glow.gameObject.SetActive(back);
                EditorUtility.SetDirty(glow.gameObject);
            }

            private void Set(Object on, string property, Object value, string what)
            {
                var so = new SerializedObject(on);
                var p = so.FindProperty(property);
                if (value != null && p.objectReferenceValue == value) { right++; return; }
                Change($"{what} {Name(p.objectReferenceValue)} -> {(value != null ? value.name : "Room_Hat_Mat")}");
                if (!apply) return;
                p.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(on);
            }

            private static string Name(Object o) => o != null ? o.name : "nothing";
        }
    }
}
