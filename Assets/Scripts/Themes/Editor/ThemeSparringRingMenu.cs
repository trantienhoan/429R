using System.Collections.Generic;
using Game.Bonus.Editor;
using Game.Themes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Theme > Christmas Setup > 26 Sparring Ring (user pick S1, 2026-12-15: "Christmas ring": the
    /// Boxing Snowman fights in a ring, not in the open Playroom). Re-runnable:
    /// - builds Sparring_Xmas_Ring.prefab (Assets/Themes/Christmas): 4 corner posts (the Boxing Gate's rooftop light poles,
    ///   1.3 m), 3 tiers of ropes (the Boxing Gate's rope material), and strings of coloured fairy lights draped under the
    ///   top two ropes (the back road's bulb colours and glow). 3.8 m across. A look only: no colliders, no lights.
    /// - a theme row on Sparring_Round: Sparring Round's Christmas Ring = that prefab at Christmas, empty at Halloween
    ///   (note "Sparring Ring"). The round makes it between the player and the man as he stacks up, turned to the player,
    ///   and takes it away at the end.
    /// Works with the theme on Christmas (the slot is new: its Halloween value is empty either way).
    /// </summary>
    public static class ThemeSparringRingMenu
    {
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/26 Sparring Ring";
        public const string Note = "Sparring Ring";
        private const string RoundPath = "Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab";
        public const string RingPath = "Assets/Themes/Christmas/Sparring_Xmas_Ring.prefab";
        private const string BulbMeshPath = "Assets/Themes/Christmas/Sparring_Xmas_Ring_Bulbs.asset";
        private const string PostPath = "Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_Light_Pole.prefab";
        private const string RopeMatPath = "Assets/Materials/Sparring/Pumpkin_Man_Glove_Mat.mat";

        // Half the ring's width (posts on the corners), the posts' height, the ropes.
        private const float PostAt = 1.9f;
        private const float PostHeight = 1.3f;
        private static readonly float[] RopeHeights = { 0.45f, 0.8f, 1.15f };
        private const float RopeThickness = 0.045f;
        // The fairy lights: under these ropes, hanging this far at the middle of a side, a bulb every this many metres.
        private static readonly float[] LightRopes = { 1.15f, 0.8f };
        private const float LightSag = 0.1f;
        private const float BulbSpacing = 0.25f;
        // Close up (the road's bulbs are seen from far): a bulb and its halo this big, in metres.
        private const float BulbSize = 0.06f;
        private const float HaloSize = 0.16f;

        [MenuItem(MenuPath, false, 65)]
        private static void Menu() => Build();

        [MenuItem(MenuPath, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var post = AssetDatabase.LoadAssetAtPath<GameObject>(PostPath);
            var ropeMat = AssetDatabase.LoadAssetAtPath<Material>(RopeMatPath);
            var glow = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.BulbGlowPath);
            var side = AssetDatabase.LoadAssetAtPath<Game.Runner.BackRoadSide>(ThemeBackRoadSideMenu.SidePath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RoundPath) == null || post == null || ropeMat == null)
                return Log($"missing one of {RoundPath}, {PostPath}, {RopeMatPath}: nothing changed.");

            // The bulbs' mesh (an asset of its own, rebuilt).
            Mesh bulbs = null;
            if (glow != null && side != null && side.bulbColours != null && side.bulbColours.Length > 0)
            {
                bulbs = SnowmanBridgeSetupMenu.MeshAsset(BulbMeshPath, "Sparring_Xmas_Ring_Bulbs");
                BulbsMesh(bulbs, side);
                EditorUtility.SetDirty(bulbs);
            }

            // The ring, built in a preview scene (the open scene isn't touched).
            var preview = EditorSceneManager.NewPreviewScene();
            GameObject ring;
            int ropes = 0;
            try
            {
                var root = new GameObject("Sparring_Xmas_Ring");
                SceneManager.MoveGameObjectToScene(root, preview);
                var corners = new[]
                {
                    new Vector3(-PostAt, 0f, -PostAt), new Vector3(PostAt, 0f, -PostAt),
                    new Vector3(PostAt, 0f, PostAt), new Vector3(-PostAt, 0f, PostAt),
                };
                for (int i = 0; i < corners.Length; i++)
                {
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(post, root.transform);
                    p.name = "Post " + (i + 1);
                    p.transform.localPosition = corners[i];
                    p.transform.localRotation = Quaternion.Euler(0f, 45f + 90f * i, 0f);
                    var b = Bounds(p);
                    if (b.size.y > 0.01f)
                    {
                        p.transform.localScale *= PostHeight / b.size.y;
                        b = Bounds(p);
                        p.transform.position += new Vector3(corners[i].x - b.center.x, -b.min.y, corners[i].z - b.center.z);
                    }
                    foreach (var c in p.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    foreach (var l in p.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
                }
                foreach (float h in RopeHeights)
                {
                    for (int i = 0; i < corners.Length; i++)
                    {
                        var a = corners[i] + Vector3.up * h;
                        var b = corners[(i + 1) % corners.Length] + Vector3.up * h;
                        var rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        Object.DestroyImmediate(rope.GetComponent<Collider>());
                        rope.name = $"Rope {h:0.00} {i + 1}";
                        rope.transform.SetParent(root.transform, false);
                        rope.transform.localPosition = (a + b) * 0.5f;
                        rope.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                        rope.transform.localScale = new Vector3(RopeThickness, (b - a).magnitude * 0.5f, RopeThickness);
                        var r = rope.GetComponent<MeshRenderer>();
                        r.sharedMaterial = ropeMat;
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        ropes++;
                    }
                }
                if (bulbs != null)
                {
                    var lights = new GameObject("Fairy Lights");
                    lights.transform.SetParent(root.transform, false);
                    lights.AddComponent<MeshFilter>().sharedMesh = bulbs;
                    var r = lights.AddComponent<MeshRenderer>();
                    r.sharedMaterial = glow;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                ring = PrefabUtility.SaveAsPrefabAsset(root, RingPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
            if (ring == null) return Log("could not save " + RingPath + ": nothing else changed.");

            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            ThemeMenu.SetOnPrefab(pack, RoundPath, "", "SparringRound", "christmasRing", ThemeValueKind.Object, ring, note: Note);
            AssetDatabase.SaveAssets();
            return Log($"{RingPath}: 4 posts, {ropes} ropes, {(bulbs != null ? bulbs.vertexCount / 16 + " fairy lights" : "no fairy lights (no Back Road Side colours)")}; " +
                       $"theme row on Sparring_Round (Christmas Ring); theme now {ThemeMenu.Current}, the pack has {pack.swaps.Count} rows.");
        }

        // Coloured bulbs (a halo and a bulb, crossed both ways) hanging under the lit ropes, sagging between the posts.
        private static void BulbsMesh(Mesh mesh, Game.Runner.BackRoadSide side)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var col = new List<Color>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            void Quad(Vector3 c, Vector3 right, Vector3 up, Vector3 normal, float size, Color colour)
            {
                int i = v.Count;
                float h = size * 0.5f;
                v.Add(c - right * h - up * h); v.Add(c - right * h + up * h); v.Add(c + right * h + up * h); v.Add(c + right * h - up * h);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, 1f)); uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(1f, 0f));
                for (int k = 0; k < 4; k++) { col.Add(colour); n.Add(normal); }
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            var corners = new[]
            {
                new Vector3(-PostAt, 0f, -PostAt), new Vector3(PostAt, 0f, -PostAt),
                new Vector3(PostAt, 0f, PostAt), new Vector3(-PostAt, 0f, PostAt),
            };
            int j = 0;
            foreach (float h in LightRopes)
            {
                for (int i = 0; i < corners.Length; i++)
                {
                    var a = corners[i];
                    var b = corners[(i + 1) % corners.Length];
                    var along = (b - a).normalized;
                    var outward = Vector3.Cross(Vector3.up, along).normalized;
                    float length = (b - a).magnitude;
                    int count = Mathf.Max(2, Mathf.RoundToInt(length / BulbSpacing));
                    for (int k = 1; k < count; k++, j++)
                    {
                        float u = k / (float)count;
                        var c = Vector3.Lerp(a, b, u) + Vector3.up * (h - RopeThickness - 0.03f - LightSag * 4f * u * (1f - u));
                        var colour = side.bulbColours[j % side.bulbColours.Length];
                        var halo = colour;
                        halo.a = side.bulbHaloAlpha;
                        Quad(c, along, Vector3.up, outward, HaloSize, halo);
                        Quad(c, along, Vector3.up, outward, BulbSize, colour);
                        Quad(c, outward, Vector3.up, along, HaloSize, halo);
                        Quad(c, outward, Vector3.up, along, BulbSize, colour);
                    }
                }
            }
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetNormals(n);
            var tangents = new List<Vector4>();
            for (int i = 0; i < v.Count; i++) tangents.Add(new Vector4(1f, 0f, 0f, -1f));
            mesh.SetTangents(tangents);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        private static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static string Log(string text)
        {
            text = "[Sparring Ring] " + text;
            Debug.Log(text);
            return text;
        }
    }
}
