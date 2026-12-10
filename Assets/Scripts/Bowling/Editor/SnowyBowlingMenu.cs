using System.Collections.Generic;
using Game.Bonus.Editor;
using Game.Locomotion;
using UnityEditor;
using UnityEngine;

namespace Game.Bowling.EditorTools
{
    /// <summary>
    /// Gate 3's snowball bowling arena, snowy and cozy, its roads fanned out in front of the player (user 2026-12-10: "use
    /// the Daruma run road for bowling road, make it snowy, make it cozy. Make 3 roads point N, NW and NE instead of W N E").
    /// Run by Tools > 429 Game > Gates > Set Up Gate 3 Bowling on the loaded Bowling_Arena; re-runnable (what it adds is
    /// made again, what it moves is set to fixed places):
    /// - The lane pick's lanes (Lane 0, 3, 1) point N, NE, NW (0, +45, -45 degrees in the arena's X frame; lane 2 stays
    ///   behind, unused by the pick). Where they meet, a round snow plaza (Plaza Radius) covers the dirt and the roads'
    ///   first metres; each road's floor starts at Road Start (under the plaza, the three never overlap), its candy rails
    ///   at Rail Start (where the roads have parted).
    /// - Each road is the Snowman Bridge's (the Daruma run road): 4 m of snow (Snowman_Bridge_Snow_Mat_Xmas), the pink
    ///   edge glow, bulbs down both edges, candy canes every 3 m taking turns left and right, a candy-cane arch with a
    ///   garland at its entrance, one warm lamp. The kit's planks are off. All of it on the lane: it rises and hides
    ///   with it (the lane pick).
    /// - Snow on top of the kit (island, lantern posts, rocks, trestles, braziers, the gates at the roads' ends): copies of
    ///   their materials on the snow shader, their own textures kept (the clouds stay as they are). Winter blue fog (the
    ///   back road's) instead of the purple.
    /// - Cozy: snow under the player (no rug, the user's pick), a small Christmas tree, gifts and pines behind, the lantern posts and the small
    ///   pumpkins moved round to the plaza's back and sides, one warm light over it.
    /// - The floating rocks round the island and the clouds under them off (the user's pick).
    /// - Lane 2 (behind) off: the lane pick never uses it; the stage leaves out lanes that are off when there's no pick.
    /// - The Fall Edges made again round the new floor: boxes picked from many tries to cover what's off the floor (the
    ///   log says how much is covered and the widest gap left).
    /// </summary>
    public static class SnowyBowlingMenu
    {
        // (Rail Start = where the kit's candy rails begin once their first piece, which crossed the plaza, is off.)
        public const float PlazaRadius = 5.5f, RoadHalf = 2f, RoadStart = 5f, RailStart = 6.5f, GlowStart = 5.2f;
        private const float RoadEnd = BowlingLayout.LaneEnd;
        private const float BulbsEnd = 20.4f;            // short of the fire columns at the pin deck
        // (Arch At: 7.5 m out the roads have parted 1.7 m; nearer, the arches' canes stood in a row like a fence.)
        private const float ArchAt = 7.5f, ArchHeight = 2.4f, CaneX = RoadHalf - 0.15f;
        private static readonly (string name, float yaw)[] Fan = { ("Lane 0", 0f), ("Lane 3", 45f), ("Lane 1", -45f) };

        private const string RoadName = "Snow Road";
        private const string PlazaName = "Snow Plaza";
        private const string EdgeGlowPath = "Assets/Materials/Special_Stage_3/Stage3_Edge_Glow_Mat.mat";
        private const string PlazaMeshPath = "Assets/Themes/Christmas/Snowball_Bowling_Plaza.asset";
        private const string RugMeshPath = "Assets/Themes/Christmas/Snowball_Bowling_Rug.asset";   // (made once; now removed)
        private const string BulbMeshPath = "Assets/Themes/Christmas/Snowball_Bowling_Road_Bulbs.asset";
        private const string MatFolder = "Assets/Themes/Christmas/Materials/";
        // The kit's materials that get snow on top (copies on the snow shader, their textures kept).
        private static readonly (string source, string snowy)[] SnowCopies =
        {
            ("SlimeBowl_Palette", MatFolder + "SlimeBowl_Palette_Snow_Mat_Xmas.mat"),
            ("Rooftop_Kit_Wall_Mat", MatFolder + "Rooftop_Kit_Wall_Snow_Mat_Xmas.mat"),
        };
        // The kit's own road look (planks, the arrival slab, the stone in front of the dirt): off under the snow road.
        private static readonly string[] KitRoadParts = { "SlimeBowl_Kit_Lane_End", "SlimeBowl_Kit_Lane_4m", "SlimeBowl_Kit_Approach_Stone" };
        private static readonly Color WinterFog = new(0.16f, 0.21f, 0.33f, 1f);   // the back road's
        private static readonly Color WarmLamp = new(1f, 0.72f, 0.45f);
        private static readonly Color Ambient = new(0.5f, 0.52f, 0.62f, 1f);   // the Snowman Bridge's

