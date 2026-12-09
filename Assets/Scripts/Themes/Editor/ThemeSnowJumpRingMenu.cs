using System.Collections.Generic;
using System.Text;
using Game.Bonus;
using Game.Combat;
using Game.Enemies;
using Game.Themes;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Christmas Setup > 19 Snowman Snow Blasts: the snowman boss's big blasts in snow (user, 2026-12-09).
    /// - Jump take-off ("when he jumps, leaves a smoke spread out effect"; picked: a white snow-smoke ring spreading out
    ///   along the floor from his feet, Christmas only). Snow_Jump_Ring is Boss_Ground_Blast copied, with only its floor
    ///   parts kept: the flat Shockwave ring and the Dust Ring of chunky puffs rolling outwards, white and icy, wider,
    ///   fuller and puffier, on Snow_Arm_Puff_Mat (menu 15's snow puff material). Its Boom flash, dark Smoke Column and Dirt
    ///   (brown and pumpkin-orange bits) are taken out.
    /// - Jump landing ("make the landing smoke snow too"), transform and death ("make the transform and death smoke snow
    ///   too"). Snow_Jump_Landing is Boss_Ground_Blast copied with every part kept and sized as before, in snow: an
    ///   icy-white Boom flash, an icy Shockwave, a white Dust Ring and Smoke Column, and snow chunks for the Dirt. The
    ///   puffs are on Snow_Jump_Smoke_Mat (the blast's own smoke material copied, lighter underneath, as see-through as the
    ///   smoke was), so the big cloud right where the player stands doesn't white out the view.
    /// - Its death bursts: each body piece bursts into Snow_Boss_Break (pumpkin_2_Drop copied in its Christmas snowball
    ///   look, so made only while Christmas is on; its orange Smoke_Blast white) with Snow_Boss_Puff (Smoke_Flash_Small_Puff
    ///   copied, white; the boss's little puff, so also when it's hit as a head, gets dizzy or calls its minions).
    /// - Everything else ("Yes, all snow": the butt break, fist slams, sinking dust, claps...): its Ground Blast is
    ///   Snow_Jump_Landing too; its Hit Blast (where a blow lands on the player) is Snow_Boss_Hit (Boss_Hit_Blast copied:
    ///   icy-white flash and ring, white puffs) and its Scrape Dust (round it while it spins) Snow_Boss_Scrape
    ///   (Boss_Scrape_Dust copied: white dust, snow bits).
    /// - Its vomit ("make the vomit smoke snow too"): Snow_Vomit_Stream and Snow_Vomit_Cloud are Boss_Vomit_Stream and
    ///   Boss_Vomit_Cloud (which it copies at load, not pooled) copied, white/icy on Snow_Vomit_Smoke_Mat (their Smoke Puff
    ///   3D Dark copied, lighter underneath, as thick as before: the cloud still hides its bugs coming out).
    /// - Its punch hit splat ("make the punch hit smoke snow too"): the Hit Splash (Enemy_Hit_Splash) tinted icy white
    ///   for it. It gets a Hit Splash Colour (added once, at Hit Settings' Pumpkin Splash orange, what it splashed
    ///   before) whose colour is a theme row.
    /// - The Boxing Snowman's punch splat ("Yes, do it"): Pumpkin_Man's PumpkinBoxer Hit Effect (a head punch; it doesn't
    ///   use the Hit Splash) is Snow_Boxer_Hit: Whack_Hit_Pumpkin copied, its flash, ring, seeds and puff icy white and
    ///   its orange pulp snow bits. Its Puff Effect (where its pieces land, as it's knocked down, at its gloves; "make the
    ///   boxing snowman's landing puff snow too") is the boss's Snow_Boss_Puff.
    /// All are made once, then their values set on every run. Theme rows put them in pumpkin_boss_Z's PumpkinBossFx Take
    /// Off Blast, Landing Blast, Ground Blast, Hit Blast, Scrape Dust, Vomit Stream and Vomit Cloud, and its
    /// PumpkinBossBrain Smoke and Pumpkin Break (the Doom boss is its variant). Halloween keeps the old ones (no Take Off or Landing Blast = the ground blasts). The
    /// booms play either way.
    /// Works on either theme (the break is made only on Christmas).
    /// </summary>
    public static class ThemeSnowJumpRingMenu
    {
        private const string Tag = "[Snowman Snow Blasts]";
        private const string MenuPath = "Tools/429 Game/Theme/Christmas Setup/19 Snowman Snow Blasts";
        public const string Note = "Snowman Snow Blasts";
        private const string Source = "Assets/Prefabs/Enemies/Boss_FX/Boss_Ground_Blast.prefab";
        private const string PuffSource = "Assets/Prefabs/Effects/Smoke/Smoke_Flash_Small_Puff.prefab";
        private const string BreakSource = "Assets/Prefabs/Items/Broken_Stuffs/pumpkin_2_Drop.prefab";
        private const string HitSource = "Assets/Prefabs/Enemies/Boss_FX/Boss_Hit_Blast.prefab";
        private const string ScrapeSource = "Assets/Prefabs/Enemies/Boss_FX/Boss_Scrape_Dust.prefab";
        public const string HitPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Boss_Hit.prefab";
        public const string ScrapePath = ChristmasThemeSetup.Folder + "/Effects/Snow_Boss_Scrape.prefab";
        public const string RingPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Jump_Ring.prefab";
        public const string LandingPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Jump_Landing.prefab";
        public const string PuffPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Boss_Puff.prefab";
        public const string BreakPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Boss_Break.prefab";
        public const string SmokeMatPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Jump_Smoke_Mat.mat";
        public const string VomitMatPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Vomit_Smoke_Mat.mat";
        private const string VomitDarkMatPath = "Assets/Data/Effects/Smoke Puff 3D Dark.mat";
        private const string VomitStreamSource = "Assets/Prefabs/Enemies/Boss_FX/Boss_Vomit_Stream.prefab";
        private const string VomitCloudSource = "Assets/Prefabs/Enemies/Boss_FX/Boss_Vomit_Cloud.prefab";
        public const string VomitStreamPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Vomit_Stream.prefab";
        public const string VomitCloudPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Vomit_Cloud.prefab";
        private const string BoxerPrefab = "Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab";
        private const string GatePrefab = "Assets/Prefabs/Gates/Boxing_Gate.prefab";
        private const string SparringPrefab = "Assets/Prefabs/Bonus/Sparring/Sparring_Round.prefab";
        private const string BoxerHitSource ="Assets/Prefabs/Bonus/Whack/Whack_Hit_Pumpkin.prefab";
        public const string BoxerHitPath = ChristmasThemeSetup.Folder + "/Effects/Snow_Boxer_Hit.prefab";
        private static readonly Color VomitShade = new(0.8f, 0.87f, 0.96f, 1f);
        // Its punch splat: icy white (the splash mixes in more white for its light parts), still seen on its white body.
        private static readonly Color SplashIce = new(0.8f, 0.9f, 1f, 1f);
        private const string BossPrefab = "Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab";
        private static readonly string[] RingDrops = { "Boom", "Smoke Column", "Dirt" };
        private static readonly Color SnowWhite = new(1f, 1f, 1f, 1f);
        private static readonly Color SnowIce = new(0.86f, 0.93f, 1f, 1f);
        private static readonly Color RingIce = new(0.9f, 0.95f, 1f, 1f);
        private static readonly Color FlashIce = new(0.85f, 0.93f, 1f, 1f);
        private static readonly Color ChunkIce = new(0.78f, 0.88f, 1f, 1f);
        // The take-off Dust Ring: wider, fuller and puffier than the ground blast's (speed 7-11, 20 puffs, size 1-1.6), so it
        // reads as one cloud of snow smoke spreading out rather than separate lumps.
        private const float DustSpeedMin = 8.5f, DustSpeedMax = 13f;
        private const int DustPuffs = 32;
        private const float DustSizeMin = 1.5f, DustSizeMax = 2.4f;

        [MenuItem(MenuPath, false, 58)]
        private static void Menu() => Build();

        public static string Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Log("not in Play mode.");
            var report = new StringBuilder(Tag + ":\n");
            var pack = ThemeMenu.Pack(ThemeState.Christmas);
            bool christmasOn = ThemeMenu.Current == pack.themeName;
            var smokeMat = SmokeMat(report);
            var ring = Ring(report);
            var landing = Landing(report, smokeMat);
            var puff = Puff(report, smokeMat);
            var bossBreak = Break(report, smokeMat, christmasOn);
            var hit = Recolour(HitSource, HitPath, report, smokeMat);
            var scrape = Recolour(ScrapeSource, ScrapePath, report, smokeMat);
            if (ring == null || landing == null) return Log(report.ToString());

            AddSplashColour(report);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefab);
            var fx = asset != null ? asset.GetComponentInChildren<PumpkinBossFx>(true) : null;
            var brain = asset != null ? asset.GetComponentInChildren<PumpkinBossBrain>(true) : null;
            if (fx == null || brain == null) return Log(report + "  no PumpkinBossFx or PumpkinBossBrain in " + BossPrefab);
            string fxPart = PartPath(fx.transform, asset.transform), brainPart = PartPath(brain.transform, asset.transform);
            var rows = new List<ThemeSwap>
            {
                new() { path = fxPart, component = nameof(PumpkinBossFx), property = "takeOffBlast", kind = ThemeValueKind.Object, themeObject = ring, note = Note + ": take-off Snow_Jump_Ring" },
                new() { path = fxPart, component = nameof(PumpkinBossFx), property = "landingBlast", kind = ThemeValueKind.Object, themeObject = landing, note = Note + ": landing, transform, death Snow_Jump_Landing" },
                new() { path = fxPart, component = nameof(PumpkinBossFx), property = "groundBlast", kind = ThemeValueKind.Object, themeObject = landing, note = Note + ": every other ground blast Snow_Jump_Landing" },
            };
            var names = new List<string> { "Take Off Blast (Snow_Jump_Ring)", "Landing Blast (Snow_Jump_Landing)", "Ground Blast (Snow_Jump_Landing)" };
            if (hit != null)
            {
                rows.Add(new() { path = fxPart, component = nameof(PumpkinBossFx), property = "hitBlast", kind = ThemeValueKind.Object, themeObject = hit, note = Note + ": blow lands Snow_Boss_Hit" });
                names.Add("Hit Blast (Snow_Boss_Hit)");
            }
            if (scrape != null)
            {
                rows.Add(new() { path = fxPart, component = nameof(PumpkinBossFx), property = "scrapeDust", kind = ThemeValueKind.Object, themeObject = scrape, note = Note + ": spin dust Snow_Boss_Scrape" });
                names.Add("Scrape Dust (Snow_Boss_Scrape)");
            }
            if (asset.GetComponent<HitSplashColour>() != null)
            {
                rows.Add(new() { path = "", component = nameof(HitSplashColour), property = "colour", kind = ThemeValueKind.Color, themeColor = SplashIce, note = Note + ": punch splat icy white" });
                names.Add("Hit Splash Colour (icy white)");
            }
            // Its vomit smoke (prefabs it copies at load): snow copies.
            var vomitMat = VomitMat(report);
            foreach (var (prop, source, copyPath) in new[] { ("vomitStream", VomitStreamSource, VomitStreamPath), ("vomitCloud", VomitCloudSource, VomitCloudPath) })
            {
                var vomit = Vomit(source, copyPath, report, vomitMat);
                if (vomit == null) continue;
                rows.Add(new() { path = fxPart, component = nameof(PumpkinBossFx), property = prop, kind = ThemeValueKind.Object, themeObject = vomit, note = Note + ": vomit " + vomit.name });
                names.Add($"{prop} ({vomit.name})");
            }
            if (puff != null)
            {
                rows.Add(new() { path = brainPart, component = nameof(PumpkinBossBrain), property = "smoke", kind = ThemeValueKind.Object, themeObject = puff, note = Note + ": little puff Snow_Boss_Puff" });
                names.Add("Smoke (Snow_Boss_Puff)");
            }
            if (bossBreak != null)
            {
                rows.Add(new() { path = brainPart, component = nameof(PumpkinBossBrain), property = "pumpkinBreak", kind = ThemeValueKind.Object, themeObject = bossBreak, note = Note + ": death bursts Snow_Boss_Break" });
                names.Add("Pumpkin Break (Snow_Boss_Break)");
            }
            ThemeMenu.SetRows(pack, BossPrefab, rows);
            // The Boxing Snowman's head punches.
            var boxerHit = BoxerHit(report);
            var man = AssetDatabase.LoadAssetAtPath<GameObject>(BoxerPrefab);
            var boxer = man != null ? man.GetComponentInChildren<PumpkinBoxer>(true) : null;
            if (boxerHit != null && boxer != null)
            {
                string boxerPart = PartPath(boxer.transform, man.transform);
                var boxerRows = new List<ThemeSwap>
                {
                    new() { path = boxerPart, component = nameof(PumpkinBoxer), property = "hitEffect", kind = ThemeValueKind.Object, themeObject = boxerHit, note = Note + ": Boxing Snowman punch splat Snow_Boxer_Hit" },
                };
                // Its puff where pieces land (and as it's knocked down, at its gloves...): the boss's white snow puff.
                if (puff != null)
                    boxerRows.Add(new() { path = boxerPart, component = nameof(PumpkinBoxer), property = "puffEffect", kind = ThemeValueKind.Object, themeObject = puff, note = Note + ": Boxing Snowman puff Snow_Boss_Puff" });
                ThemeMenu.SetRows(pack, BoxerPrefab, boxerRows);
                report.AppendLine($"  {BoxerPrefab}: Christmas rows Hit Effect (Snow_Boxer_Hit)" + (puff != null ? ", Puff Effect (Snow_Boss_Puff)" : "") +
                                  "; Halloween keeps Whack_Hit_Pumpkin and Smoke_Flash_Small_Puff");
            }
            else if (boxer == null) report.AppendLine("  no PumpkinBoxer in " + BoxerPrefab);
            // The Boxing Gate's and the sparring round's own puff (the big one as the next man comes in after a KO, the
            // chest, the seed pieces and the level pick): the same white snow puff.
            if (puff != null)
            {
                RoundPuff<Game.Gates.BoxingGate>(pack, GatePrefab, puff, report);
                RoundPuff<SparringRound>(pack, SparringPrefab, puff, report);
            }
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {BossPrefab}: Christmas rows " + string.Join(", ", names) + "; Halloween keeps the old ones");
            report.AppendLine("  rows: note '" + Note + "' (theme now " + ThemeMenu.Current + ")");
            return Log(report.ToString());
        }

        /// <summary>One Christmas row: the round's puffEffect (on its T component) becomes the snow puff.</summary>
        private static void RoundPuff<T>(ThemePack pack, string prefabPath, GameObject puff, StringBuilder report) where T : Component
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var part = root != null ? root.GetComponentInChildren<T>(true) : null;
            if (part == null)
            {
                report.AppendLine($"  no {typeof(T).Name} in {prefabPath}");
                return;
            }
            ThemeMenu.SetRows(pack, prefabPath, new List<ThemeSwap>
            {
                new() { path = PartPath(part.transform, root.transform), component = typeof(T).Name, property = "puffEffect", kind = ThemeValueKind.Object, themeObject = puff, note = Note + ": " + typeof(T).Name + " puff Snow_Boss_Puff" },
            });
            report.AppendLine($"  {prefabPath}: Christmas row Puff Effect (Snow_Boss_Puff); Halloween keeps Smoke_Flash_Small_Puff");
        }

        /// <summary>Snow_Jump_Ring: the ground blast's floor ring and rolling dust ring, white and icy (see the class).</summary>
        private static GameObject Ring(StringBuilder report)
        {
            if (!Copy(Source, RingPath, report)) return null;
            var snowMat = AssetDatabase.LoadAssetAtPath<Material>(ThemeSnowArmMenu.PuffMatPath);
            var root = PrefabUtility.LoadPrefabContents(RingPath);
            var done = new List<string>();
            try
            {
                foreach (var name in RingDrops)
                {
                    var t = root.transform.Find(name);
                    if (t == null) continue;
                    Object.DestroyImmediate(t.gameObject);
                    done.Add("took out " + name);
                }
                if (Part(root, "Shockwave", out var wave, out _))
                {
                    var main = wave.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(RingIce);
                    done.Add("Shockwave icy white");
                }
                if (Part(root, "Dust Ring", out var dust, out var look))
                {
                    var main = dust.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, SnowIce);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(DustSpeedMin, DustSpeedMax);
                    main.startSize = new ParticleSystem.MinMaxCurve(DustSizeMin, DustSizeMax);
                    var emission = dust.emission;
                    if (emission.burstCount > 0)
                    {
                        var burst = emission.GetBurst(0);
                        burst.count = DustPuffs;
                        emission.SetBurst(0, burst);
                    }
                    if (snowMat != null && look != null) look.sharedMaterial = snowMat;
                    done.Add($"Dust Ring white/icy, {DustPuffs} puffs, size {DustSizeMin}-{DustSizeMax}, speed {DustSpeedMin}-{DustSpeedMax}" +
                             (snowMat != null ? ", Snow_Arm_Puff_Mat" : ", NO snow material (run menu 15)"));
                }
                PrefabUtility.SaveAsPrefabAsset(root, RingPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {RingPath}: " + string.Join(", ", done));
            return AssetDatabase.LoadAssetAtPath<GameObject>(RingPath);
        }

        /// <summary>Snow_Jump_Landing: the whole ground blast in snow, sizes as they were (see the class).</summary>
        private static GameObject Landing(StringBuilder report, Material smokeMat)
        {
            if (!Copy(Source, LandingPath, report)) return null;
            var root = PrefabUtility.LoadPrefabContents(LandingPath);
            var done = new List<string>();
            try
            {
                if (Part(root, "Boom", out var boom, out _))
                {
                    var main = boom.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, FlashIce);
                    done.Add("Boom icy-white flash");
                }
                if (Part(root, "Shockwave", out var wave, out _))
                {
                    var main = wave.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(RingIce);
                    done.Add("Shockwave icy");
                }
                foreach (var name in new[] { "Dust Ring", "Smoke Column" })
                {
                    if (Part(root, name, out var smoke, out var look)) done.Add(name + SnowSmoke(smoke, look, smokeMat));
                }
                if (Part(root, "Dirt", out var dirt, out _))
                {
                    var main = dirt.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, ChunkIce);
                    done.Add("Dirt -> snow chunks");
                }
                PrefabUtility.SaveAsPrefabAsset(root, LandingPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {LandingPath}: " + string.Join(", ", done));
            return AssetDatabase.LoadAssetAtPath<GameObject>(LandingPath);
        }

        /// <summary>Snow_Boss_Puff: the boss's little grey puff (a flash and a few smoke puffs) in snow (see the class).</summary>
        private static GameObject Puff(StringBuilder report, Material smokeMat)
        {
            if (!Copy(PuffSource, PuffPath, report)) return null;
            var root = PrefabUtility.LoadPrefabContents(PuffPath);
            var done = new List<string>();
            try
            {
                if (root.TryGetComponent(out ParticleSystem flash))
                {
                    var main = flash.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(RingIce);
                    done.Add("flash icy white");
                }
                if (Part(root, "smoke_small", out var smoke, out var look)) done.Add("smoke_small" + SnowSmoke(smoke, look, smokeMat));
                PrefabUtility.SaveAsPrefabAsset(root, PuffPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {PuffPath}: " + string.Join(", ", done));
            return AssetDatabase.LoadAssetAtPath<GameObject>(PuffPath);
        }

        /// <summary>
        /// Snow_Boss_Break: pumpkin_2_Drop (whose pieces the Christmas theme makes snowballs) copied while Christmas is on,
        /// so the copy keeps the snowballs; its orange Smoke_Blast white (see the class).
        /// </summary>
        private static GameObject Break(StringBuilder report, Material smokeMat, bool christmasOn)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BreakPath) == null && !christmasOn)
            {
                report.AppendLine($"  {BreakPath}: not made (it copies pumpkin_2_Drop's snowball look: switch the theme to Christmas and run again)");
                return null;
            }
            if (!Copy(BreakSource, BreakPath, report)) return null;
            var root = PrefabUtility.LoadPrefabContents(BreakPath);
            var done = new List<string>();
            try
            {
                if (Part(root, "Smoke_Blast", out var smoke, out var look)) done.Add("Smoke_Blast" + SnowSmoke(smoke, look, smokeMat));
                PrefabUtility.SaveAsPrefabAsset(root, BreakPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {BreakPath}: " + string.Join(", ", done));
            return AssetDatabase.LoadAssetAtPath<GameObject>(BreakPath);
        }

        /// <summary>
        /// Snow_Boss_Hit / Snow_Boss_Scrape: a boss blast copied with every part in snow by its name: flashes (Boom) and
        /// rings icy white, puffs and dust white on the snow smoke material, dirt snow bits.
        /// </summary>
        private static GameObject Recolour(string source, string path, StringBuilder report, Material smokeMat)
        {
            if (!Copy(source, path, report)) return null;
            var root = PrefabUtility.LoadPrefabContents(path);
            var done = new List<string>();
            try
            {
                foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = system.main;
                    system.TryGetComponent(out ParticleSystemRenderer look);
                    switch (system.name)
                    {
                        case "Boom":
                            main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, FlashIce);
                            done.Add("Boom icy-white flash");
                            break;
                        case "Ring":
                            main.startColor = new ParticleSystem.MinMaxGradient(RingIce);
                            done.Add("Ring icy");
                            break;
                        case "Puffs":
                        case "Dust":
                            done.Add(system.name + SnowSmoke(system, look, smokeMat));
                            break;
                        case "Dirt":
                            main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, ChunkIce);
                            done.Add("Dirt -> snow bits");
                            break;
                        default:
                            done.Add(system.name + " left as it is");
                            break;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {path}: " + string.Join(", ", done));
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        // Smoke puffs in snow: white and icy, on the snow smoke material (if there is one).
        private static string SnowSmoke(ParticleSystem smoke, ParticleSystemRenderer look, Material smokeMat)
        {
            var main = smoke.main;
            main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, SnowIce);
            if (smokeMat != null && look != null) look.sharedMaterial = smokeMat;
            return " white/icy" + (smokeMat != null ? " on Snow_Jump_Smoke_Mat" : "");
        }

        /// <summary>
        /// Snow_Jump_Smoke_Mat: the ground blast's own smoke material copied (made once), lighter underneath and a touch
        /// brighter like snow; its see-through-ness is kept.
        /// </summary>
        private static Material SmokeMat(StringBuilder report)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SmokeMatPath);
            if (mat == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
                var dust = source != null ? source.transform.Find("Dust Ring") : null;
                var smokeMat = dust != null && dust.TryGetComponent(out ParticleSystemRenderer look) ? look.sharedMaterial : null;
                if (smokeMat == null)
                {
                    report.AppendLine("  no smoke material on " + Source + " Dust Ring (the snow smoke keeps the smoke material)");
                    return null;
                }
                mat = new Material(smokeMat) { name = "Snow_Jump_Smoke_Mat" };
                AssetDatabase.CreateAsset(mat, SmokeMatPath);
            }
            if (mat.HasProperty("_Bottom")) mat.SetFloat("_Bottom", 0.8f);
            if (mat.HasProperty("_Brightness")) mat.SetFloat("_Brightness", 1.1f);
            EditorUtility.SetDirty(mat);
            report.AppendLine($"  {SmokeMatPath}: opacity {(mat.HasProperty("_Opacity") ? mat.GetFloat("_Opacity").ToString("0.##") : "?")} (as the smoke), bottom 0.8, brightness 1.1");
            return mat;
        }

        /// <summary>Snow_Boxer_Hit: the whack pumpkin hit in snow (see the class).</summary>
        private static GameObject BoxerHit(StringBuilder report)
        {
            if (!Copy(BoxerHitSource, BoxerHitPath, report)) return null;
            var root = PrefabUtility.LoadPrefabContents(BoxerHitPath);
            var done = new List<string>();
            try
            {
                foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = system.main;
                    switch (system.name)
                    {
                        case "Flash":
                        case "Seeds":
                        case "Puff":
                            main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, FlashIce);
                            done.Add(system.name + " icy white");
                            break;
                        case "Ring":
                            main.startColor = new ParticleSystem.MinMaxGradient(RingIce);
                            done.Add("Ring icy");
                            break;
                        case "Pulp":
                            main.startColor = new ParticleSystem.MinMaxGradient(SnowWhite, ChunkIce);
                            done.Add("Pulp -> snow bits");
                            break;
                        default:
                            done.Add(system.name + " left as it is");
                            break;
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, BoxerHitPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {BoxerHitPath}: " + string.Join(", ", done));
            return AssetDatabase.LoadAssetAtPath<GameObject>(BoxerHitPath);
        }

        /// <summary>
        /// Gives the boss a Hit Splash Colour (once), at the colour it splashed without one: Hit Settings' Pumpkin Splash.
        /// </summary>
        private static void AddSplashColour(StringBuilder report)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefab);
            if (asset == null || asset.GetComponent<HitSplashColour>() != null) return;
            var settings = HitSettings.Shared;
            var orange = settings != null ? settings.PumpkinSplash : new Color(1f, 0.52f, 0.02f, 1f);
            var root = PrefabUtility.LoadPrefabContents(BossPrefab);
            try
            {
                var own = root.AddComponent<HitSplashColour>();
                var values = new SerializedObject(own);
                values.FindProperty("colour").colorValue = orange;
                values.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, BossPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {BossPrefab}: added Hit Splash Colour at {orange} (Hit Settings' Pumpkin Splash, as before)");
        }

        /// <summary>
        /// Snow_Vomit_Stream / Snow_Vomit_Cloud: its black vomit smoke copied, every particle white/icy on the snow vomit
        /// material (as thick as before). Returns the copy's particles (what Pumpkin Boss Fx holds).
        /// </summary>
        private static ParticleSystem Vomit(string source, string path, StringBuilder report, Material vomitMat)
        {
            if (!Copy(source, path, report)) return null;
            var root = PrefabUtility.LoadPrefabContents(path);
            var done = new List<string>();
            try
            {
                foreach (var system in root.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = system.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(VomitShade, SnowWhite);
                    if (vomitMat != null && system.TryGetComponent(out ParticleSystemRenderer look)) look.sharedMaterial = vomitMat;
                    done.Add((system.transform == root.transform ? "(root)" : system.name) + " white/icy" + (vomitMat != null ? " on Snow_Vomit_Smoke_Mat" : ""));
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            report.AppendLine($"  {path}: " + string.Join(", ", done));
            var copy = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return copy != null ? copy.GetComponent<ParticleSystem>() : null;
        }

        /// <summary>
        /// Snow_Vomit_Smoke_Mat: the vomit's own smoke material (Smoke Puff 3D Dark) copied (made once), lighter underneath
        /// and a touch brighter like snow, as thick as it was.
        /// </summary>
        private static Material VomitMat(StringBuilder report)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(VomitMatPath);
            if (mat == null)
            {
                var dark = AssetDatabase.LoadAssetAtPath<Material>(VomitDarkMatPath);
                if (dark == null)
                {
                    report.AppendLine("  no " + VomitDarkMatPath + " (the vomit keeps its material)");
                    return null;
                }
                mat = new Material(dark) { name = "Snow_Vomit_Smoke_Mat" };
                AssetDatabase.CreateAsset(mat, VomitMatPath);
            }
            if (mat.HasProperty("_Bottom")) mat.SetFloat("_Bottom", 0.8f);
            if (mat.HasProperty("_Brightness")) mat.SetFloat("_Brightness", 1.1f);
            EditorUtility.SetDirty(mat);
            report.AppendLine($"  {VomitMatPath}: opacity {(mat.HasProperty("_Opacity") ? mat.GetFloat("_Opacity").ToString("0.##") : "?")} (as the vomit), bottom 0.8, brightness 1.1");
            return mat;
        }

        private static string PartPath(Transform part, Transform root) =>
            part == root ? "" : AnimationUtility.CalculateTransformPath(part, root);

        private static bool Copy(string source, string path, StringBuilder report)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null || AssetDatabase.CopyAsset(source, path)) return true;
            report.AppendLine("  could not copy " + source + " to " + path);
            return false;
        }

        private static bool Part(GameObject root, string name, out ParticleSystem system, out ParticleSystemRenderer look)
        {
            system = null;
            look = null;
            var t = root.transform.Find(name);
            if (t == null || !t.TryGetComponent(out system)) return false;
            t.TryGetComponent(out look);
            return true;
        }

        private static string Log(string message)
        {
            string s = message.StartsWith(Tag) ? message : $"{Tag} {message}";
            Debug.Log(s);
            return s;
        }
    }
}
