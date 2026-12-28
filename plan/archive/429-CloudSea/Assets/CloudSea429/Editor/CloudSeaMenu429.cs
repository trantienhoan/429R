using System;
using Game.Rooms;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.EditorTools
{
    public static class CloudSeaMenu429
    {
        const string Dir = "Assets/CloudSea429/";
        const string Menu = "Tools/429 Game/Rooms/Cloud Sea/";
        const string Child = "Cloud Sea 429";
        static readonly string[] Kits = {"Bedroom_Kit_Base", "Livingroom_Kit_Base"};

        [MenuItem(Menu + "Install or refresh")]
        static void Install() => Apply(true);
        [MenuItem(Menu + "Remove from kits")]
        static void Remove() => Apply(false);

        static void Apply(bool install)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
            string PathOf(string kit) => "Assets/Prefabs/Bases/" + kit + ".prefab";
            foreach (var kit in Kits)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(kit));
                if (!asset || (install && !asset.GetComponentInChildren<FloorEdgeFade>(true)))
                    throw new InvalidOperationException("Check the prefab and Floor Edge Fade on " + kit);
            }
            var mat = install ? MaterialAsset() : null;
            var mesh = install ? MeshAsset() : null;
            foreach (var kit in Kits)
            {
                string path = PathOf(kit);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var edge = root.GetComponentInChildren<FloorEdgeFade>(true);
                    if (!edge) continue;
                    var old = edge.transform.Find(Child);
                    if (old && !old.GetComponent<CloudSea429>()) throw new InvalidOperationException("Name conflict on "+kit);
                    if (!install)
                    {
                        if (!old) continue;
                        UnityEngine.Object.DestroyImmediate(old.gameObject);
                    }
                    else
                    {
                        var go = old ? old.gameObject : new GameObject(Child);
                        go.transform.SetParent(edge.transform, false);
                        var bottom = new SerializedObject(edge).FindProperty("bottom");
                        if (bottom == null) throw new InvalidOperationException("Check FloorEdgeFade.bottom");
                        go.transform.localPosition = Vector3.up * (bottom.floatValue - .85f);
                        go.layer = edge.gameObject.layer;
                        if (!go.TryGetComponent<MeshFilter>(out var filter)) filter = go.AddComponent<MeshFilter>();
                        filter.sharedMesh = mesh;
                        if (!go.TryGetComponent<CloudSea429>(out var sea)) sea = go.AddComponent<CloudSea429>();
                        sea.edge = edge.GetComponent<MeshRenderer>();
                        var r = go.GetComponent<MeshRenderer>();
                        r.sharedMaterial = mat;
                        r.shadowCastingMode = ShadowCastingMode.Off;
                        r.receiveShadows = false;
                        r.lightProbeUsage = LightProbeUsage.Off;
                        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                    if (!ok) throw new InvalidOperationException("Save failed for " + kit);
                    Debug.Log("Cloud Sea " + (install ? "installed on " : "removed from ") + kit);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        static Material MaterialAsset()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+"Sea.mat");
            if (mat) return mat;
            var shader = Shader.Find("429/Rooms/CloudSea429");
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(Dir+"Editor/Relief.bytes");
            if (!shader || !data || data.bytes.Length != 512*512) throw new InvalidOperationException("Check CloudSea429 import.");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Cloud.asset");
            if (!tex)
            {
                tex = new Texture2D(512,512,TextureFormat.R8,true,true)
                    { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
                tex.SetPixelData(data.bytes,0);
                tex.Apply(true,false);
                AssetDatabase.CreateAsset(tex,Dir+"Cloud.asset");
            }
            mat = new Material(shader);
            mat.SetTexture("_Cloud",tex);
            AssetDatabase.CreateAsset(mat,Dir+"Sea.mat");
            return mat;
        }

        static Mesh MeshAsset()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"Sheet.asset");
            if (mesh) return mesh;
            mesh = new Mesh();
            mesh.vertices = new[] {new Vector3(-64,0,-64),new Vector3(-64,0,64),
                                   new Vector3(64,0,64),new Vector3(64,0,-64)};
            mesh.triangles = new[] {0,1,2,0,2,3};
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,Dir+"Sheet.asset");
            return mesh;
        }
    }
}
