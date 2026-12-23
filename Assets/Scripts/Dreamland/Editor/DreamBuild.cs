using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using K = Game.Dreamland.EditorTools.DreamKit;
using Object = UnityEngine.Object;

namespace Game.Dreamland.EditorTools
{
    /// <summary>
    /// Builds Dreamland's prefabs (Tools > 429 Game > Dreamland): the island out of stations, the entrance and the settings, all in
    /// Assets/Resources/Dreamland and Assets/Dreamland. Build Or Refresh only adds what isn't there: a station that exists is left
    /// exactly as it is, moved or edited by hand. Rebuild makes the stations anew where they now stand.
    /// </summary>
    public static partial class DreamBuild
    {
        public const string IslandPath = K.Resource + "/Dreamland_Island.prefab";
        public const string EntrancePath = K.Resource + "/Dreamland_Entrance.prefab";
        public const string SettingsPath = K.Resource + "/Dreamland Settings.asset";

        private readonly struct Station
        {
            public readonly string Name;
            public readonly Vector3 At;
            public readonly float Yaw;
            public readonly Action<Transform> Make;
            public Station(string name, float x, float z, float yaw, Action<Transform> make)
            {
                Name = name;
                At = new Vector3(x, 0f, z);
                Yaw = yaw;
                Make = make;
            }
        }

        // The player stands on a station's -Z side. North (the pier) = +Z.
        private static readonly List<Station> Stations = new();

        private static void List()
        {
            Stations.Clear();
            Stations.Add(new("Ground", 0f, 0f, 0f, Ground));
            Stations.Add(new("Sky", 0f, 0f, 0f, Sky));
            Stations.Add(new("Sounds", 0f, 0f, 0f, t => t.gameObject.AddComponent<DreamSound>()));
            Stations.Add(new("Return Arch", 0f, -12f, 180f, Arch));
            Stations.Add(new("Campfire", 0f, -3.2f, 0f, Campfire));
            Stations.Add(new("Candy Stump", 0.95f, -5.7f, 0f, CandyStump));
            Stations.Add(new("Tiny Pumpkin", -0.7f, -5.6f, 180f, TinyPumpkin));
            Stations.Add(new("Magic Tree", -3.1f, 3.3f, 0f, Tree));
            Stations.Add(new("Cushions", 0f, -3.2f, 0f, Cushions));
            Stations.Add(new("Gramophone", 4.6f, -8.8f, 90f, Gramophone));
            Stations.Add(new("Sky Dial", 3.5f, -11f, 135f, Dial));
            Stations.Add(new("Lanterns", 0f, 0f, 0f, Lanterns));
            Stations.Add(new("Garnish", 0f, 0f, 0f, Garnish));
            Stations.Add(new("Whale", 0f, 0f, 0f, Whale));
            MoreStations();
        }

        static partial void MoreStations();

        /// <summary>Adds what's missing; what's there stays.</summary>
        public static string Refresh() => Build(false);

        /// <summary>Every station anew, where each now stands.</summary>
        public static string Rebuild() => Build(true);