        public static string Build(GameObject root)
        {
            var log = new List<string>();
            var x = root.transform.Find("X");
            if (x == null) return "NO X frame in the arena";
            var snow = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.BridgeSnowPath);
            if (snow == null) return "NO " + SnowmanBridgeSetupMenu.BridgeSnowPath + " (run Set Up Snowman Bridge once)";
            var roads = new List<(Transform lane, float yaw)>();
            foreach (var (name, yaw) in Fan)
            {
                var lane = x.Find(name);
                if (lane == null)
                {
                    log.Add("NO " + name);
                    continue;
                }
                lane.localPosition = Vector3.zero;
                lane.localRotation = Quaternion.Euler(0f, yaw, 0f);
                roads.Add((lane, yaw));
            }
            // Lane 2 (behind the player) is never picked: off, so the stage leaves it out and the fall edges may cover it.
            var behind = x.Find("Lane 2");
            if (behind != null) behind.gameObject.SetActive(false);
            int decor = 0;
            var bulbs = BulbMesh();
            foreach (var (lane, _) in roads) decor += Road(lane, snow, bulbs);
            log.Add("roads N/NE/NW (" + roads.Count + " of 3), Daruma snow road look, " + decor + " road pieces");
            log.Add(Plaza(x, snow));
            log.Add(SnowTops(x));
            log.Add(NoFloatingRocks(x));
            log.Add(WinterSky(root));
            log.Add(FallEdges(x, roads));
            return string.Join("; ", log);
        }

        // ------------------------------------------------------------------ the roads

