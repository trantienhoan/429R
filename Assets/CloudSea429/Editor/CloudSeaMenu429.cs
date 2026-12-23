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
            var shore = install ? ShoreAsset(mat) : null;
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
                        sea.shore = shore;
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

        // The bank over the floor's edge: only the texture and its wisps; CloudSea429 passes the sea's colours on.
        static Material ShoreAsset(Material sea)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir+"Shore.mat");
            if (mat) return mat;
            var shader = Shader.Find("429/Rooms/CloudShore429");
            if (!shader) throw new InvalidOperationException("Check CloudShore429 import.");
            mat = new Material(shader);
            mat.SetTexture("_Cloud",sea.GetTexture("_Cloud"));
            AssetDatabase.CreateAsset(mat,Dir+"Shore.mat");
            return mat;
        }

        static Mesh MeshAsset()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"Sheet.asset");
            // Rings round the room, close together where the sheet rises to the horizon (the shader bends it there).
            const int Around = 72;
            var rings = new System.Collections.Generic.List<float> {5,10,13};
            for (float r = 15; r <= 51; r += 2) rings.Add(r);
            rings.Add(64);
            int count = 1 + rings.Count*Around;
            if (mesh && mesh.vertexCount == count) return mesh;
            var points = new Vector3[count];
            var tris = new System.Collections.Generic.List<int>();
            for (int k = 0; k < rings.Count; k++)
                for (int a = 0; a < Around; a++)
                {
                    float angle = a*Mathf.PI*2/Around;
                    points[1+k*Around+a] = new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*rings[k];
                    int here = 1+k*Around+a, next = 1+k*Around+(a+1)%Around;
                    if (k == 0) tris.AddRange(new[] {0,here,next});
                    else tris.AddRange(new[] {here-Around,here,next, here-Around,next,next-Around});
                }
            bool made = !mesh;
            if (made) mesh = new Mesh();
            mesh.Clear();
            mesh.vertices = points;
            mesh.SetTriangles(tris,0);
            mesh.bounds = new Bounds(Vector3.up*3,new Vector3(128,12,128));
            if (made) AssetDatabase.CreateAsset(mesh,Dir+"Sheet.asset");
            else { EditorUtility.SetDirty(mesh); AssetDatabase.SaveAssetIfDirty(mesh); }
            return mesh;
        }
    }
}