        private static string Build(bool fresh)
        {
            K.Fresh = fresh;
            K.Missing.Clear();
            foreach (var f in new[] { "", "/Meshes", "/Materials", "/Prefabs", "/Sounds" }) K.Folder(K.Root + f);
            K.Folder(K.Resource);
            if (AssetDatabase.LoadAssetAtPath<DreamSettings>(SettingsPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DreamSettings>(), SettingsPath);

            List();
            var made = new List<string>();
            bool exists = File.Exists(IslandPath);
            var root = exists ? PrefabUtility.LoadPrefabContents(IslandPath) : new GameObject("Dreamland_Island");
            try
            {
                var island = root.GetComponent<DreamIsland>();
                if (island == null) island = root.AddComponent<DreamIsland>();
                foreach (var s in Stations)
                {
                    var old = root.transform.Find(s.Name);
                    if (old != null && !fresh) continue;
                    var go = K.Child(root.transform, s.Name, s.At, new Vector3(0f, s.Yaw, 0f));
                    if (old != null)
                    {
                        go.transform.SetSiblingIndex(old.GetSiblingIndex());
                        go.transform.localPosition = old.localPosition;
                        go.transform.localRotation = old.localRotation;
                        Object.DestroyImmediate(old.gameObject);
                    }
                    s.Make(go.transform);
                    made.Add(s.Name);
                }
                Wire(root, island, fresh);
                PrefabUtility.SaveAsPrefabAsset(root, IslandPath);
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
            if (fresh || !File.Exists(EntrancePath))
            {
                var e = new GameObject("Dreamland_Entrance");
                Entrance(e.transform);
                PrefabUtility.SaveAsPrefabAsset(e, EntrancePath);
                Object.DestroyImmediate(e);
                made.Add("Entrance");
            }
            AssetDatabase.SaveAssets();
            string text = made.Count == 0 ? "Everything was there already: nothing changed." : "Made: " + string.Join(", ", made) + ".";
            if (K.Missing.Count > 0) text += " Not found: " + string.Join(", ", K.Missing) + ".";
            Debug.Log("[Dreamland] " + text);
            return text;
        }

        // What one station needs of another.
        private static void Wire(GameObject root, DreamIsland island, bool fresh)
        {
            var ground = root.transform.Find("Ground");
            if (ground != null)
            {
                island.pierFrom = ground.Find("Pier From");
                island.pierTo = ground.Find("Pier To");
                island.Arrival = ground.Find("Arrival");
                if (fresh) island.radius = Radius;
            }
            var weather = root.GetComponentInChildren<DreamWeather>(true);
            var dial = root.transform.Find("Sky Dial");
            if (weather != null && dial != null)
            {
                weather.dial = dial.GetComponentInChildren<DreamTouch>(true);
                weather.needle = dial.Find("Face/Needle");
            }
            WireMore(root, island);
        }

        /// <summary>The lowest point of a model's looks straight over (x, z) of this space, at least From high; -1 = nothing there.</summary>
        private static float LowestOver(Transform space, GameObject model, float x, float z, float from)
        {
            float best = -1f;
            foreach (var f in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = f.sharedMesh;
                if (mesh == null) continue;
                var to = space.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var v = mesh.vertices.Select(p => to.MultiplyPoint3x4(p)).ToArray();
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-7f) continue;
                    float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, w = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                    if (u < 0f || w < 0f || u + w > 1f) continue;
                    float y = u * a.y + w * b.y + (1f - u - w) * c.y;
                    if (y >= from && (best < 0f || y < best)) best = y;
                }
            }
            return best;
        }

        static partial void WireMore(GameObject root, DreamIsland island);

        // ------------------------------------------------------------------------------------------------ ground

        public const float Radius = 13.6f;

        private static readonly Vector2[][] Paths =
        {
            new Vector2[] { new(0f, -13f), new(0f, -5.4f) },
            new Vector2[] { new(0f, -1.2f), new(0.9f, 3f), new(0f, 13.5f) },
            new Vector2[] { new(-1.8f, -3.2f), new(-6f, -2.2f), new(-7.6f, 0.5f), new(-7.4f, 4f) },
            new Vector2[] { new(1.8f, -3.2f), new(5.6f, -1.5f), new(8f, 2.6f), new(9.8f, 6f) },
            new Vector2[] { new(0f, -9.2f), new(3.6f, -9.2f) },
        };

