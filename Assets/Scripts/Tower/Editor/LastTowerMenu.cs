using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Game.Adventure;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Tower.Editor
{
    /// <summary>
    /// The Last Tower (docs/429-last-tower-progress.md): Set Up makes what it's shown with (one mesh of each slime out of the
    /// user's own models, which stay as they are; five plain materials; the little tower of its card), its settings
    /// (Resources/Last Tower) and its line in gate 1's list. It can run again: what's there already is left alone.
    /// Off, Trial and On are its switch. The rest are test commands for Play mode; they make the try one that doesn't count.
    /// </summary>
    public static class LastTowerMenu
    {
        private const string Menu = "Tools/429 Game/Last Tower/", Tag = "[Last Tower]";
        private const string Folder = "Assets/Models/Tower", AssetPath = "Assets/Resources/" + TowerSettings.ResourceName + ".asset";
        private const string Meshes = Folder + "/Tower_Meshes.asset", CardPath = Folder + "/Tower_Card.prefab";

        // ------------------------------------------------------------------------------------------------ the switch

        [MenuItem(Menu + "Set Up", false, 0)]
        private static void BuildMenu() => Debug.Log(Build());

        [MenuItem(Menu + "Off (nobody sees it)", false, 20)]
        private static void OffMenu() => Debug.Log(Switch(false, false));
        [MenuItem(Menu + "Trial (only in the Editor and in test builds)", false, 21)]
        private static void TrialMenu() => Debug.Log(Switch(false, true));
        [MenuItem(Menu + "On (for everybody)", false, 22)]
        private static void OnMenu() => Debug.Log(Switch(true, true));

        public static string Switch(bool on, bool trial)
        {
            var set = AssetDatabase.LoadAssetAtPath<TowerSettings>(AssetPath);
            if (set == null) return Tag + " no settings yet: Set Up first.";
            set.on = on;
            set.trial = trial;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return $"{Tag} {(on ? "on: it's on gate 1's board for everybody" : trial ? "trial: on gate 1's board in the Editor and in test builds only" : "off: gone from gate 1's board")}.";
        }

        [MenuItem(Menu + "Layout/All Around (six dunes)", false, 30)]
        private static void AroundMenu() => Debug.Log(Layout(TowerLayout.Around));
        [MenuItem(Menu + "Layout/From Ahead (the first greybox)", false, 31)]
        private static void AheadMenu() => Debug.Log(Layout(TowerLayout.Front));

        /// <summary>Where they come from; and the little tower on the card goes with it.</summary>
        public static string Layout(TowerLayout layout)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var set = AssetDatabase.LoadAssetAtPath<TowerSettings>(AssetPath);
            if (set == null) return Tag + " no settings yet: Set Up first.";
            var made = new StringBuilder();
            Finish(set, made);
            set.rules.layout = layout;
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            var report = new StringBuilder($"{Tag} {(layout == TowerLayout.Around ? "all around the tower, out of six dunes" : "from ahead, as in the first greybox")}.\n");
            Card(set, report);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        [MenuItem(Menu + "Test The Rules", false, 40)]
        private static void TestMenu() => Debug.Log(TowerTests.Run() + "\n" + Board());

        // ------------------------------------------------------------------------------------------------ in Play mode

        private static TowerGame Now => Application.isPlaying ? TowerGame.Current : null;

        private static void With(System.Action<TowerGame> does)
        {
            if (Now != null) does(Now);
            else Debug.Log(Tag + " Not up on the tower: start it first (Play It Now).");
        }

        [MenuItem(Menu + "Play It Now", true), MenuItem(Menu + "What's Going On (Console)", true), MenuItem(Menu + "Break/Left Support", true),
         MenuItem(Menu + "Break/Middle Support", true), MenuItem(Menu + "Break/Right Support", true), MenuItem(Menu + "Break/All: The Fall", true),
         MenuItem(Menu + "Crowd/100 Slimes, All Lanes", true), MenuItem(Menu + "Crowd/100 Slimes, Middle Lane", true), MenuItem(Menu + "Crowd/Five Merge To 50 Health", true),
         MenuItem(Menu + "Skills/Fire 5, Blast 3", true), MenuItem(Menu + "Skills/Fire 5, Blast 2 (Refused)", true), MenuItem(Menu + "Skills/Fire 3, Blast 5", true),
         MenuItem(Menu + "Skills/Nothing", true), MenuItem(Menu + "Skills/Give A Bloom", true), MenuItem(Menu + "Skills/Dragon's Breath Now", true)]
        private static bool Playing() => Application.isPlaying;

        [MenuItem(Menu + "Play It Now", false, 60)]
        private static void PlayMenu()
        {
            var a = AdventureSettings.I.gates.list.FirstOrDefault(x => x.id == TowerSettings.Id);
            var rig = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (a == null || rig == null) Debug.Log(Tag + " Set Up first, and be in the game.");
            else if (!FreePlay.Go(a, rig.transform.position, rig.transform.eulerAngles.y)) Debug.Log($"{Tag} Not now: {FreePlay.WhyNot() ?? "it's switched off"}.");
        }

        [MenuItem(Menu + "What's Going On (Console)", false, 61)]
        private static void TellMenu() => With(g => Debug.Log(Tag + " " + g.Tells()));

        [MenuItem(Menu + "Start Wave/1", false, 80)] private static void W1() => With(g => g.TryWave(1));
        [MenuItem(Menu + "Start Wave/2 (Rams)", false, 81)] private static void W2() => With(g => g.TryWave(2));
        [MenuItem(Menu + "Start Wave/3 (Flyers)", false, 82)] private static void W3() => With(g => g.TryWave(3));
        [MenuItem(Menu + "Start Wave/4 (Gifts)", false, 83)] private static void W4() => With(g => g.TryWave(4));
        [MenuItem(Menu + "Start Wave/5 (The King)", false, 84)] private static void W5() => With(g => g.TryWave(5));
        [MenuItem(Menu + "Start Wave/8", false, 85)] private static void W8() => With(g => g.TryWave(8));
        [MenuItem(Menu + "Start Wave/10", false, 86)] private static void W10() => With(g => g.TryWave(10));
        [MenuItem(Menu + "Start Wave/15", false, 87)] private static void W15() => With(g => g.TryWave(15));
        [MenuItem(Menu + "Start Wave/20", false, 88)] private static void W20() => With(g => g.TryWave(20));
        [MenuItem(Menu + "Start Wave/30", false, 89)] private static void W30() => With(g => g.TryWave(30));

        [MenuItem(Menu + "Break/Left Support", false, 100)] private static void B0() => With(g => g.TryBreak(0));
        [MenuItem(Menu + "Break/Middle Support", false, 101)] private static void B1() => With(g => g.TryBreak(1));
        [MenuItem(Menu + "Break/Right Support", false, 102)] private static void B2() => With(g => g.TryBreak(2));
        [MenuItem(Menu + "Break/All: The Fall", false, 120)] private static void B3() => With(g => g.TryFall());

        [MenuItem(Menu + "Crowd/100 Slimes, All Lanes", false, 101)] private static void C0() => With(g => g.TryCrowd());
        [MenuItem(Menu + "Crowd/100 Slimes, Middle Lane", false, 102)] private static void C1() => With(g => g.TryCrowd(100, 1));
        [MenuItem(Menu + "Crowd/Five Merge To 50 Health", false, 120)] private static void C2() => With(g => g.TryMerge());

        [MenuItem(Menu + "Skills/Fire 5, Blast 3", false, 102)] private static void S0() => With(g => g.TryRanks(5, 3));
        [MenuItem(Menu + "Skills/Fire 5, Blast 2 (Refused)", false, 103)] private static void S1() => With(g => g.TryRanks(5, 2));
        [MenuItem(Menu + "Skills/Fire 3, Blast 5", false, 104)] private static void S2() => With(g => g.TryRanks(3, 5));
        [MenuItem(Menu + "Skills/Nothing", false, 105)] private static void S3() => With(g => g.TryRanks(0, 0));
        [MenuItem(Menu + "Skills/Give A Bloom", false, 120)] private static void S4() => With(g => g.TryBloom());
        [MenuItem(Menu + "Skills/Dragon's Breath Now", false, 121)] private static void S5() => With(g => g.TryBreath());

        // ------------------------------------------------------------------------------------------------ gate 1's board with it and without

        /// <summary>Gate 1's list with the switch in each place. The settings are as they were afterwards.</summary>
        public static string Board()
        {
            var s = new StringBuilder();
            int good = 0, bad = 0;
            void Is(string what, bool ok, string more)
            {
                if (ok) good++;
                else bad++;
                s.AppendLine($"{(ok ? "ok  " : "BAD ")} {what} | {more}");
            }
            var all = AdventureSettings.I;
            var set = TowerSettings.I;
            if (all == null || set == null) return Tag + " Board: no settings.";
            bool filled = FreeGame.More.TryGetValue(AdventureSettings.Kind.LastTower, out var was);
            FreeGame.More[AdventureSettings.Kind.LastTower] = (_ => WinterRangeSettings.I != null && TowerSettings.Offered, () => new TowerGame());
            var (on, trial) = (set.on, set.trial);
            string Shows(int gate) => string.Join(" ", all.gates.For(gate).Select(a => a.id));
            try
            {
                var mine = all.gates.list.Where(a => a.id == TowerSettings.Id).ToArray();
                Is("in the list once, gate 1, no medals", mine.Length == 1 && mine[0].gate == 1 && mine[0].medals == Vector3Int.zero && mine[0].kind == AdventureSettings.Kind.LastTower, string.Join(" ", mine.Select(a => a.title)));
                (set.on, set.trial) = (false, false);
                string off = Shows(1), two = Shows(2), three = Shows(3);
                Is("off: not on gate 1's board", !off.Contains(TowerSettings.Id), off);
                (set.on, set.trial) = (false, true);
                Is("trial, in the Editor: added at the end, nothing else moves", Shows(1) == (off + " " + TowerSettings.Id).Trim(), Shows(1));
                (set.on, set.trial) = (true, false);
                Is("on: the same", Shows(1) == (off + " " + TowerSettings.Id).Trim(), Shows(1));
                Is("gates 2 and 3 as before", Shows(2) == two && Shows(3) == three, two + " / " + three);
                Is("the Knight's Arsenal's lock doesn't count it", Arsenal.Bow != null && Arsenal.Hammer != null && Arsenal.Bow.id == "range.bow" && Arsenal.Hammer.id == "range.hammer", Arsenal.Sealed ? "sealed" : Arsenal.Open ? "open" : "none");
            }
            finally
            {
                (set.on, set.trial) = (on, trial);
                if (filled) FreeGame.More[AdventureSettings.Kind.LastTower] = was;
                else FreeGame.More.Remove(AdventureSettings.Kind.LastTower);
            }
            return $"{Tag} Board: {good} good, {bad} bad.\n{s}";
        }

        // ------------------------------------------------------------------------------------------------ making it

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var report = new StringBuilder(Tag + " Set Up\n");
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var set = AssetDatabase.LoadAssetAtPath<TowerSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<TowerSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.AppendLine("  made " + AssetPath);
            }

            // The slimes: the user's own two models, each in one mesh.
            if (set.hopper == null || set.ram == null) Slime(set, report);
            if (set.flyer == null || set.wingLeft == null || set.wingRight == null) Flyer(set, report);
            if (set.slimes == null) set.slimes = SlimeLook(report);

            // The tower: the rooftop's own stone, and a few plain colours.
            Take(ref set.stone, "Assets/Materials/Rooftop_Kit_Wall_Mat.mat", report);
            Take(ref set.top, "Assets/Materials/Rooftop_Kit_Plaza_Mat.mat", report);
            Take(ref set.wood, "Assets/Materials/Wood_Floor_Mat.mat", report);
            if (set.clover == null) set.clover = Made("Tower_Clover_Mat", "Universal Render Pipeline/Lit", report, m =>
            {
                m.SetFloat("_Smoothness", 0.25f);
                m.SetColor("_EmissionColor", Color.white * 0.2f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            if (set.flat == null) set.flat = Made("Tower_Marks_Mat", "Universal Render Pipeline/Unlit", report, m =>
            {
                // (See-through, both sides: the signs on the ground.)
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
            if (set.fire == null) set.fire = Made("Tower_Fire_Mat", "Universal Render Pipeline/Unlit", report, m =>
            {
                m.SetColor("_BaseColor", new Color(1f, 0.46f, 0.08f));
                m.enableInstancing = true;
            });
            Finish(set, report);
            EditorUtility.SetDirty(set);

            // Its line in gate 1's list.
            var all = AssetDatabase.LoadAssetAtPath<AdventureSettings>("Assets/Resources/" + AdventureSettings.ResourceName + ".asset");
            if (all != null)
            {
                var card = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
                if (card == null) card = Card(set, report);
                var a = System.Array.Find(all.gates.list, x => x.id == TowerSettings.Id);
                if (a == null)
                {
                    a = new AdventureSettings.Activity
                    {
                        id = TowerSettings.Id, gate = 1, kind = AdventureSettings.Kind.LastTower, title = "THE LAST TOWER",
                        line = "Hold it. When it falls, fight on.", time = "NO CLOCK", unit = "POINTS",
                    };
                    int after = System.Array.FindLastIndex(all.gates.list, x => x.id == "range.arsenal");
                    var list = all.gates.list.ToList();
                    list.Insert(after < 0 ? list.Count : after + 1, a);
                    all.gates.list = list.ToArray();
                    report.AppendLine("  a new game in gate 1's list: " + a.title);
                    EditorUtility.SetDirty(all);
                }
                if (a.model == null && card != null)
                {
                    a.model = card;
                    EditorUtility.SetDirty(all);
                }
            }
            AssetDatabase.SaveAssets();
            report.AppendLine($"  switch: {(set.on ? "on" : set.trial ? "trial" : "off")}");
            return report.ToString();
        }

        // The painted finish of the round tower and the dunes.
        private static void Finish(TowerSettings set, StringBuilder report)
        {
            if (set.finish == null) set.finish = Made("Tower_Paint_Mat", "429/Tower Paint", report, m => m.enableInstancing = true);
            // (Against the field's dim blue light, in both themes: the painted colours look as they're painted.)
            set.finish.SetColor("_BaseColor", new Color(1.34f, 1.29f, 1.1f));
            EditorUtility.SetDirty(set.finish);
        }

        private static void Take(ref Material to, string path, StringBuilder report)
        {
            if (to != null) return;
            to = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (to == null) report.AppendLine("  NOT THERE: " + path);
        }

        private static Material Made(string name, string shader, StringBuilder report, System.Action<Material> dress)
        {
            string path = $"{Folder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find(shader)) { name = name };
            dress(m);
            AssetDatabase.CreateAsset(m, path);
            report.AppendLine("  made " + path);
            return m;
        }

        private static Material SlimeLook(StringBuilder report) => Made("Tower_Slime_Mat", "429/Tower Slime", report, m =>
        {
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/M_Textures/Flying_Slime/Slimes_Paint.png"));
            m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/M_Textures/Flying_Slime/Slimes_Glow.png"));
            m.SetColor("_EmissionColor", new Color(1.15f, 1.15f, 1.15f)); // (As the user's own slimes have it.)
            m.enableInstancing = true;
        });

        // ------------------------------------------------------------------------------------------------ the meshes

        private static Mesh Keep(Mesh mesh, string name, StringBuilder report)
        {
            mesh.name = name;
            mesh.RecalculateBounds();
            mesh.hideFlags = HideFlags.None;
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(Meshes).OfType<Mesh>().Where(x => x.name == name).ToArray()) Object.DestroyImmediate(old, true);
            if (AssetDatabase.LoadMainAssetAtPath(Meshes) == null) AssetDatabase.CreateAsset(mesh, Meshes);
            else AssetDatabase.AddObjectToAsset(mesh, Meshes);
            report.AppendLine($"  made {name}: {mesh.vertexCount} points, {mesh.triangles.Length / 3} triangles, {mesh.bounds.size.x:0.00} x {mesh.bounds.size.y:0.00} x {mesh.bounds.size.z:0.00} m, middle at {mesh.bounds.center.y:0.000} m");
            return mesh;
        }

        // These parts of a prefab in one mesh, seen from the prefab's root. Pivot: this part's own place becomes the middle.
        private static Mesh One(GameObject from, System.Func<MeshFilter, bool> parts, Transform pivot = null)
        {
            var list = new List<CombineInstance>();
            var space = Matrix4x4.TRS(from.transform.position, from.transform.rotation, Vector3.one).inverse;
            if (pivot != null) space = Matrix4x4.Translate(-(space.MultiplyPoint3x4(pivot.position))) * space;
            foreach (var f in from.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer r) || !r.enabled || !parts(f)) continue;
                for (int i = 0; i < f.sharedMesh.subMeshCount; i++) list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = i, transform = space * f.transform.localToWorldMatrix });
            }
            var made = new Mesh();
            made.CombineMeshes(list.ToArray(), true, true, false);
            return made;
        }

        private static void Slime(TowerSettings set, StringBuilder report)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bonus/Paint_Giant_Slime.prefab");
            if (prefab == null)
            {
                report.AppendLine("  NOT THERE: Paint_Giant_Slime.prefab");
                return;
            }
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var whole = One(go, _ => true);
            Object.DestroyImmediate(go);
            var v = whole.vertices;
            float low = v.Min(p => p.y);
            for (int i = 0; i < v.Length; i++) v[i].y -= low;
            whole.vertices = v;
            var ram = Object.Instantiate(whole);
            set.hopper = Keep(whole, "Tower_Hopper", report);

            // The ram: the same slime low and wide, its front like a wedge.
            var b = ram.bounds;
            v = ram.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                float front = Mathf.InverseLerp(b.min.z, b.max.z, v[i].z), up = Mathf.InverseLerp(0f, b.max.y, v[i].y);
                v[i] = new Vector3(v[i].x * Mathf.Lerp(1.22f, 0.98f, front), v[i].y * 0.84f, v[i].z * 1.12f + b.extents.z * 0.3f * front * (1f - up));
            }
            ram.vertices = v;
            ram.RecalculateNormals();
            set.ram = Keep(ram, "Tower_Ram", report);
        }

        private static void Flyer(TowerSettings set, StringBuilder report)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Flying_Slime.prefab");
            if (prefab == null)
            {
                report.AppendLine("  NOT THERE: Flying_Slime.prefab");
                return;
            }
            var go = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var parts = go.GetComponentsInChildren<Transform>(true);
            Transform left = parts.FirstOrDefault(t => t.name == "Slime_Wing_L"), right = parts.FirstOrDefault(t => t.name == "Slime_Wing_R");
            bool Wing(MeshFilter f) => left != null && f.transform.IsChildOf(left) || right != null && f.transform.IsChildOf(right);
            var body = One(go, f => !Wing(f));
            // (Its ball is what the rules hit: the body's middle is the flyer's place.)
            var middle = body.bounds.center;
            var v = body.vertices;
            for (int i = 0; i < v.Length; i++) v[i] -= middle;
            body.vertices = v;
            set.flyer = Keep(body, "Tower_Flyer", report);
            if (left != null)
            {
                set.wingLeft = Keep(One(go, f => f.transform.IsChildOf(left), left), "Tower_Wing_Left", report);
                set.hingeLeft = left.position - middle;
            }
            if (right != null)
            {
                set.wingRight = Keep(One(go, f => f.transform.IsChildOf(right), right), "Tower_Wing_Right", report);
                set.hingeRight = right.position - middle;
            }
            report.AppendLine($"  the wings' hinges: {set.hingeLeft:0.000} and {set.hingeRight:0.000}");
            Object.DestroyImmediate(go);
        }

        // The little tower on its card where the other games' boards show it (Other Games): the round tower as it stands there; or
        // the first greybox, with its legs.
        private static GameObject Card(TowerSettings set, StringBuilder report)
        {
            var r = set.rules;
            float radius = r.deckWide * 0.5f, rim = radius * 0.72f;
            var body = new List<CombineInstance>();
            var wood = new List<CombineInstance>();
            var deck = Matrix4x4.Translate(Vector3.up * r.High);
            if (r.Around)
            {
                body.Add(new CombineInstance { mesh = TowerMasonry.Tower(r.High, radius), transform = Matrix4x4.identity });
                wood.Add(new CombineInstance { mesh = TowerShapes.Planks(radius - 0.07f), transform = deck });
            }
            else
            {
                var pads = Enumerable.Range(0, TowerSim.Supports).Select(i => r.PadAt(i)).ToArray();
                body.Add(new CombineInstance { mesh = TowerShapes.Body(r.deckHigh, radius), transform = Matrix4x4.identity });
                body.Add(new CombineInstance { mesh = TowerShapes.Wall(radius, pads.Select(p => new Vector2(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 9f)).ToArray()), transform = deck });
                foreach (var pad in pads)
                {
                    var turn = Matrix4x4.Rotate(Quaternion.LookRotation(pad));
                    float reach = pad.magnitude - 0.42f;
                    body.Add(new CombineInstance { mesh = TowerShapes.Arm(rim, reach, r.deckHigh), transform = turn });
                    wood.Add(new CombineInstance { mesh = TowerShapes.Braces(rim, reach, r.deckHigh), transform = turn });
                }
            }
            Mesh Of(List<CombineInstance> list)
            {
                var m = new Mesh { indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(list.ToArray(), true, true, false);
                return m;
            }
            var two = new List<CombineInstance> { new() { mesh = Of(body), transform = Matrix4x4.identity }, new() { mesh = Of(wood), transform = Matrix4x4.identity } };
            var whole = new Mesh();
            whole.CombineMeshes(two.ToArray(), false, true, false);
            Keep(whole, "Tower_Card", report);
            var go = new GameObject("Tower_Card");
            go.AddComponent<MeshFilter>().sharedMesh = whole;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { r.Around ? set.finish : set.stone, set.wood };
            var made = PrefabUtility.SaveAsPrefabAsset(go, CardPath);
            Object.DestroyImmediate(go);
            report.AppendLine("  made " + CardPath);
            return made;
        }
    }
}