        private static int Road(Transform lane, Material snow, Mesh bulbMesh)
        {
            float length = RoadEnd - RoadStart;
            var floor = lane.Find("Floor");
            if (floor != null)
            {
                floor.localPosition = new Vector3(0f, -0.15f, (RoadStart + RoadEnd) * 0.5f);
                floor.localRotation = Quaternion.identity;
                floor.localScale = new Vector3(RoadHalf * 2f, 0.3f, length);
                if (floor.TryGetComponent(out MeshRenderer shown))
                {
                    shown.enabled = true;
                    shown.sharedMaterial = snow;
                    shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            foreach (var side in new[] { "Rail L", "Rail R" })
            {
                var rail = lane.Find(side);
                if (rail == null) continue;
                var p = rail.localPosition;
                rail.localPosition = new Vector3(p.x, p.y, (RailStart + RoadEnd) * 0.5f);
                var s = rail.localScale;
                rail.localScale = new Vector3(s.x, s.y, RoadEnd - RailStart);
            }
            // The lane's own settings: the road always shows (not only while lit), its mouth at the plaza's edge.
            if (lane.TryGetComponent(out BowlingLane bowlingLane))
            {
                var so = new SerializedObject(bowlingLane);
                var reveal = so.FindProperty("reveal");
                if (reveal != null) reveal.arraySize = 0;
                var mouth = so.FindProperty("mouthDistance");
                if (mouth != null) mouth.floatValue = PlazaRadius;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            // The kit's planks off; its rails only past the plaza; its arrows a hair over the snow.
            var kit = lane.Find("SlimeBowl Kit");
            if (kit != null)
            {
                foreach (Transform t in kit)
                {
                    bool road = System.Array.Exists(KitRoadParts, n => t.name.StartsWith(n));
                    if (road) t.gameObject.SetActive(false);
                    else if (t.name.StartsWith("SlimeBowl_Kit_Rail_4m")) t.gameObject.SetActive(t.localPosition.z > RailStart - 1f);
                    else if (t.name.StartsWith("SlimeBowl_Kit_Lane_Arrows"))
                    {
                        var p = t.localPosition;
                        t.localPosition = new Vector3(p.x, 0.012f, p.z);
                    }
                }
            }

            var old = lane.Find(RoadName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(RoadName).transform;
            holder.SetParent(lane, false);
            int count = 0;
            Transform Put(GameObject model, Vector3 at, float yaw, float height)
            {
                if (model == null || !SnowmanBridgeSetupMenu.Prop(model, holder, at, yaw, height)) return null;
                count++;
                return holder.GetChild(holder.childCount - 1);
            }
            // The edge glow (the Daruma road's), from where the road leaves the plaza.
            var glow = AssetDatabase.LoadAssetAtPath<Material>(EdgeGlowPath);
            if (glow != null)
                foreach (float s in new[] { -1f, 1f })
                {
                    var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(strip.GetComponent<Collider>());
                    strip.name = "Edge Glow";
                    strip.transform.SetParent(holder, false);
                    strip.transform.localPosition = new Vector3(s * (RoadHalf - 0.025f), 0.015f, (GlowStart + RoadEnd) * 0.5f);
                    strip.transform.localScale = new Vector3(0.05f, 0.03f, RoadEnd - GlowStart);
                    var r = strip.GetComponent<MeshRenderer>();
                    r.sharedMaterial = glow;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    count++;
                }
            // The bulbs down both edges.
            var bulbGlow = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.BulbGlowPath);
            if (bulbMesh != null && bulbGlow != null)
            {
                var b = new GameObject("Bulbs");
                b.transform.SetParent(holder, false);
                b.AddComponent<MeshFilter>().sharedMesh = bulbMesh;
                var r = b.AddComponent<MeshRenderer>();
                r.sharedMaterial = bulbGlow;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                count++;
            }
            var decor = SnowmanBridgeSetupMenu.DecorPath;
            var cane = AssetDatabase.LoadAssetAtPath<GameObject>(decor + "Xmas_Candy_Cane.prefab");
            var garland = AssetDatabase.LoadAssetAtPath<GameObject>(decor + "Xmas_Garland.prefab");
            // Canes every 3 m, taking turns left and right, just inside the edge glow (the bridge's).
            int k = 0;
            for (float z = 10f; z < 20f; z += 3f, k++)
            {
                float s = k % 2 == 0 ? -1f : 1f;
                Put(cane, new Vector3(s * CaneX, -SnowmanBridgeSetupMenu.CaneSink * 1.3f, z), s > 0f ? 180f : 0f, 1.3f);
            }
            // The entrance arch: two tall canes (their feet in the snow, a little drift round each), a garland across.
            float sink = Mathf.Min(SnowmanBridgeSetupMenu.CaneSink * ArchHeight, 0.28f);
            float top = ArchHeight - sink;
            foreach (float s in new[] { -1f, 1f })
            {
                var c = Put(cane, new Vector3(s * CaneX, -sink, ArchAt), s < 0f ? 0f : 180f, ArchHeight);
                // (Prop centres the cane, hook and all; its straight part is the model's origin: that goes on the spot.)
                if (c != null) c.localPosition = new Vector3(s * CaneX, c.localPosition.y, ArchAt);
                Drift(holder, new Vector3(s * CaneX, -0.12f, ArchAt), snow);
                count++;
            }
            var hang = Put(garland, new Vector3(0f, top - 0.45f, ArchAt), 180f, 0.45f);
            if (hang != null)
            {
                // (0.45 m tall it is 2.6 m wide: stretched to reach the canes.)
                float wide = 2f * CaneX / (3.13f * 0.45f / 0.54f);
                hang.localScale = new Vector3(hang.localScale.x * wide, hang.localScale.y, hang.localScale.z);
            }
            // One warm lamp over the middle of the road.
            Lamp(holder, "Road Lamp", new Vector3(0f, 2.6f, 12.5f), WarmLamp, 7f, 1.6f);
            count++;
            return count;
        }

        private static Mesh BulbMesh()
        {
            var side = AssetDatabase.LoadAssetAtPath<Game.Runner.BackRoadSide>(Game.EditorTools.ThemeBackRoadSideMenu.SidePath);
            if (side == null || side.bulbColours == null || side.bulbColours.Length == 0) return null;
            var mesh = SnowmanBridgeSetupMenu.MeshAsset(BulbMeshPath, "Snowball_Bowling_Road_Bulbs");
            SnowmanBridgeSetupMenu.BulbsMesh(mesh, side, RoadHalf - 0.1f, RailStart, BulbsEnd);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void Drift(Transform holder, Vector3 at, Material snow)
        {
            var heap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            heap.name = "Snow Drift";
            Object.DestroyImmediate(heap.GetComponent<Collider>());
            heap.transform.SetParent(holder, false);
            heap.transform.localPosition = at;
            heap.transform.localScale = new Vector3(0.9f, 0.36f, 0.7f);
            var r = heap.GetComponent<Renderer>();
            r.sharedMaterial = snow;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void Lamp(Transform holder, string name, Vector3 at, Color colour, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(holder, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ the plaza

        private static string Plaza(Transform x, Material snow)
        {
            var old = x.Find(PlazaName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject(PlazaName).transform;
            holder.SetParent(x, false);
            int count = 0;
            int teleport = LayerMask.NameToLayer("Teleport");
            if (teleport < 0) teleport = 31;

            // The floor: a round slab of snow, its top the dirt's, a floor for the balls (Teleport layer, as the dirt and
            // the roads). The dirt keeps its teleport area and collider; its look goes under the snow.
            var mesh = SnowmanBridgeSetupMenu.MeshAsset(PlazaMeshPath, "Snowball_Bowling_Plaza");
            Disc(mesh, PlazaRadius, BowlingLayout.DirtTop, -0.5f, 64);
            var disc = new GameObject("Plaza Floor");
            disc.layer = teleport;
            disc.transform.SetParent(holder, false);
            disc.AddComponent<MeshFilter>().sharedMesh = mesh;
            var shown = disc.AddComponent<MeshRenderer>();
            shown.sharedMaterial = snow;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var solid = disc.AddComponent<MeshCollider>();
            solid.sharedMesh = mesh;
            solid.convex = true;
            count++;
            var dirt = x.Find("Dirt");
            if (dirt != null && dirt.TryGetComponent(out MeshRenderer dirtLook)) dirtLook.enabled = false;

            // (No rug under the player: user 2026-12-10 "remove that carpet, make it snow". Its mesh asset goes too.)
            if (AssetDatabase.LoadAssetAtPath<Mesh>(RugMeshPath) != null) AssetDatabase.DeleteAsset(RugMeshPath);

            // Behind the player: the small Christmas tree, gifts by it, pines at the back corners.
            var decor = SnowmanBridgeSetupMenu.DecorPath;
            var tree = AssetDatabase.LoadAssetAtPath<GameObject>(decor + "Xmas_Small_Tree.prefab");
            var gifts = AssetDatabase.LoadAssetAtPath<GameObject>(decor + "Xmas_Gifts.prefab");
            var pines = System.Array.ConvertAll(SnowmanBridgeSetupMenu.PinePaths, AssetDatabase.LoadAssetAtPath<GameObject>);
            float y = BowlingLayout.DirtTop;
            void Put(GameObject model, Vector3 at, float yaw, float height)
            {
                if (model != null && SnowmanBridgeSetupMenu.Prop(model, holder, at, yaw, height)) count++;
            }
            Put(tree, new Vector3(0f, y, -4.3f), 15f, 2.3f);
            Put(gifts, new Vector3(-1.15f, y, -4.05f), 25f, 0.55f);
            Put(gifts, new Vector3(1.3f, y, -3.95f), 205f, 0.45f);
            if (pines.Length > 1)
            {
                Put(pines[0], new Vector3(-4.05f, y, -2.9f), 40f, 3.2f);
                Put(pines[1], new Vector3(4.1f, y, -2.7f), 220f, 2.8f);
            }
            // One warm light over it all.
            Lamp(holder, "Plaza Warm Light", new Vector3(0f, 3.2f, -1.2f), new Color(1f, 0.9f, 0.78f), 10f, 1.8f);
            count++;
            // The dirt light a creamier white (the snow read brown under its orange).
            var dirtLight = x.Find("Dirt Light");
            if (dirtLight != null && dirtLight.TryGetComponent(out Light spot)) spot.color = new Color(1f, 0.96f, 0.9f);

            // The kit's lantern posts and small pumpkins out of the roads' way: round to the plaza's sides and back
            // (each turned as much as it moved round the middle, so it faces the middle as it did).
            var kit = x.Find("SlimeBowl Kit");
            int moved = 0;
            if (kit != null)
            {
                var posts = new[] { new Vector3(4.4f, 0f, -0.6f), new Vector3(-4.4f, 0f, -0.6f) };
                var pumpkins = new[] { new Vector3(-1.05f, 0f, -3.3f), new Vector3(2.35f, 0f, -3.35f), new Vector3(-2.6f, 0f, -3.2f) };
                int p = 0, q = 0;
                foreach (Transform t in kit)
                {
                    if (t.name.StartsWith("SlimeBowl_Kit_Lantern_Post") && p < posts.Length) MoveRound(t, posts[p++]);
                    else if (t.name.StartsWith("SlimeBowl_Kit_Pumpkin_Small") && q < pumpkins.Length) MoveRound(t, pumpkins[q++]);
                    else continue;
                    moved++;
                }
            }
            return "snow plaza " + PlazaRadius + " m round (" + count + " pieces: floor, tree, gifts, pines, warm light; snow under the player, no rug), " +
                   moved + " lantern posts / small pumpkins moved round to the back";
        }

        private static void MoveRound(Transform t, Vector3 to)
        {
            var from = t.localPosition;
            float turn = Mathf.DeltaAngle(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            t.localPosition = new Vector3(to.x, from.y, to.z);
            t.localRotation = Quaternion.Euler(0f, turn, 0f) * t.localRotation;
        }

        // A round slab: Sides-gon, top at Top, bottom at Bottom; the top and the rim lit as they face (UVs 4 m a repeat).
        private static void Disc(Mesh mesh, float radius, float top, float bottom, int sides)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            // Top (a fan round the middle).
            v.Add(new Vector3(0f, top, 0f));
            n.Add(Vector3.up);
            uv.Add(Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var p = new Vector3(Mathf.Sin(a) * radius, top, Mathf.Cos(a) * radius);
                v.Add(p);
                n.Add(Vector3.up);
                uv.Add(new Vector2(p.x, p.z) * 0.25f);
            }
            for (int i = 0; i < sides; i++) { tris.Add(0); tris.Add(1 + i); tris.Add(1 + (i + 1) % sides); }
            // The rim (its own corners, facing out).
            float round = 2f * Mathf.PI * radius;
            for (int i = 0; i <= sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var outward = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                float u = round * i / sides * 0.25f;
                v.Add(outward * radius + Vector3.up * top);
                n.Add(outward);
                uv.Add(new Vector2(u, top * 0.25f));
                v.Add(outward * radius + Vector3.up * bottom);
                n.Add(outward);
                uv.Add(new Vector2(u, bottom * 0.25f));
            }
            int rim = 1 + sides;
            for (int i = 0; i < sides; i++)
            {
                int a = rim + i * 2, b = a + 2;
                tris.Add(a); tris.Add(a + 1); tris.Add(b + 1);
                tris.Add(a); tris.Add(b + 1); tris.Add(b);
            }
            // The bottom (facing down).
            int under = v.Count;
            v.Add(new Vector3(0f, bottom, 0f));
            n.Add(Vector3.down);
            uv.Add(Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                var p = new Vector3(Mathf.Sin(a) * radius, bottom, Mathf.Cos(a) * radius);
                v.Add(p);
                n.Add(Vector3.down);
                uv.Add(new Vector2(p.x, p.z) * 0.25f);
            }
            for (int i = 0; i < sides; i++) { tris.Add(under); tris.Add(under + 1 + (i + 1) % sides); tris.Add(under + 1 + i); }
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }

        // The floating rocks round the island and the purple clouds under them off (user 2026-12-10: "remove these rock and
        // cloud"; two of them hung over the NE and NW roads).
        private static string NoFloatingRocks(Transform x)
        {
            var kit = x.Find("SlimeBowl Kit");
            if (kit == null) return "NO island kit: floating rocks unchanged";
            int off = 0;
            foreach (Transform t in kit)
            {
                if (!t.name.StartsWith("SlimeBowl_Kit_Floating_Rock") && !t.name.StartsWith("Cloud Under Rock")) continue;
                if (t.gameObject.activeSelf) off++;
                t.gameObject.SetActive(false);
            }
            return off + " floating rocks / their clouds off";
        }

        // ------------------------------------------------------------------ snow on the kit, the sky

        private static string SnowTops(Transform x)
        {
            var gate = AssetDatabase.LoadAssetAtPath<Material>(SnowmanBridgeSetupMenu.GateSnowPath);
            if (gate == null) return "NO snow tops: missing " + SnowmanBridgeSetupMenu.GateSnowPath;
            var made = new Dictionary<string, Material>();
            int swapped = 0;
            bool glowKept = true;
            foreach (var r in x.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r.name.Contains("Cloud")) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    int k = System.Array.FindIndex(SnowCopies, c => c.source == mats[i].name);
                    if (k < 0) continue;
                    if (!made.TryGetValue(SnowCopies[k].snowy, out var snowy))
                    {
                        snowy = SnowCopy(mats[i], gate, SnowCopies[k].snowy, ref glowKept);
                        made[SnowCopies[k].snowy] = snowy;
                    }
                    mats[i] = snowy;
                    changed = true;
                }
                if (!changed) continue;
                r.sharedMaterials = mats;
                swapped++;
            }
            return "snow on top of " + swapped + " kit pieces (" + made.Count + " snow materials" + (glowKept ? "" : ", NO emission on the snow shader: kit glows lost") + ")";
        }

        // The source material on the snow shader (as Set Up Snowman Bridge makes its snow): its textures and colours kept,
        // snow on every face that looks up.
        private static Material SnowCopy(Material source, Material gate, string path, ref bool glowKept)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = mat == null;
            if (create) mat = new Material(gate);
            else
            {
                mat.shader = gate.shader;
                mat.CopyPropertiesFromMaterial(gate);
                mat.shaderKeywords = gate.shaderKeywords;
            }
            mat.name = System.IO.Path.GetFileNameWithoutExtension(path);
            foreach (var name in new[] { "_BaseMap", "_BumpMap", "_EmissionMap", "_OcclusionMap", "_MetallicGlossMap" })
            {
                if (!mat.HasProperty(name)) continue;
                var tex = source.HasProperty(name) ? source.GetTexture(name) : null;
                mat.SetTexture(name, tex);
                if (tex == null) continue;
                mat.SetTextureScale(name, source.GetTextureScale(name));
                mat.SetTextureOffset(name, source.GetTextureOffset(name));
            }
            foreach (var name in new[] { "_BaseColor", "_EmissionColor" })
                if (mat.HasProperty(name) && source.HasProperty(name)) mat.SetColor(name, source.GetColor(name));
            foreach (var name in new[] { "_Smoothness", "_Metallic" })
                if (mat.HasProperty(name) && source.HasProperty(name)) mat.SetFloat(name, source.GetFloat(name));
            if (source.IsKeywordEnabled("_EMISSION"))
            {
                if (mat.HasProperty("_EmissionMap") || mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = source.globalIlluminationFlags;
                }
                else glowKept = false;
            }
            // (The keyword stays on for the snow's own bumps.)
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_SnowMask", null);
            mat.SetFloat("_SnowUseRest", 0f);
            mat.SetFloat("_SnowTop", 1f);
            mat.SetFloat("_SnowTopFrom", 0.55f);
            mat.SetFloat("_SnowTopTo", 0.7f);
            mat.SetFloat("_SnowTopAbove", -1000f);
            if (create) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        private static string WinterSky(GameObject root)
        {
            var stage = root.GetComponent<BowlingStage>();
            if (stage == null) return "NO stage: fog unchanged";
            var so = new SerializedObject(stage);
            var colour = so.FindProperty("fogColour");
            if (colour == null) return "NO fog colour field";
            colour.colorValue = WinterFog;
            // A flat ambient while it runs (the Snowman Bridge's): the snow white, not tan, the snowballs not grey.
            var ambient = so.FindProperty("ambient");
            if (ambient != null) ambient.colorValue = Ambient;
            so.ApplyModifiedPropertiesWithoutUndo();
            return "winter blue fog, flat ambient " + Ambient;
        }

        // ------------------------------------------------------------------ the fall edges

        // A box flat on the ground (X frame): centre, unit axes (across, along) and half sizes.
        private struct Box
        {
            public Vector2 c, ax, az;
            public float hx, hz, yaw, x0, x1, z0, z1;

            public static Box Make(float yaw, float x0, float x1, float z0, float z1)
            {
                float a = yaw * Mathf.Deg2Rad;
                var along = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                var across = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                return new Box
                {
                    c = across * ((x0 + x1) * 0.5f) + along * ((z0 + z1) * 0.5f),
                    ax = across,
                    az = along,
                    hx = (x1 - x0) * 0.5f,
                    hz = (z1 - z0) * 0.5f,
                    yaw = yaw,
                    x0 = x0,
                    x1 = x1,
                    z0 = z0,
                    z1 = z1,
                };
            }

            public bool Has(Vector2 p)
            {
                var d = p - c;
                return Mathf.Abs(Vector2.Dot(d, ax)) <= hx && Mathf.Abs(Vector2.Dot(d, az)) <= hz;
            }

            private float Reach(Vector2 axis) => hx * Mathf.Abs(Vector2.Dot(ax, axis)) + hz * Mathf.Abs(Vector2.Dot(az, axis));

            public bool Overlaps(Box o)
            {
                foreach (var axis in new[] { ax, az, o.ax, o.az })
                    if (Mathf.Abs(Vector2.Dot(o.c - c, axis)) > Reach(axis) + o.Reach(axis)) return false;
                return true;
            }

            // The flat distance from the middle to the box's nearest point.
            public float FromMiddle()
            {
                var d = -c;
                float u = Mathf.Clamp(Vector2.Dot(d, ax), -hx, hx), w = Mathf.Clamp(Vector2.Dot(d, az), -hz, hz);
                return (c + ax * u + az * w).magnitude;
            }
        }

        // A box's sides moved out (and its start in) as far as Safe lets it, 3 m at most each.
        private static Box Grow(Box b, System.Func<Box, bool> safe)
        {
            float Most(System.Func<float, Box> with)
            {
                float lo = 0f, hi = 3f;
                if (safe(with(hi))) return hi;
                for (int i = 0; i < 14; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (safe(with(mid))) lo = mid;
                    else hi = mid;
                }
                return lo;
            }
            float x0 = b.x0 - Most(d => Box.Make(b.yaw, b.x0 - d, b.x1, b.z0, b.z1));
            float x1 = b.x1 + Most(d => Box.Make(b.yaw, x0, b.x1 + d, b.z0, b.z1));
            float z0 = b.z0 - Most(d => Box.Make(b.yaw, x0, x1, b.z0 - d, b.z1));
            float z1 = b.z1 >= Far ? b.z1 : Mathf.Min(Far, b.z1 + Most(d => Box.Make(b.yaw, x0, x1, z0, b.z1 + d)));
            return Box.Make(b.yaw, x0, x1, z0, z1);
        }

        private const float Far = 44f, Must = 34f;
        private const int MostBoxes = 64;

        private static string FallEdges(Transform x, List<(Transform lane, float yaw)> roads)
        {
            var holder = x.Find("Fall Edges");
            var old = holder != null ? holder.GetComponentsInChildren<FallEdge>(true) : new FallEdge[0];
            if (old.Length == 0) return "NO Fall Edges to copy: fall edges unchanged";

            // The floor: the plaza and the three roads (a hair bigger, so no box touches them).
            var floors = new List<Box>();
            foreach (var (_, yaw) in roads) floors.Add(Box.Make(yaw, -RoadHalf - 0.03f, RoadHalf + 0.03f, RoadStart - 0.03f, RoadEnd + 0.03f));
            bool Safe(Box b)
            {
                if (b.hx <= 0f || b.hz <= 0f || b.FromMiddle() < PlazaRadius + 0.02f) return false;
                foreach (var f in floors) if (b.Overlaps(f)) return false;
                return true;
            }
            bool OnFloor(Vector2 p, float margin)
            {
                if (p.magnitude <= PlazaRadius + margin) return true;
                foreach (var f in floors)
                {
                    var d = p - f.c;
                    if (Mathf.Abs(Vector2.Dot(d, f.ax)) <= f.hx + margin && Mathf.Abs(Vector2.Dot(d, f.az)) <= f.hz + margin) return true;
                }
                return false;
            }

            // The tries: boxes out from the middle in 32 directions, starting at several distances, as wide as they can be;
            // strips along each road's sides, as near the plaza as they can start; the space past each road's end.
            var tries = new List<Box>();
            var starts = new List<float> { PlazaRadius + 0.05f };
            for (float u = 6f; u < Must; u += 0.75f) starts.Add(u);
            for (int d = 0; d < 48; d++)
            {
                float yaw = d * 7.5f;
                foreach (float u0 in starts)
                {
                    float lo = 0f, hi = Far;
                    if (!Safe(Box.Make(yaw, -0.2f, 0.2f, u0, Far))) continue;
                    for (int i = 0; i < 18; i++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (Safe(Box.Make(yaw, -mid, mid, u0, Far))) lo = mid;
                        else hi = mid;
                    }
                    if (lo >= 0.3f) tries.Add(Box.Make(yaw, -lo, lo, u0, Far));
                }
            }
            float[] widths = { 0.6f, 0.9f, 1.2f, 1.6f, 2.5f, 3.5f, 5f, 10f, 20f, 40f };
            foreach (var (_, yaw) in roads)
            {
                foreach (float side in new[] { -1f, 1f })
                    foreach (float w in widths)
                    {
                        float x0 = side > 0f ? RoadHalf + 0.04f : -RoadHalf - 0.04f - w, x1 = side > 0f ? RoadHalf + 0.04f + w : -RoadHalf - 0.04f;
                        float lo = -Far, hi = Far;   // the nearest start that's safe
                        if (!Safe(Box.Make(yaw, x0, x1, hi - 1f, Far))) continue;
                        for (int i = 0; i < 18; i++)
                        {
                            float mid = (lo + hi) * 0.5f;
                            if (Safe(Box.Make(yaw, x0, x1, mid, Far))) hi = mid;
                            else lo = mid;
                        }
                        tries.Add(Box.Make(yaw, x0, x1, hi, Far));
                    }
                var tip = Box.Make(yaw, -RoadHalf - 0.04f, RoadHalf + 0.04f, RoadEnd + 0.04f, Far);
                if (Safe(tip)) tries.Add(tip);
            }

            // What must be covered: points off the floor (10 cm or more), out to Must (past it the boxes reach on to Far).
            var points = new List<Vector2>();
            for (float px = -Must; px <= Must; px += 0.5f)
                for (float pz = -Must; pz <= Must; pz += 0.5f)
                {
                    var p = new Vector2(px, pz);
                    if (p.magnitude <= Must && !OnFloor(p, 0.1f)) points.Add(p);
                }
            var covers = new List<int>[tries.Count];
            for (int t = 0; t < tries.Count; t++)
            {
                covers[t] = new List<int>();
                for (int i = 0; i < points.Count; i++) if (tries[t].Has(points[i])) covers[t].Add(i);
            }
            // Pick: each time the try that covers the most still uncovered (a try's gain only drops: recounted only when
            // it's the best so far), until all is covered, nothing more helps or Most Boxes.
            var covered = new bool[points.Count];
            int left = points.Count;
            var picked = new List<Box>();
            var bound = new int[tries.Count];
            for (int t = 0; t < tries.Count; t++) bound[t] = covers[t].Count;
            while (picked.Count < MostBoxes && left > 0)
            {
                int best = -1;
                while (true)
                {
                    best = -1;
                    for (int t = 0; t < tries.Count; t++) if (bound[t] > 0 && (best < 0 || bound[t] > bound[best])) best = t;
                    if (best < 0) break;
                    int gain = 0;
                    foreach (int i in covers[best]) if (!covered[i]) gain++;
                    int was = bound[best];
                    bound[best] = gain;
                    if (gain == was) break;
                }
                if (best < 0 || bound[best] <= 0) break;
                picked.Add(tries[best]);
                foreach (int i in covers[best]) if (!covered[i]) { covered[i] = true; left--; }
                bound[best] = 0;
            }
            // Each box then grows sideways and nearer the middle as far as it can (thin seams between boxes close).
            for (int i = 0; i < picked.Count; i++) picked[i] = Grow(picked[i], Safe);
            // Then the seams left (on a quarter-metre grid): filled with short boxes (2, 4 or 8 m long, as wide as they can be).
            var rest = new List<Vector2>();
            for (float px = -Must; px <= Must; px += 0.25f)
                for (float pz = -Must; pz <= Must; pz += 0.25f)
                {
                    var p = new Vector2(px, pz);
                    if (p.magnitude <= Must && !OnFloor(p, 0.1f) && !picked.Exists(b => b.Has(p))) rest.Add(p);
                }
            int seamBoxes = 0;
            if (rest.Count > 0)
            {
                var shorts = new List<Box>();
                for (int d = 0; d < 48; d++)
                {
                    float yaw = d * 7.5f;
                    foreach (float u0 in starts)
                        foreach (float length in new[] { 2f, 4f, 8f })
                        {
                            var thin = Box.Make(yaw, -0.1f, 0.1f, u0, u0 + length);
                            if (!rest.Exists(thin.Has) && !rest.Exists(p => Box.Make(yaw, -3f, 3f, u0, u0 + length).Has(p))) continue;
                            if (!Safe(thin)) continue;
                            float lo = 0.1f, hi = 6f;
                            for (int i = 0; i < 14; i++)
                            {
                                float mid = (lo + hi) * 0.5f;
                                if (Safe(Box.Make(yaw, -mid, mid, u0, u0 + length))) lo = mid;
                                else hi = mid;
                            }
                            shorts.Add(Box.Make(yaw, -lo, lo, u0, u0 + length));
                        }
                }
                var open = new List<Vector2>(rest);
                while (open.Count > 0 && seamBoxes < 16)
                {
                    int best = -1, bestGain = 0;
                    for (int t = 0; t < shorts.Count; t++)
                    {
                        int gain = 0;
                        foreach (var p in open) if (shorts[t].Has(p)) gain++;
                        if (gain > bestGain) { bestGain = gain; best = t; }
                    }
                    if (best < 0) break;
                    var box = Grow(shorts[best], Safe);
                    picked.Add(box);
                    seamBoxes++;
                    open.RemoveAll(box.Has);
                }
            }
            // The widest gap left (on a quarter-metre grid): the uncovered point farthest from the floor.
            float gap = 0f;
            int seams = 0;
            for (float px = -Must; px <= Must; px += 0.25f)
                for (float pz = -Must; pz <= Must; pz += 0.25f)
                {
                    var p = new Vector2(px, pz);
                    if (p.magnitude > Must || OnFloor(p, 0.1f) || picked.Exists(b => b.Has(p))) continue;
                    float m = 0f;
                    while (m < 10f && !OnFloor(p, m)) m += 0.05f;
                    if (m > 0.3f) seams++;
                    gap = Mathf.Max(gap, m);
                }

            // The boxes: copies of an old edge (its settings), placed; then the old ones go.
            var template = old[0].gameObject;
            var made = new List<GameObject>();
            for (int i = 0; i < picked.Count; i++)
            {
                var b = picked[i];
                // (Out to Far, whatever it was picked for: the far wide space stays covered too.)
                var go = Object.Instantiate(template, holder);
                go.name = "Fall Edge " + i;
                go.transform.localPosition = new Vector3(b.c.x, 1.5f, b.c.y);
                go.transform.localRotation = Quaternion.Euler(0f, b.yaw, 0f);
                go.transform.localScale = Vector3.one;
                var box = go.GetComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = new Vector3(b.hx * 2f, 5f, b.hz * 2f);
                made.Add(go);
            }
            foreach (var edge in old) if (edge != null) Object.DestroyImmediate(edge.gameObject);
            return "fall edges: " + made.Count + " boxes (" + seamBoxes + " short ones for seams; from " + tries.Count + " tries) cover " +
                   (100f * (points.Count - left) / Mathf.Max(1, points.Count)).ToString("F1") + "% of what's off the floor; widest gap " +
                   gap.ToString("F1") + " m from the floor (" + left + " of " + points.Count + " half-metre points within " + Must +
                   " m left; " + seams + " quarter-metre points over 0.3 m from the floor)";
        }
    }
}
