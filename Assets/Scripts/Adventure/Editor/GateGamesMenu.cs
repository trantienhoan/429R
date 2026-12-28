using System;
using System.IO;
using System.Linq;
using System.Text;
using Balls;
using Game.Adventure;
using Game.Bowling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Gate Games (docs/429-All-Gates-and-Runner.md, 2026-12-25): makes what gate 2, gate 3 and the Back Road
    /// need. Re-runnable: it makes what's missing and fills empty slots; numbers, words and picks already there stay. It never
    /// touches the scene.
    /// - Import settings of the models and pictures made by Tools/SportsArt, Tools/CoinArt and Tools/RoadArt.
    /// - Prefabs/WinterSports: the snowman pin, the ball stand, the cave's snow face, the Champion's crown and belt, the coin.
    /// - Resources/Gate Games.asset, and its parts.
    /// - The four new games in Adventure Settings' list. The old ones stay in it, unlisted.
    /// </summary>
    public static class GateGamesMenu
    {
        private const string Tag = "[Gate Games]", Root = "Tools/429 Game/Gate Games/";
        private const string AssetPath = "Assets/Resources/" + GateGameSettings.ResourceName + ".asset";
        private const string Folder = "Assets/Prefabs/WinterSports", Sports = "Assets/Models/Winter_Sports/Winter_Sports.fbx";
        private const string Coins = "Assets/Data/Coins/", Road = "Assets/Data/BackRoad/";
        private const string PumpkinChart = "Assets/Models/Winter_Sports/Pumpkin_Palette.png";
        private const string PalettePath = "Assets/Themes/Christmas/Materials/Xmas_Palette_Mat.mat";
        private const string SlimePin = "Assets/Prefabs/Bowling/Slime_Pin.prefab", Arena = "Assets/Prefabs/Bowling/Bowling_Arena.prefab";

        private static Material pumpkin;

        [MenuItem(Root + "Set Up Parts And Settings", false, 50)]
        private static void Menu() => Debug.Log(Build());

        [MenuItem(Root + "Select The Settings", false, 51)]
        private static void Select() => Selection.activeObject = AssetDatabase.LoadAssetAtPath<GateGameSettings>(AssetPath);

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " not in Play mode.";
            var report = new StringBuilder(Tag + "\n");
            Directory.CreateDirectory(Folder);
            Model(Sports, report);
            Model(Coins + "Clover_Coin.fbx", report);
            Picture(Coins + "Clover_Coin.png", 256, report);
            var knight = Enumerable.Range(0, 4).Select(i => Picture($"{Road}Running_Knight_{i}.png", 256, report)).Where(s => s != null).ToArray();

            var palette = AssetDatabase.LoadAssetAtPath<Material>(PalettePath);
            if (palette == null) return report + "  MISSING " + PalettePath;
            Coin(palette, report);
            pumpkin = Pumpkin(palette, report);

            var set = AssetDatabase.LoadAssetAtPath<GateGameSettings>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<GateGameSettings>();
                AssetDatabase.CreateAsset(set, AssetPath);
                report.AppendLine("  made " + AssetPath);
            }

            // Gate 2: what the Champion wears.
            var crown = Plain("Champion_Crown", palette, report);
            var belt = Plain("Champion_Belt", palette, report);
            foreach (var rival in set.rivals)
            {
                if (rival.way != Game.Bonus.PumpkinBoxer.Manner.Champion) continue;
                if (rival.hat == null) rival.hat = crown;
                if (rival.belt == null) rival.belt = belt;
            }

            // Gate 3.
            var v = set.valley;
            if (v.rim == null) v.rim = Flat("Credit_Rim", new Color(1f, 0.78f, 0.2f), CullMode.Front, report);
            if (v.lines == null) v.lines = Flat("Lawn_Lines", Color.white, CullMode.Off, report);
            if (v.face == null) v.face = Face(palette, report);
            if (v.crown == null) v.crown = crown;
            var b = set.bowling;
            if (b.pin == null) b.pin = Pin(palette, report);
            if (b.stand == null) b.stand = Stand(palette, report);
            if (b.puff == null) b.puff = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab");
            if (b.pinSound == null) b.pinSound = Landing(report);
            if (b.decor.Length == 0)
                b.decor = new[]
                {
                    Breakable("Break_Tree", "Assets/Themes/Christmas/Decor/Xmas_Small_Tree.prefab", null, 0.85f, "Snowman_Punch_Cartoon_Small", report),
                    Breakable("Break_Parcel", "Assets/Themes/Christmas/Models/Present_Box.fbx", "Assets/Themes/Christmas/Materials/Xmas_Present_Mat.mat", 0.42f, "wood_furniture_break_1", report),
                }.Where(d => d != null).ToArray();
            foreach (var d in b.decor) if (d != null && d.name == "Break_Parcel") OneColour(d, "Assets/Themes/Christmas/Models/Present_Box.fbx", "Present_Box", report);
            if (b.decorCloud == null) b.decorCloud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bowling/Kit/SlimeBowl_Kit_Cloud_Puff.prefab");
            if (b.decorHalloween.Length == 0)
                b.decorHalloween = new[]
                {
                    Breakable("Break_Pumpkin", "Assets/Prefabs/PlayGround/House_Pieces/House_pumpkin_0.prefab", null, 0.45f, "wood_furniture_break_1", report),
                    Breakable("Break_Box", "Assets/Prefabs/PlayGround/House_Pieces/House_Wood_Box.prefab", null, 0.42f, "wood_furniture_break_2", report),
                }.Where(d => d != null).ToArray();

            // The Back Road.
            if (set.backRoad.knight == null || set.backRoad.knight.Length == 0) set.backRoad.knight = knight;

            Games(report);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  switches: gate 2 {set.gate2}, gate 3 {set.gate3}, Back Road {set.road}");
            return report.ToString();
        }

        // ------------------------------------------------------------------------------------------------ the list

        // (Bests and settings hang on these ids: never change them. No medals: nobody has played for them yet.)
        private static void Games(StringBuilder report)
        {
            var all = AssetDatabase.LoadAssetAtPath<AdventureSettings>("Assets/Resources/" + AdventureSettings.ResourceName + ".asset");
            if (all == null)
            {
                report.AppendLine("  MISSING Adventure Settings");
                return;
            }
            Game("box.arena", 2, "BoxingArena", "BOXING ARENA", "Five fighters. Then the Champion.", "ABOUT 3 MINUTES", "time", true, "quick", null);
            Game("box.club", 2, "FightClub", "FIGHT CLUB", "Three minutes. Every knockdown counts.", "3 MINUTES", "KOs", false, "quick", "punch");
            Game("sport.valley", 3, "WinterValley", "BALL VALLEY", "Peaceful, or Battle.", "1 TO 5 MINUTES", "time", true, "valley", null);
            Game("sport.bowling", 3, "SnowBowling", "SNOW BOWLING", "Three rounds. Two throws a rack.", "ABOUT 3 MINUTES", "POINTS", false, "bowling", null);
            EditorUtility.SetDirty(all);

            // Its prefab and its look: those of the game it grew out of.
            void Game(string id, int gate, string kind, string title, string line, string time, string unit, bool less, string from, string look)
            {
                if (Array.Exists(all.gates.list, x => x.id == id)) return;
                if (!Enum.TryParse(kind, out AdventureSettings.Kind k))
                {
                    report.AppendLine($"  NOT YET: {title} (Adventure Settings has no kind {kind})");
                    return;
                }
                var old = Array.Find(all.gates.list, x => x.id == from);
                var shown = Array.Find(all.gates.list, x => x.id == (look ?? from));
                if (old == null)
                {
                    report.AppendLine($"  MISSING the old game '{from}' for {title}");
                    return;
                }
                var made = new AdventureSettings.Activity
                {
                    id = id, gate = gate, kind = k, title = title, line = line, time = time, unit = unit, lowerIsBetter = less,
                    prefab = id == "sport.bowling" ? AssetDatabase.LoadAssetAtPath<GameObject>(Arena) : old.prefab, at = old.at, model = shown != null ? shown.model : old.model,
                };
                if (id == "sport.bowling") made.model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Snow_Pin.prefab");
                if (id == "box.arena") made.model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Champion_Crown.prefab");
                all.gates.list = all.gates.list.Append(made).ToArray();
                report.AppendLine($"  a new game: {title} ({id})");
            }
        }

        // ------------------------------------------------------------------------------------------------ what it makes

        // Closed low meshes in flat palette colours: no materials of their own, no colliders.
        private static void Model(string path, StringBuilder report)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter m)
            {
                report.AppendLine("  MISSING " + path);
                return;
            }
            if (m.materialImportMode == ModelImporterMaterialImportMode.None && !m.importAnimation && !m.isReadable) return;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importAnimation = m.importCameras = m.importLights = m.importBlendShapes = false;
            m.animationType = ModelImporterAnimationType.None;
            m.isReadable = false;
            m.SaveAndReimport();
        }

        private static Sprite Picture(string path, int size, StringBuilder report)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter t)
            {
                report.AppendLine("  MISSING " + path);
                return null;
            }
            if (t.textureType != TextureImporterType.Sprite || t.maxTextureSize != size)
            {
                t.textureType = TextureImporterType.Sprite;
                t.spriteImportMode = SpriteImportMode.Single;
                t.alphaIsTransparency = true;
                t.mipmapEnabled = true;
                t.wrapMode = TextureWrapMode.Clamp;
                t.maxTextureSize = size;
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Mesh Part(string name) => AssetDatabase.LoadAllAssetsAtPath(Sports).OfType<Mesh>().FirstOrDefault(m => m.name == name);

        private static Transform Look(string name, Mesh mesh, Material mat, Transform parent, Vector3 at, Quaternion turn, float size = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(at, turn);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var look = go.AddComponent<MeshRenderer>();
            look.sharedMaterial = mat;
            look.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        // The Christmas chart's material with the pumpkin chart in it.
        private static Material Pumpkin(Material snow, StringBuilder report)
        {
            const string path = Folder + "/Pumpkin_Palette_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            if (AssetImporter.GetAtPath(PumpkinChart) is not TextureImporter t)
            {
                report.AppendLine("  MISSING " + PumpkinChart);
                return null;
            }
            t.mipmapEnabled = false;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            var chart = AssetDatabase.LoadAssetAtPath<Texture2D>(PumpkinChart);
            mat = new Material(snow) { name = "Pumpkin_Palette_Mat" };
            foreach (string slot in new[] { "_BaseMap", "_MainTex" }) if (mat.HasProperty(slot)) mat.SetTexture(slot, chart);
            AssetDatabase.CreateAsset(mat, path);
            report.AppendLine("  made " + path);
            return mat;
        }

        // Snow at Christmas, pumpkin at Halloween.
        private static void Seasons(GameObject go, Material snow)
        {
            var paint = new SerializedObject(go.AddComponent<SeasonPaint>());
            paint.FindProperty("snow").objectReferenceValue = snow;
            paint.FindProperty("pumpkin").objectReferenceValue = pumpkin;
            paint.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject Save(GameObject go, StringBuilder report)
        {
            var made = PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{go.name}.prefab");
            report.AppendLine($"  made {go.name}: {go.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh != null ? f.sharedMesh.triangles.Length / 3 : 0)} triangles");
            Object.DestroyImmediate(go);
            return made;
        }

        private static GameObject Have(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");

        private static GameObject Plain(string name, Material mat, StringBuilder report)
        {
            var mesh = Part(name);
            if (Have(name) != null || mesh == null) return Have(name);
            var go = new GameObject(name);
            Look("Look", mesh, mat, go.transform, Vector3.zero, Quaternion.identity);
            return Save(go, report);
        }

        private static void Coin(Material palette, StringBuilder report)
        {
            const string path = Coins + "Clover_Coin.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
            var mesh = AssetDatabase.LoadAllAssetsAtPath(Coins + "Clover_Coin.fbx").OfType<Mesh>().FirstOrDefault();
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(Coins + "Clover_Coin_Palette.png");
            if (mesh == null || picture == null)
            {
                report.AppendLine("  MISSING the coin's mesh or palette");
                return;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Coins + "Clover_Coin.mat");
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Clover_Coin" };
                mat.SetTexture("_BaseMap", picture);
                mat.SetFloat("_Metallic", 0.35f);
                mat.SetFloat("_Smoothness", 0.55f);
                // (A little light of its own: the rooftops are dark.)
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetTexture("_EmissionMap", picture);
                mat.SetColor("_EmissionColor", new Color(0.3f, 0.3f, 0.3f));
                AssetDatabase.CreateAsset(mat, Coins + "Clover_Coin.mat");
            }
            var go = new GameObject("Clover_Coin");
            Look("Look", mesh, mat, go.transform, Vector3.zero, Quaternion.identity);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            report.AppendLine("  made Clover_Coin");
        }

        // The slime pins' own foot, body and weight, so he falls as they do.
        private static SnowPin Pin(Material mat, StringBuilder report)
        {
            var have = Have("Snow_Pin");
            if (have != null) return have.GetComponent<SnowPin>();
            if (Part("Snow_Pin") == null) return null;
            var slime = AssetDatabase.LoadAssetAtPath<GameObject>(SlimePin);
            var grip = slime != null ? slime.GetComponent<CapsuleCollider>().sharedMaterial : null;
            if (grip == null) report.AppendLine("  no slime pin to take the grip from");
            var go = new GameObject("Snow_Pin");
            var body = go.AddComponent<Rigidbody>();
            body.mass = 1.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            var foot = go.AddComponent<BoxCollider>();
            foot.size = new Vector3(0.08f, 0.04f, 0.08f);
            foot.center = Vector3.up * 0.02f;
            foot.sharedMaterial = grip;
            var tall = go.AddComponent<CapsuleCollider>();
            tall.radius = 0.12f;
            tall.height = 0.64f;
            tall.center = Vector3.up * 0.34f;
            tall.sharedMaterial = grip;
            var look = new GameObject("Look").transform;
            look.SetParent(go.transform, false);
            Look("Body", Part("Snow_Pin"), mat, look, Vector3.zero, Quaternion.identity);
            // (Blender's -Y is Unity's +Z: his face.)
            var hat = Look("Hat", Part("Snow_Pin_Hat"), mat, look, new Vector3(0f, 0.605f, -0.01f), Quaternion.Euler(-8f, 0f, 6f));
            var nose = Look("Nose", Part("Snow_Pin_Nose"), mat, look, new Vector3(0f, 0.545f, 0.09f), Quaternion.identity);
            var grin = Look("Grin", Part("Snow_Pin_Grin"), mat, look, new Vector3(0f, 0.515f, 0.095f), Quaternion.identity);
            grin.gameObject.SetActive(false);
            var pin = new SerializedObject(go.AddComponent<SnowPin>());
            pin.FindProperty("look").objectReferenceValue = look;
            var loose = pin.FindProperty("loose");
            loose.arraySize = 2;
            loose.GetArrayElementAtIndex(0).objectReferenceValue = hat;
            loose.GetArrayElementAtIndex(1).objectReferenceValue = nose;
            pin.FindProperty("grin").objectReferenceValue = grin.gameObject;
            pin.ApplyModifiedPropertiesWithoutUndo();
            Seasons(go, mat);
            return Save(go, report).GetComponent<SnowPin>();
        }

        private static GameObject Stand(Material mat, StringBuilder report)
        {
            var mesh = Part("Snow_Stand");
            if (Have("Snow_Stand") != null || mesh == null) return Have("Snow_Stand");
            var go = new GameObject("Snow_Stand");
            Look("Look", mesh, mat, go.transform, Vector3.zero, Quaternion.identity);
            // (Its dish holds the ball: the mesh itself, it never moves.)
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            Seasons(go, mat);
            return Save(go, report);
        }

        // Only the look of something there is (its meshes and materials, this high), with a box to hit: one hit breaks it.
        private static GameObject Breakable(string name, string from, string material, float high, string sound, StringBuilder report)
        {
            if (Have(name) != null) return Have(name);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(from);
            var mat = material != null ? AssetDatabase.LoadAssetAtPath<Material>(material) : null;
            if (source == null)
            {
                report.AppendLine("  MISSING " + from);
                return null;
            }
            var go = new GameObject(name);
            var look = new GameObject("Look").transform;
            look.SetParent(go.transform, false);
            var shape = new Bounds();
            foreach (var f in source.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null || !f.TryGetComponent(out MeshRenderer r) || !r.enabled) continue;
                var part = Look(f.name, f.sharedMesh, null, look, Vector3.zero, Quaternion.identity);
                part.SetPositionAndRotation(f.transform.position, f.transform.rotation);
                part.localScale = f.transform.lossyScale;
                part.GetComponent<MeshRenderer>().sharedMaterials = mat != null ? r.sharedMaterials.Select(_ => mat).ToArray() : r.sharedMaterials;
                var b = part.GetComponent<MeshRenderer>().bounds;
                if (look.childCount == 1) shape = b;
                else shape.Encapsulate(b);
            }
            if (look.childCount == 0 || shape.size.y <= 0f)
            {
                Object.DestroyImmediate(go);
                report.AppendLine("  nothing to see in " + from);
                return null;
            }
            float size = high / shape.size.y;
            look.localScale = Vector3.one * size;
            look.localPosition = -size * new Vector3(shape.center.x, shape.min.y, shape.center.z);
            var hit = new GameObject("Hit");
            hit.transform.SetParent(go.transform, false);
            var box = hit.AddComponent<BoxCollider>();
            box.size = shape.size * size;
            box.center = Vector3.up * (high * 0.5f);
            var decor = new SerializedObject(hit.AddComponent<Game.Themes.BreakableDecor>());
            decor.FindProperty("look").objectReferenceValue = go.transform;
            decor.FindProperty("health").intValue = 1;
            decor.FindProperty("minWeaponSpeed").floatValue = 1f;
            decor.FindProperty("candyCount").intValue = 0;
            decor.FindProperty("puff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab");
            decor.FindProperty("puffSize").floatValue = 0.8f;
            decor.FindProperty("volume").floatValue = 0.7f;
            var clip = AssetDatabase.FindAssets(sound + " t:AudioClip").Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(c => c != null && c.name == sound);
            if (clip == null) report.AppendLine("  MISSING the sound " + sound);
            var sounds = decor.FindProperty("breakSounds");
            sounds.arraySize = clip != null ? 1 : 0;
            if (clip != null) sounds.GetArrayElementAtIndex(0).objectReferenceValue = clip;
            decor.ApplyModifiedPropertiesWithoutUndo();
            return Save(go, report);
        }

        // Its model holds the same thing in several colours, all in one place (the present: five). Only the first stays, and it takes
        // one of the colours by chance as it appears, as the present boxes in the rooms do.
        private static void OneColour(GameObject prefab, string model, string first, StringBuilder report)
        {
            var looks = AssetDatabase.LoadAllAssetsAtPath(model).OfType<Mesh>().Where(m => m.name.StartsWith(first))
                .OrderBy(m => m.name == first ? 0 : 1).ThenBy(m => m.name, StringComparer.Ordinal).ToArray();
            if (looks.Length < 2 || looks[0].name != first) return;
            string path = AssetDatabase.GetAssetPath(prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var shown = root.GetComponentsInChildren<MeshFilter>(true).Where(f => looks.Contains(f.sharedMesh)).ToArray();
                var stays = shown.FirstOrDefault(f => f.sharedMesh == looks[0]);
                if (stays == null || (shown.Length == 1 && root.GetComponent<Game.Themes.ThemeRandomLook>() != null)) return;
                foreach (var f in shown) if (f != stays) Object.DestroyImmediate(f.gameObject);
                if (!root.TryGetComponent(out Game.Themes.ThemeRandomLook picker)) picker = root.AddComponent<Game.Themes.ThemeRandomLook>();
                picker.group = prefab.name;
                picker.parts = new[] { new Game.Themes.ThemeRandomLook.Part { filter = stays, looks = looks } };
                PrefabUtility.SaveAsPrefabAsset(root, path);
                report.AppendLine($"  {prefab.name}: one of {looks.Length} colours, not all of them in one place");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Behind the hole, looking over it (+Z is into the valley).
        private static CaveFace Face(Material mat, StringBuilder report)
        {
            var have = Have("Cave_Face");
            if (have != null) return have.GetComponent<CaveFace>();
            if (Part("Cave_Mound") == null) return null;
            var go = new GameObject("Cave_Face");
            Look("Mound", Part("Cave_Mound"), mat, go.transform, Vector3.zero, Quaternion.identity);
            Look("Nose", Part("Cave_Nose"), mat, go.transform, new Vector3(0f, 0.78f, 0.55f), Quaternion.identity);
            var face = go.AddComponent<CaveFace>();
            face.lip = Look("Lip", Part("Cave_Lip"), mat, go.transform, new Vector3(0f, 0.2f, 0.62f), Quaternion.identity);
            face.left = Look("Cheek L", Part("Cave_Cheek"), mat, go.transform, new Vector3(1.05f, 0.55f, 0.4f), Quaternion.identity);
            Seasons(go, mat);
            face.right = Look("Cheek R", Part("Cave_Cheek"), mat, go.transform, new Vector3(-1.05f, 0.55f, 0.4f), Quaternion.identity);
            return Save(go, report).GetComponent<CaveFace>();
        }

        private static Material Flat(string name, Color colour, CullMode cull, StringBuilder report)
        {
            string path = $"{Folder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Cull", (float)cull);
            mat.doubleSidedGI = false;
            AssetDatabase.CreateAsset(mat, path);
            report.AppendLine("  made " + path);
            return mat;
        }

        // The arena's own snowy landing, for the pins.
        private static AudioClip Landing(StringBuilder report)
        {
            string path = AssetDatabase.GUIDToAssetPath("e0223e15ca33742104b45bcfdd0445ca");
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) report.AppendLine("  MISSING the pins' sound");
            return clip;
        }
    }
}