        private static float ToPath(Vector2 p)
        {
            float best = Mathf.Abs((p - new Vector2(0f, -3.2f)).magnitude - 1.9f) - 0.2f;
            foreach (var line in Paths)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], ab = line[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - a - ab * t).magnitude);
                }
            return best;
        }

        private static float Noise(float x, float y) => Mathf.PerlinNoise(x + 131.7f, y + 57.3f) * 2f - 1f;

        private static void Ground(Transform t)
        {
            // The top: small facets, a path painted into them, a wavy rim; under it the rock.
            var m = new DreamMesh();
            const int sides = 72, rings = 22;
            Vector3 P(int s, int k)
            {
                s %= sides;
                float a = s * Mathf.PI * 2f / sides, edge = Radius + 0.55f + 0.35f * Noise(Mathf.Cos(a) * 2f, Mathf.Sin(a) * 2f);
                float r = edge * Mathf.Pow(k / (float)rings, 0.85f);
                float wob = k > 0 && k < rings ? 0.16f : 0f;
                a += wob * Noise(s * 0.7f, k * 0.9f) / Mathf.Max(1f, r) * 1.4f;
                r += wob * Noise(k * 1.3f, s * 0.6f);
                return new Vector3(Mathf.Sin(a) * r, k == rings ? -0.06f : 0f, Mathf.Cos(a) * r);
            }
            void Facet(Vector3 a, Vector3 b, Vector3 c)
            {
                var mid = (a + b + c) / 3f;
                float d = ToPath(new Vector2(mid.x, mid.z)) + 0.12f * Noise(mid.x * 1.7f, mid.z * 1.7f);
                float shade = 0.62f + 0.28f * Noise(mid.x * 0.8f, mid.z * 0.8f) + 0.12f * Noise(mid.x * 6f, mid.z * 6f);
                int col = d < 0.7f ? DreamMesh.Wood : DreamMesh.Grass;
                if (d < 0.7f) shade = (d < 0.5f ? 0.44f : 0.3f) + 0.16f * Noise(mid.x * 5f, mid.z * 5f);
                else if (d < 0.95f) shade *= 0.75f;
                shade = Mathf.Clamp01(shade);
                m.Tri(a, b, c, col, shade, shade, shade);
            }
            for (int s = 0; s < sides; s++)
                for (int k = 0; k < rings; k++)
                {
                    if (k > 0) Facet(P(s, k), P(s, k + 1), P(s + 1, k + 1));
                    if (k == 0) Facet(P(s, 0), P(s, 1), P(s + 1, 1));
                    else Facet(P(s, k), P(s + 1, k + 1), P(s + 1, k));
                }
            K.Shape(t, "Top", K.Save("Dream_Island_Top", m));

            var under = new DreamMesh();
            Vector3 R(int s, int k)
            {
                s %= 36;
                float a = s * Mathf.PI * 2f / 36f;
                float edge = Radius + 0.55f + 0.35f * Noise(Mathf.Cos(a) * 2f, Mathf.Sin(a) * 2f);
                float[] share = { 1f, 1.01f, 0.9f, 0.66f, 0.4f, 0f }, down = { -0.06f, -0.55f, -1.7f, -3.8f, -6.2f, -8.4f };
                float n = 1f + 0.12f * Noise(a * 2.3f + k * 3f, k * 1.7f) * (k > 1 ? 1f : 0f);
                return new Vector3(Mathf.Sin(a) * edge * share[k] * n, down[k], Mathf.Cos(a) * edge * share[k] * n);
            }
            int[] cols = { DreamMesh.DeepGrass, DreamMesh.Bark, DreamMesh.Rock, DreamMesh.Slate, DreamMesh.Rock };
            for (int s = 0; s < 36; s++)
                for (int k = 0; k < 5; k++)
                {
                    float l0 = 0.85f - k * 0.13f, l1 = l0 - 0.13f;
                    under.Quad(R(s + 1, k + 1), R(s + 1, k), R(s, k), R(s, k + 1), cols[k], l1, l0, l0, l1);
                }
            K.Shape(t, "Under", K.Save("Dream_Island_Under", under));

            // The rim: low stones all round, open at the pier.
            var rim = new DreamMesh();
            var rnd = new System.Random(4);
            for (int i = 0; i < 74; i++)
            {
                float a = i * 360f / 74f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 6.5f) continue;
                float r = Radius + 0.12f + (float)rnd.NextDouble() * 0.12f, h = 0.26f + 0.2f * (float)rnd.NextDouble();
                var way = Quaternion.Euler(0f, a, 0f);
                rim.At(way * new Vector3(0f, h * 0.4f, r), new Vector3((float)rnd.NextDouble() * 10f - 5f, a + (float)rnd.NextDouble() * 24f - 12f, (float)rnd.NextDouble() * 10f - 5f));
                rim.Box(Vector3.zero, new Vector3(1.05f + 0.2f * (float)rnd.NextDouble(), h, 0.42f), rnd.Next(3) == 0 ? DreamMesh.Rock : DreamMesh.Stone, 0.85f, 0.3f, 0.22f);
            }
            var rimGo = K.Shape(t, "Rim Stones", K.Save("Dream_Island_Rim", rim));
            rimGo.AddComponent<MeshCollider>().sharedMesh = rimGo.GetComponent<MeshFilter>().sharedMesh;
            rimGo.layer = 14;

            // The pier: planks on posts, solid rails both sides and at the end.
            const float from = 12.6f, to = 21f, half = 1.35f;
            var pier = new DreamMesh();
            for (float z = from; z < to - 0.05f; z += 0.42f)
                pier.At(Vector3.zero).Box(new Vector3(0.02f * Noise(z * 3f, 0f), -0.05f, z + 0.2f), new Vector3(half * 2f + 0.12f * Noise(z, 3f), 0.1f, 0.38f),
                    DreamMesh.Wood, 0.62f + 0.18f * Noise(z * 2f, 9f), 0.25f);
            foreach (float x in new[] { -half, half })
            {
                for (float z = from + 0.2f; z <= to; z += 2.02f)
                {
                    pier.Stick(new Vector3(x, -3.4f, z), new Vector3(x, 0.98f, z), 0.1f, 0.08f, 6, DreamMesh.Brown);
                    pier.Ball(new Vector3(x, 1.02f, z), new Vector3(0.11f, 0.09f, 0.11f), 6, 4, DreamMesh.Brown);
                }
                foreach (float y in new[] { 0.45f, 0.88f })
                    pier.Stick(new Vector3(x, y, from + 0.1f), new Vector3(x, y, to), 0.045f, 0.045f, 5, DreamMesh.Wood, 0.4f, 0.7f);
            }
            foreach (float y in new[] { 0.45f, 0.88f })
                pier.Stick(new Vector3(-half, y, to), new Vector3(half, y, to), 0.045f, 0.045f, 5, DreamMesh.Wood, 0.4f, 0.7f);
            K.Shape(t, "Pier", K.Save("Dream_Pier", pier));
            void Wall(string name, Vector3 at, Vector3 size)
            {
                var w = K.Child(t, name, at);
                w.layer = 14;
                w.AddComponent<BoxCollider>().size = size;
            }
            float mid = (from + to) * 0.5f;
            Wall("Pier Rail West", new Vector3(-half, 0.48f, mid), new Vector3(0.12f, 0.96f, to - from));
            Wall("Pier Rail East", new Vector3(half, 0.48f, mid), new Vector3(0.12f, 0.96f, to - from));
            Wall("Pier Rail End", new Vector3(0f, 0.48f, to), new Vector3(half * 2f, 0.96f, 0.12f));

            // What it all stands on, and the same shape a hair higher for the teleport ray (as the bowling's dirt: layer and bit 31).
            var floor = new DreamMesh();
            for (int s = 0; s < 48; s++)
            {
                float a = s * Mathf.PI * 2f / 48f, b = (s + 1) * Mathf.PI * 2f / 48f, r = Radius + 0.5f;
                floor.Tri(Vector3.zero, new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r), new Vector3(Mathf.Sin(b) * r, 0f, Mathf.Cos(b) * r), 0, 1, 1, 1);
            }
            floor.Quad(new(-half, 0f, from), new(-half, 0f, to), new(half, 0f, to), new(half, 0f, from), 0, 1, 1, 1, 1);
            var floorMesh = K.Save("Dream_Floor", floor);
            var solid = K.Child(t, "Floor");
            solid.layer = 21;
            solid.AddComponent<MeshCollider>().sharedMesh = floorMesh;

            var tele = new DreamMesh();
            for (int s = 0; s < 48; s++)
            {
                float a = s * Mathf.PI * 2f / 48f, b = (s + 1) * Mathf.PI * 2f / 48f, r = Radius - 0.7f;
                tele.Tri(Vector3.zero, new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r), new Vector3(Mathf.Sin(b) * r, 0f, Mathf.Cos(b) * r), 0, 1, 1, 1);
            }
            float w2 = half - 0.4f;
            tele.Quad(new(-w2, 0f, from - 0.4f), new(-w2, 0f, to - 0.5f), new(w2, 0f, to - 0.5f), new(w2, 0f, from - 0.4f), 0, 1, 1, 1, 1);
            var teleport = K.Child(t, "Teleport Area", new Vector3(0f, 0.005f, 0f));
            teleport.layer = 31;
            var ray = teleport.AddComponent<MeshCollider>();
            ray.sharedMesh = K.Save("Dream_Teleport_Floor", tele);
            var area = teleport.AddComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea>();
            area.interactionLayers = unchecked((int)0x80000000);
            area.colliders.Clear();
            area.colliders.Add(ray);
            area.matchOrientation = UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.MatchOrientation.None;

            K.Place(t, "Pier From", new Vector3(0f, 0f, from));
            K.Place(t, "Pier To", new Vector3(0f, 0f, to));
            K.Place(t, "Arrival", new Vector3(0f, 0f, -9f));
        }

        // ------------------------------------------------------------------------------------------------ sky and clouds

        private static Material CloudMat => K.Mat("Dream_Cloud_Mat", "429/Dreamland/Cloud", null);

        private static Mesh CloudSea()
        {
            const int sides = 84, rings = 26;
            const float inner = 6f, outer = 138f;
            var points = new List<Vector3>();
            var colours = new List<Color>();
            var tris = new List<int>();
            float High(float x, float z)
            {
                float big = Noise(x * 0.05f, z * 0.05f), mid = Noise(x * 0.16f + 9f, z * 0.16f), small = Noise(x * 0.42f, z * 0.42f + 4f);
                return big * 1.1f + Mathf.Abs(mid) * 1.5f + small * 0.35f;
            }
            for (int k = 0; k <= rings; k++)
                for (int s = 0; s < sides; s++)
                {
                    float r = Mathf.Lerp(inner, outer, Mathf.Pow(k / (float)rings, 1.9f)), a = (s + (k % 2) * 0.5f) * Mathf.PI * 2f / sides;
                    float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r, h = High(x, z);
                    points.Add(new Vector3(x, h - 0.5f, z));
                    colours.Add(new Color(Mathf.Clamp01(0.12f + h * 0.36f), 0f, 0f, 1f));
                }
            for (int k = 0; k < rings; k++)
                for (int s = 0; s < sides; s++)
                {
                    int s1 = (s + 1) % sides, a = k * sides + s, b = k * sides + s1, c = (k + 1) * sides + s, d = (k + 1) * sides + s1;
                    if (k % 2 == 0) tris.AddRange(new[] { a, c, b, b, c, d });
                    else tris.AddRange(new[] { a, c, d, a, d, b });
                }
            // Puffs near the rim, and a few out in the sea.
            var rnd = new System.Random(12);
            float Rnd(float lo, float hi) => lo + (hi - lo) * (float)rnd.NextDouble();
            void Puff(Vector3 at, Vector3 size)
            {
                const int ps = 12, pr = 7;
                int n = points.Count;
                for (int k = 0; k <= pr; k++)
                    for (int s = 0; s < ps; s++)
                    {
                        float e = Mathf.PI * (k / (float)pr - 0.5f), a = (s + (k % 2) * 0.5f) * Mathf.PI * 2f / ps;
                        float bump = 1f + 0.12f * Noise(at.x + a * 1.3f, at.z + e * 1.6f);
                        points.Add(at + Vector3.Scale(size, new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e))) * bump);
                        colours.Add(new Color(Mathf.Clamp01(0.5f + 0.5f * Mathf.Sin(e)), 0f, 0f, 1f));
                    }
                for (int k = 0; k < pr; k++)
                    for (int s = 0; s < ps; s++)
                    {
                        int s1 = (s + 1) % ps, a = n + k * ps + s, b = n + k * ps + s1, c = n + (k + 1) * ps + s, d = n + (k + 1) * ps + s1;
                        if (k % 2 == 0) tris.AddRange(new[] { a, b, d, a, d, c });
                        else tris.AddRange(new[] { a, b, c, b, d, c });
                    }
            }
            for (int i = 0; i < 17; i++)
            {
                float a = i * 360f / 17f + Rnd(-7f, 7f);
                // Not in the fishing water, nor right under the pier.
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 26f) continue;
                float r = Rnd(16.5f, 21f), s = Rnd(1.3f, 2.3f);
                var at = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, Rnd(-0.2f, 0.4f), r);
                Puff(at, new Vector3(s * 1.5f, s * 0.75f, s));
                Puff(at + new Vector3(Rnd(-2f, 2f), -0.2f, Rnd(-1.5f, 1.5f)), new Vector3(s, s * 0.6f, s) * 0.8f);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = Rnd(0f, 360f), r = Rnd(34f, 95f), s = Rnd(3f, 7f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 14f && r < 55f) continue;
                Puff(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.2f, r), new Vector3(s * 1.7f, s * 0.55f, s));
            }
            string path = K.Root + "/Meshes/Dream_Cloud_Sea.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made) mesh = new Mesh { name = "Dream_Cloud_Sea" };
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (made) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material SkyMat(string name, Color top, Color mid, Color horizon, float midAt, float stars, Color moon, Color shade, float halo, Vector4? dir = null) =>
            K.Mat("Dream_Sky_" + name, "429/Dreamland/Sky", m =>
            {
                m.SetColor("_Top", top);
                m.SetColor("_Mid", mid);
                m.SetColor("_Horizon", horizon);
                m.SetFloat("_MidAt", midAt);
                m.SetFloat("_Stars", stars);
                m.SetColor("_MoonColor", moon);
                m.SetColor("_MoonShade", shade);
                m.SetFloat("_Halo", halo);
                m.SetVector("_MoonDir", dir ?? new Vector4(0.4f, 0.42f, 0.84f, 0f));
            });

        private static Color C(float r, float g, float b, float a = 1f) => new(r, g, b, a);

        private static void Sky(Transform t)
        {
            var weather = t.gameObject.AddComponent<DreamWeather>();
            var clouds = K.Shape(t, "Cloud Sea", CloudSea(), new Vector3(0f, -3.4f, 0f), default, CloudMat);
            CloudHeights(clouds);
            weather.clouds = new[] { clouds.GetComponent<Renderer>() };

            var moon = K.Child(t, "Moonlight", new Vector3(4f, 12f, 8f)).AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.LookRotation(-new Vector3(0.4f, 0.75f, -0.35f));
            weather.moon = moon;

            Color sunset = C(0.93f, 0.55f, 0.47f), night = C(0.36f, 0.33f, 0.58f), snow = C(0.5f, 0.53f, 0.72f), deep = C(0.2f, 0.18f, 0.42f);
            weather.skies = new[]
            {
                new DreamSky
                {
                    name = "Sunset", skybox = SkyMat("Sunset", C(0.3f, 0.24f, 0.52f), C(0.72f, 0.36f, 0.52f), sunset, 0.3f, 0.12f, C(1f, 0.93f, 0.8f), C(0.95f, 0.8f, 0.68f), 0.3f),
                    ambient = C(0.6f, 0.46f, 0.5f), fog = sunset, moon = C(1f, 0.74f, 0.5f), moonPower = 0.95f,
                    cloudLow = C(0.72f, 0.42f, 0.6f), cloudHigh = C(1f, 0.84f, 0.76f), dial = C(1f, 0.55f, 0.25f),
                },
                new DreamSky
                {
                    name = "Moonlight", skybox = SkyMat("Moonlight", C(0.07f, 0.07f, 0.24f), C(0.17f, 0.16f, 0.42f), night, 0.32f, 0.6f, C(1f, 0.97f, 0.86f), C(0.88f, 0.84f, 0.76f), 0.3f),
                    ambient = C(0.44f, 0.43f, 0.62f), fog = night, moon = C(0.78f, 0.84f, 1f), moonPower = 0.8f,
                    cloudLow = C(0.47f, 0.42f, 0.72f), cloudHigh = C(0.92f, 0.92f, 1f), dial = C(0.75f, 0.82f, 1f),
                },
                new DreamSky
                {
                    name = "Gentle Snow", skybox = SkyMat("Gentle_Snow", C(0.22f, 0.26f, 0.46f), C(0.35f, 0.39f, 0.6f), snow, 0.35f, 0.15f, C(0.96f, 0.97f, 1f), C(0.84f, 0.86f, 0.93f), 0.4f),
                    ambient = C(0.55f, 0.58f, 0.72f), fog = snow, fogFrom = 20f, fogTo = 110f, moon = C(0.85f, 0.9f, 1f), moonPower = 0.7f,
                    cloudLow = C(0.6f, 0.62f, 0.82f), cloudHigh = C(0.98f, 0.98f, 1f), snow = true, dial = C(1f, 1f, 1f),
                },
                new DreamSky
                {
                    name = "Starry Night", skybox = SkyMat("Starry_Night", C(0.03f, 0.03f, 0.13f), C(0.09f, 0.08f, 0.28f), deep, 0.4f, 1f, C(1f, 0.95f, 0.78f), C(0.87f, 0.8f, 0.66f), 0.22f),
                    ambient = C(0.35f, 0.34f, 0.55f), fog = deep, moon = C(0.66f, 0.7f, 1f), moonPower = 0.65f,
                    cloudLow = C(0.3f, 0.27f, 0.56f), cloudHigh = C(0.72f, 0.7f, 0.95f), dial = C(0.55f, 0.35f, 1f),
                },
            };

            var flakes = Particles(t, "Snow", K.Glow("Dream_Snow_Mat", Color.white, K.SoftDot(), false), 160);
            {
                var main = flakes.main;
                main.startLifetime = 7f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
                main.startColor = new Color(1f, 1f, 1f, 0.85f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.playOnAwake = false;
                main.loop = true;
                var e = flakes.emission;
                e.rateOverTime = 22f;
                var s = flakes.shape;
                s.shapeType = ParticleSystemShapeType.Box;
                s.scale = new Vector3(13f, 0.5f, 13f);
                var v = flakes.velocityOverLifetime;
                v.enabled = true;
                v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                v.y = new ParticleSystem.MinMaxCurve(-0.85f, -0.55f);
                v.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                var n = flakes.noise;
                n.enabled = true;
                n.strength = 0.25f;
                n.frequency = 0.4f;
                n.quality = ParticleSystemNoiseQuality.Low;
            }
            weather.snow = flakes;

            // Other islands, far off in the haze.
            void Far(string name, float bearing, float distance, float high, float scale, bool tree)
            {
                var at = Quaternion.Euler(0f, bearing, 0f) * new Vector3(0f, high, distance);
                var i = K.Child(t, name, at, new Vector3(0f, bearing * 3f, 0f));
                i.transform.localScale = Vector3.one * scale;
                Nested(i.transform, K.P + "Bowling/Kit/SlimeBowl_Kit_Island.prefab", Vector3.zero);
                if (tree) Nested(i.transform, K.P + "BallValley/Kit/BallValley_Kit_Tree_Jelly.prefab", new Vector3(0.4f, 0f, 0.2f)).transform.localScale = Vector3.one * 0.6f;
                else Nested(i.transform, K.P + "Bowling/Kit/SlimeBowl_Kit_Pumpkin_Arch.prefab", Vector3.zero).transform.localScale = Vector3.one * 0.7f;
            }
            Far("Far Island 1", -38f, 62f, 5f, 2.6f, true);
            Far("Far Island 2", 58f, 74f, 9f, 2.2f, false);
            Far("Far Island 3", 118f, 66f, 2f, 2.8f, true);
            Far("Far Island 4", -112f, 80f, 11f, 3f, true);
            Far("Far Island 5", 172f, 70f, 6f, 2.4f, false);
        }

        /// <summary>A look-only copy of a kit prefab (no colliders).</summary>
        private static GameObject Nested(Transform parent, string path, Vector3 at, float yaw = 0f)
        {
            var asset = K.Load<GameObject>(path);
            if (asset == null) return K.Child(parent, "Missing", at);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.localPosition = at;
            go.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static ParticleSystem Particles(Transform parent, string name, Material mat, int most, Vector3 at = default)
        {
            var ps = K.Child(parent, name, at).AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.maxParticles = most;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 0.3f;
            return ps;
        }
    }
}
