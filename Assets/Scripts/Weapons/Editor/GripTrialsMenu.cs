using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Game.Weapons;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Tools > 429 Game > Weapons > Grip Trials: one weapon at a time, each with its own way back (GPT's second pass, 30 December
    /// 2026: plan/game/429-Grips-Fairy-Pass-2.md; results in 429-Grips-Fairy-Pass-2-for-GPT.md).
    /// - Hand On The Grip: the hand that's seen goes onto the handle (Hand On Handle, Only Seen). The weapon is held as before.
    /// - Bat, pan, wooden sword and shield: A the grip in the fist (the first pass: the weapon sits 8 cm nearer), B the same and the
    ///   hand turns with it, C the old grip and reach and the hand goes to the handle, 0 as it was before both.
    /// - Slim Grip: the skull gun, the tool hammer and the broom with a slimmer stretch for the hand, and the hand on it; the
    ///   Infinity Hammer's handle a little slimmer.
    /// - Steady Hand-Over (third pass, 429-Grips-Pass-3.md): held in two hands, one lets go, and the other holds it just as it was.
    /// - Comes All The Way In (fourth pass, 429-Grips-Pass-4.md): taken from 10 to 40 cm away it goes into the hand, instead of
    ///   hanging out there as a ghost for 1.2 s.
    /// - Compare In Play: the slim hammer or broom next to the one in the game, in the headset, without touching a file.
    /// - Shoots Straight: the Bus and the Elon car turned 15 degrees, so they shoot where the hand points.
    /// The ones still being tried (slim hammer, broom and Infinity Hammer, the straight shots) are off until the headset says yes.
    /// - Metal Chair Held Where You Touch It (fifth pass, 429-Grips-Pass-5.md): like the wooden chair, and the hand that took it
    ///   last has it (Last Hand Holds). On since then, instead of the glove on its post (pass 4): the two don't go together.
    /// One that's on is in the prefab, so it's in every session and every build: the Console
    /// names it when Play starts and when a build starts, and Trials Off puts them all back.
    /// It writes only its own lines into the prefab files, so switched back they're the same files again. Not in Play mode.
    /// </summary>
    public static class GripTrialsMenu
    {
        private const string Tag = "[Grip Trials]", Root = "Tools/429 Game/Weapons/Grip Trials/", Folder = "Assets/Prefabs/Weapon/";
        private const string Hand = Root + "Hand On The Grip/", Slim = Root + "Slim Grip/", Straight = Root + "Shoots Straight/", Steady = Root + "Steady Hand-Over/";
        // The numbers of its Hand On Handle, its Steady Hand Over and its Last Hand Holds in every prefab they go into.
        private const string Own = "4290301220260002", OwnSteady = "4290301220260003", OwnLast = "4290301220260004";

        private class Spec
        {
            public string name, path;
            public Vector3 handle, thumb;
            public bool across;
            // (Less than a full fist: the handles are thick for this hand, and the fingers have to come out in front of them.)
            public float closed = 0.7f;
            // The bone the handle is on (its number in the prefab), or none.
            public string on = "0";
            // How near the handle has to be for the glove to go to it (m).
            public float reach = 0.25f;
            // Handed over: how far from the middle of the handle the fist may sit (0: Hand On Handle's own).
            public float slide;
        }

        private static readonly Spec Bow = new() { name = "Magic Bow", path = Folder + "Magic_Bow.prefab", handle = new(0f, -0.06f, 0f), thumb = Vector3.up };
        private static readonly Spec Mallet = new() { name = "Whack Mallet", path = "Assets/Prefabs/Bonus/Whack/Whack_Hammer.prefab", handle = new(0f, 0f, 0.0056f), thumb = Vector3.back };
        private static readonly Spec Gun = new() { name = "Skull Gun", path = Folder + "Boong_Gun.prefab", handle = new(0f, -0.00019f, -0.00052f), thumb = new(0f, 0.943f, 0.333f), on = "5812936254270745633", closed = 0.5f };
        // (Slim: up the column by 2 cm, clear of the foot, and into the middle of it. There's room under the jaw then.)
        private static readonly Spec GunSlim = new() { name = "Skull Gun", path = Folder + "Boong_Gun.prefab", handle = new(0f, -0.000048f, -0.000321f), thumb = new(0f, 0.943f, 0.333f), on = "5812936254270745633" };
        private static readonly Spec Tool = new() { name = "Tool Hammer", path = Folder + "Hammer_Tool.prefab", handle = new(0f, 0f, 0.0056f), thumb = Vector3.back };
        private static readonly Spec Broom = new() { name = "Broom", path = Folder + "Hammer_Broom.prefab", handle = new(-0.001f, 0.8702f, 0.0278f), thumb = new(-0.0232f, -0.9949f, -0.0978f) };
        // (Held by the left post of its back. Taken from just out of reach, that post hangs up to 20 cm from the hand: then the glove
        // stays with the hand. It only goes to a post that's right there.)
        private static readonly Spec Chair = new() { name = "Metal Chair", path = "Assets/Prefabs/BedRoom/Bedroom_Work_Table_Chair_Metal.prefab", handle = new(-0.154f, 0.536f, 0.214f), thumb = Vector3.down, reach = 0.08f };
        private static readonly Spec Bat = new() { name = "Bat", path = Folder + "Weapon_Baseball_Bat.prefab", handle = new(0f, 0.12f, 0f), thumb = Vector3.up, slide = 0.08f };
        private static readonly Spec Pan = new() { name = "Frying Pan", path = Folder + "Weapon_Frying_Pan.prefab", handle = new(0f, 0.12f, 0f), thumb = Vector3.up, slide = 0.06f };
        private static readonly Spec Sword = new() { name = "Wooden Sword", path = Folder + "Weapon_Wooden_Sword.prefab", handle = new(0f, 0.096f, 0f), thumb = Vector3.down };
        private static readonly Spec Shield = new() { name = "Wooden Shield", path = Folder + "Weapon_Wooden_Shield.prefab", handle = new(0.0755f, -0.008f, 0f), thumb = Vector3.back, across = true };

        // Where their Attach is: in the fist (the first pass), and before it.
        private static readonly Dictionary<Spec, (string fist, string old)> Attach = new()
        {
            [Bat] = ("{x: 0.0017431153, y: 0.12068405, z: 0.07953297}", "{x: 0, y: 0.12, z: 0}"),
            [Pan] = ("{x: 0.078450106, y: 0.10723732, z: 0.0034197452}", "{x: 0, y: 0.12, z: 0}"),
            [Sword] = ("{x: -0.0000000017484556, y: 0.092984445, z: 0.08039017}", "{x: 0, y: 0.0866592, z: 0.0010870136}"),
            [Shield] = ("{x: 0.0007654205, y: -0.02, z: -0.000000009179115}", "{x: 0.07776543, y: 0, z: 0}"),
        };

        // ---- the ones waiting for the headset

        private static readonly (string name, Func<bool> on, Func<string> off)[] Open =
        {
            ("Tool Hammer slim", () => IsSlim("Tool Hammer"), () => SlimGrip("Tool Hammer", false)),
            ("Broom slim", () => IsSlim("Broom"), () => SlimGrip("Broom", false)),
            ("Infinity Hammer slim", () => IsSlim("Infinity Hammer"), () => SlimGrip("Infinity Hammer", false)),
            ("Bat's glove further up", IsBatFurther, () => BatFurther(false)),
            ("Metal Chair hand", () => Has(Chair), () => HandOn("Metal Chair", false)),
            ("Bus shoots straight", () => IsStraight("Bus"), () => ShootsStraight("Bus", false)),
            ("Elon Car shoots straight", () => IsStraight("Elon Car"), () => ShootsStraight("Elon Car", false)),
        };

        /// <summary>The trials that are on now, or "none".</summary>
        public static string TrialsOn()
        {
            var on = Open.Where(o => o.on()).Select(o => o.name).ToList();
            return on.Count == 0 ? "none" : string.Join(", ", on);
        }

        [MenuItem(Root + "Which Trials Are On")] private static void Which() => Debug.Log($"{Tag} Trials on: {TrialsOn()}.");

        [MenuItem(Root + "Trials Off (For A Release)")] private static void AllOff() => Debug.Log(TrialsOff());

        /// <summary>Every trial back off: the files as they were.</summary>
        public static string TrialsOff()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            string was = TrialsOn();
            foreach (var o in Open) if (o.on()) o.off();
            return $"{Tag} Trials off. They were: {was}.";
        }

        [InitializeOnLoadMethod]
        private static void SayWhenPlaying() => EditorApplication.playModeStateChanged += change =>
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            string on = TrialsOn();
            if (on != "none") Debug.Log($"{Tag} This session plays with: {on}.");
        };

        private class BuildCheck : IPreprocessBuildWithReport
        {
            public int callbackOrder => 0;

            public void OnPreprocessBuild(BuildReport report)
            {
                string on = TrialsOn();
                if (on != "none") Debug.LogWarning($"{Tag} This build has trials in it: {on}. For a release: {Root}Trials Off, then build again.");
            }
        }

        // ---- the hand that's seen, on the handle

        [MenuItem(Hand + "Magic Bow")] private static void BowOn() => Toggle(Bow);
        [MenuItem(Hand + "Magic Bow", true)] private static bool BowCan() => Can(Hand + "Magic Bow", Has(Bow));
        [MenuItem(Hand + "Whack Mallet")] private static void MalletOn() => Toggle(Mallet);
        [MenuItem(Hand + "Whack Mallet", true)] private static bool MalletCan() => Can(Hand + "Whack Mallet", Has(Mallet));
        [MenuItem(Hand + "Skull Gun")] private static void GunOn() => Toggle(IsSlim("Skull Gun") ? GunSlim : Gun);
        [MenuItem(Hand + "Skull Gun", true)] private static bool GunCan() => Can(Hand + "Skull Gun", Has(Gun));

        [MenuItem(Hand + "Metal Chair")] private static void ChairOn() => Toggle(Chair);
        // (Only while it's held by its post.)
        [MenuItem(Hand + "Metal Chair", true)] private static bool ChairCan() => Can(Hand + "Metal Chair", Has(Chair)) && !IsChairWhereTouched();

        [MenuItem(Hand + "Infinity Hammer")] private static void RangeOn() => Debug.Log(HandOn("Infinity Hammer", !OnHammer()));
        [MenuItem(Hand + "Infinity Hammer", true)] private static bool RangeOnCan() => Can(Hand + "Infinity Hammer", OnHammer());

        private static void Toggle(Spec s) => Debug.Log(HandOn(s, !Has(s)));

        // ---- bat, pan, wooden sword and shield

        [MenuItem(Root + "Bat/0 As It Was")] private static void Bat0() => Pick(Bat, '0');
        [MenuItem(Root + "Bat/A Grip In The Fist")] private static void BatA() => Pick(Bat, 'A');
        [MenuItem(Root + "Bat/B The Same, The Hand Turns")] private static void BatB() => Pick(Bat, 'B');
        [MenuItem(Root + "Bat/C Old Reach, Hand On The Handle")] private static void BatC() => Pick(Bat, 'C');
        [MenuItem(Root + "Frying Pan/0 As It Was")] private static void Pan0() => Pick(Pan, '0');
        [MenuItem(Root + "Frying Pan/A Grip In The Fist")] private static void PanA() => Pick(Pan, 'A');
        [MenuItem(Root + "Frying Pan/B The Same, The Hand Turns")] private static void PanB() => Pick(Pan, 'B');
        [MenuItem(Root + "Frying Pan/C Old Reach, Hand On The Handle")] private static void PanC() => Pick(Pan, 'C');
        [MenuItem(Root + "Wooden Sword/0 As It Was")] private static void Sword0() => Pick(Sword, '0');
        [MenuItem(Root + "Wooden Sword/A Grip In The Fist")] private static void SwordA() => Pick(Sword, 'A');
        [MenuItem(Root + "Wooden Sword/B The Same, The Hand Turns")] private static void SwordB() => Pick(Sword, 'B');
        [MenuItem(Root + "Wooden Sword/C Old Reach, Hand On The Handle")] private static void SwordC() => Pick(Sword, 'C');
        [MenuItem(Root + "Wooden Shield/0 As It Was")] private static void Shield0() => Pick(Shield, '0');
        [MenuItem(Root + "Wooden Shield/A Grip In The Fist")] private static void ShieldA() => Pick(Shield, 'A');
        [MenuItem(Root + "Wooden Shield/B The Same, The Hand Turns")] private static void ShieldB() => Pick(Shield, 'B');
        [MenuItem(Root + "Wooden Shield/C Old Reach, Hand On The Handle")] private static void ShieldC() => Pick(Shield, 'C');

        private static void Pick(Spec s, char way)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning(Tag + " Not in Play mode."); return; }
            Debug.Log(Set(s.name, way));
        }

        /// <summary>Bat, Frying Pan, Wooden Sword or Wooden Shield: way 0, A, B or C (see above). Returns the report.</summary>
        public static string Set(string name, char way)
        {
            var s = Attach.Keys.First(x => x.name == name);
            var (fist, old) = Attach[s];
            bool near = way is 'A' or 'B';
            var parts = ThemeWeaponPaintMenu.Split(s.path, out string raw);
            int grab = parts.FindIndex(p => p.Contains("\n  m_SnapToColliderVolume: "));
            string attach = Regex.Match(parts[grab], @"m_AttachTransform: \{fileID: (-?\d+)\}").Groups[1].Value;
            int at = Find(parts, attach);
            string was = Regex.Match(parts[at], @"m_LocalPosition: (\{[^}]*\})").Groups[1].Value;
            if (was != fist && was != old) return $"{Tag} {name}: nothing changed, its Attach is somewhere else: {was}.";
            parts[at] = parts[at].Replace("m_LocalPosition: " + was, "m_LocalPosition: " + (near ? fist : old));
            // (Snap To Collider would turn it when the second hand takes hold: off with every hand that turns.)
            parts[grab] = Regex.Replace(parts[grab], @"m_SnapToColliderVolume: \d", "m_SnapToColliderVolume: " + (way == '0' ? 1 : 0));
            Put(parts, s, way is 'B' or 'C');
            ThemeWeaponPaintMenu.Write(s.path, raw, parts, null);
            return $"{Tag} {name}: {way}.";
        }

        /// <summary>Which way it's on now: 0, A, B or C.</summary>
        public static char Way(string name)
        {
            var s = Attach.Keys.First(x => x.name == name);
            var text = File.ReadAllText(s.path);
            bool near = text.Contains("m_LocalPosition: " + Attach[s].fist), hand = Has(s);
            return near ? hand ? 'B' : 'A' : hand ? 'C' : '0';
        }

        // ---- from one hand to the other

        private const string Legendary = "Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab";

        private static readonly Dictionary<string, string> Steadied = new()
        {
            ["Legendary Sword"] = Legendary, ["Frying Pan"] = Pan.path, ["Wooden Shield"] = Shield.path,
            // (Fourth pass.)
            ["Bat"] = Bat.path, ["Wooden Sword"] = Sword.path, ["Pillow"] = Folder + "Hammer_Pillow.prefab", ["Candy Cane"] = Folder + "Weapon_Candy_Cane.prefab",
        };

        [MenuItem(Steady + "Legendary Sword")] private static void SwordSteady() => Debug.Log(SteadyHand("Legendary Sword", !IsSteady("Legendary Sword")));
        [MenuItem(Steady + "Legendary Sword", true)] private static bool SwordSteadyCan() => Can(Steady + "Legendary Sword", IsSteady("Legendary Sword"));
        [MenuItem(Steady + "Frying Pan")] private static void PanSteady() => Debug.Log(SteadyHand("Frying Pan", !IsSteady("Frying Pan")));
        [MenuItem(Steady + "Frying Pan", true)] private static bool PanSteadyCan() => Can(Steady + "Frying Pan", IsSteady("Frying Pan"));
        [MenuItem(Steady + "Wooden Shield")] private static void ShieldSteady() => Debug.Log(SteadyHand("Wooden Shield", !IsSteady("Wooden Shield")));
        [MenuItem(Steady + "Wooden Shield", true)] private static bool ShieldSteadyCan() => Can(Steady + "Wooden Shield", IsSteady("Wooden Shield"));
        [MenuItem(Steady + "Bat")] private static void BatSteady() => Debug.Log(SteadyHand("Bat", !IsSteady("Bat")));
        [MenuItem(Steady + "Bat", true)] private static bool BatSteadyCan() => Can(Steady + "Bat", IsSteady("Bat"));
        [MenuItem(Steady + "Wooden Sword")] private static void WoodSteady() => Debug.Log(SteadyHand("Wooden Sword", !IsSteady("Wooden Sword")));
        [MenuItem(Steady + "Wooden Sword", true)] private static bool WoodSteadyCan() => Can(Steady + "Wooden Sword", IsSteady("Wooden Sword"));
        [MenuItem(Steady + "Pillow")] private static void PillowSteady() => Debug.Log(SteadyHand("Pillow", !IsSteady("Pillow")));
        [MenuItem(Steady + "Pillow", true)] private static bool PillowSteadyCan() => Can(Steady + "Pillow", IsSteady("Pillow"));
        [MenuItem(Steady + "Candy Cane")] private static void CaneSteady() => Debug.Log(SteadyHand("Candy Cane", !IsSteady("Candy Cane")));
        [MenuItem(Steady + "Candy Cane", true)] private static bool CaneSteadyCan() => Can(Steady + "Candy Cane", IsSteady("Candy Cane"));

        private static bool IsSteady(string name) => File.ReadAllText(Steadied[name]).Contains("\n--- !u!114 &" + OwnSteady);

        /// <summary>One of the names above: two hands on it and one lets go, it stays where it is; or as before.</summary>
        public static string SteadyHand(string name, bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            string path = Steadied[name];
            if (on == IsSteady(name)) return $"{Tag} {name}: it's so already.";
            var parts = ThemeWeaponPaintMenu.Split(path, out string raw);
            // The part it goes behind: the pan and the shield have their own XR Grab Interactable, the legendary sword is a variant
            // (its added parts are a list), and there it's the Hand On Handle.
            int next = parts.FindIndex(p => p.Contains(path == Legendary ? "Assembly-CSharp::Game.Weapons.HandOnHandle" : "\n  m_SnapToColliderVolume: "));
            string id = ThemeWeaponPaintMenu.Id(parts[next]), owner = Regex.Match(parts[next], @"m_GameObject: \{fileID: (-?\d+)\}").Groups[1].Value;
            string end = parts[next].Contains("\r\n") ? "\r\n" : "\n";
            var line = path == Legendary
                ? new Regex(@"    - targetCorrespondingSourceObject: \{[^}]*\}\r?\n      insertIndex: -1\r?\n      addedObject: \{fileID: " + id + @"\}\r?\n")
                : new Regex(@"  - component: \{fileID: " + id + @"\}\r?\n");
            int list = parts.FindIndex(p => line.IsMatch(p));
            if (list < 0) throw new InvalidOperationException($"{path}: its parts aren't where they were.");
            string mine = line.Match(parts[list]).Value.Replace(id, OwnSteady);
            if (!on)
            {
                parts[list] = parts[list].Replace(mine, "");
                parts.RemoveAt(Find(parts, OwnSteady));
            }
            else
            {
                parts[list] = line.Replace(parts[list], m => m.Value + mine, 1);
                string script = AssetDatabase.AssetPathToGUID("Assets/Scripts/Weapons/SteadyHandOver.cs");
                parts.Insert(next + 1, string.Concat(new[]
                {
                    "--- !u!114 &" + OwnSteady, "MonoBehaviour:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}", "  m_PrefabInstance: {fileID: 0}",
                    "  m_PrefabAsset: {fileID: 0}", "  m_GameObject: {fileID: " + owner + "}", "  m_Enabled: 1", "  m_EditorHideFlags: 0",
                    "  m_Script: {fileID: 11500000, guid: " + script + ", type: 3}", "  m_Name: ", "  m_EditorClassIdentifier: Assembly-CSharp::Game.Weapons.SteadyHandOver",
                }.Select(l => l + end)));
            }
            ThemeWeaponPaintMenu.Write(path, raw, parts, null);
            return $"{Tag} {name}: steady hand-over {(on ? "on" : "off")}.";
        }

        // ---- the metal chair, held where it's touched (fifth pass, 429-Grips-Pass-5.md)

        private const string Touched = Root + "Metal Chair Held Where You Touch It";

        [MenuItem(Touched)] private static void ChairTouched() => Debug.Log(ChairWhereTouched(!IsChairWhereTouched()));
        [MenuItem(Touched, true)] private static bool ChairTouchedCan() => Can(Touched, IsChairWhereTouched());

        public static bool IsChairWhereTouched() => File.ReadAllText(Chair.path).Contains("\n--- !u!114 &" + OwnLast);

        /// <summary>On: held where the hand touches it, and the last hand has it. Off: held by its post, as in the fourth pass (without its glove: Hand On The Grip).</summary>
        public static string ChairWhereTouched(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            if (on == IsChairWhereTouched()) return $"{Tag} Metal Chair: it's so already.";
            var parts = ThemeWeaponPaintMenu.Split(Chair.path, out string raw);
            // (Its glove needs a post that's always in the same hand's place.)
            Put(parts, Chair, false);
            int grab = parts.FindIndex(p => p.Contains("\n  m_SnapToColliderVolume: "));
            string id = ThemeWeaponPaintMenu.Id(parts[grab]), owner = Regex.Match(parts[grab], @"m_GameObject: \{fileID: (-?\d+)\}").Groups[1].Value;
            string end = parts[grab].Contains("\r\n") ? "\r\n" : "\n", line = "  - component: {fileID: " + id + "}" + end, mine = "  - component: {fileID: " + OwnLast + "}" + end;
            parts[grab] = Regex.Replace(parts[grab], @"m_UseDynamicAttach: \d", "m_UseDynamicAttach: " + (on ? 1 : 0));
            int thing = Find(parts, owner);
            if (!parts[thing].Contains(line)) throw new InvalidOperationException($"{Chair.path}: its parts aren't where they were.");
            if (!on)
            {
                parts[thing] = parts[thing].Replace(mine, "");
                parts.RemoveAt(Find(parts, OwnLast));
            }
            else
            {
                parts[thing] = parts[thing].Replace(line, line + mine);
                string script = AssetDatabase.AssetPathToGUID("Assets/Scripts/Weapons/LastHandHolds.cs");
                parts.Insert(grab + 1, string.Concat(new[]
                {
                    "--- !u!114 &" + OwnLast, "MonoBehaviour:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}", "  m_PrefabInstance: {fileID: 0}",
                    "  m_PrefabAsset: {fileID: 0}", "  m_GameObject: {fileID: " + owner + "}", "  m_Enabled: 1", "  m_EditorHideFlags: 0",
                    "  m_Script: {fileID: 11500000, guid: " + script + ", type: 3}", "  m_Name: ", "  m_EditorClassIdentifier: Assembly-CSharp::Game.Weapons.LastHandHolds",
                }.Select(l => l + end)));
            }
            ThemeWeaponPaintMenu.Write(Chair.path, raw, parts, null);
            return $"{Tag} Metal Chair: {(on ? "held where you touch it, the last hand has it" : "held by its post, as in the fourth pass")}.";
        }

        // ---- the bat handed over, taken high up its handle (fifth pass): the glove that's seen goes there too

        private const string Further = Root + "Bat's Glove Goes Further Up The Handle";
        private const string FurtherLine = "\n  slideMore: 0.1";

        [MenuItem(Further)] private static void BatUp() => Debug.Log(BatFurther(!IsBatFurther()));
        [MenuItem(Further, true)] private static bool BatUpCan() => Can(Further, IsBatFurther());

        public static bool IsBatFurther() => File.ReadAllText(Bat.path).Contains(FurtherLine);

        /// <summary>On: handed over, the bat's glove may sit up to 18 cm above the middle of the handle (it's 8). Only what's seen: the bat stays.</summary>
        public static string BatFurther(bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            if (on == IsBatFurther()) return $"{Tag} Bat's glove: it's so already.";
            var parts = ThemeWeaponPaintMenu.Split(Bat.path, out string raw);
            int at = Find(parts, Own);
            if (at < 0) return $"{Tag} The bat has no hand on its handle (Bat > C first).";
            // (Unity writes the empty field itself after a save.)
            parts[at] = Regex.Replace(parts[at], @"\r?\n  slideMore: [^\r\n]*", "");
            if (on) parts[at] = Regex.Replace(parts[at], @"(\r?)(\n  slide: [^\r\n]*)", "$1$2$1" + FurtherLine);
            ThemeWeaponPaintMenu.Write(Bat.path, raw, parts, null);
            return $"{Tag} Bat's glove: {(on ? "it follows the hand up to 18 cm above the middle of the handle" : "8 cm up or down the handle, as before")}.";
        }

        // ---- taken from just out of reach (fourth pass, 429-Grips-Pass-4.md)

        private const string In = Root + "Comes All The Way In/";

        // Its file, and for a variant the XR Grab Interactable of the thing it's a variant of. Each was looked at on its own: the
        // ones that stay as they were are in 429-Grips-Pass-4-for-GPT.md, with why.
        private static readonly Dictionary<string, (string path, string of)> Near = new()
        {
            ["Magic Bow"] = ("Assets/Prefabs/Weapon/Magic_Bow.prefab", null),
            ["Legendary Shield"] = ("Assets/Prefabs/Items/Pie_Knight_Shield_Legendary.prefab", "{fileID: 4242460633516188402, guid: 8291f26abc51cbe48a8d0381d84ba6d8,"),
            ["Legendary Sword"] = ("Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab", "{fileID: 2890917255737552713, guid: ef8365187c46a5f4a89ca65f4ce66f18,"),
            ["Metal Chair"] = ("Assets/Prefabs/BedRoom/Bedroom_Work_Table_Chair_Metal.prefab", null),
            ["Metal Stool"] = ("Assets/Prefabs/BedRoom/Bedroom_Bed_Stool_Metal.prefab", null),
            ["Metal Candy Basket"] = ("Assets/Prefabs/BedRoom/Bedroom_Candy_Basket_Metal.prefab", null),
            ["Metal Shelf Piece"] = ("Assets/Prefabs/BedRoom/Bedroom_Shelf_03_Metal.prefab", null),
            ["Metal Table Piece"] = ("Assets/Prefabs/BedRoom/Livingroom_Table_2_Metal.prefab", null),
            ["Bowling Ball"] = ("Assets/Prefabs/Bowling/Bowling_Ball.prefab", null),
            ["Snowball Bowling Ball"] = ("Assets/Prefabs/Bowling/Snowball_Bowling_Ball.prefab", null),
            ["Pumpkin Bag"] = ("Assets/Prefabs/Items/Breakable/pumpkin_bag.prefab", null),
            ["Bag Pumpkin"] = ("Assets/Prefabs/Items/Breakable/pumpkin_Z.prefab", null),
            ["Small Pumpkin 00"] = ("Assets/Prefabs/Items/Breakable/Pumpkin_00.prefab", null),
            ["Laughing Pumpkin 8"] = ("Assets/Prefabs/Items/Breakable/Pumpkin_8.prefab", null),
            ["Laughing Pumpkin 9"] = ("Assets/Prefabs/Items/Breakable/Pumpkin_9.prefab", null),
            ["Laughing Pumpkin 10"] = ("Assets/Prefabs/Items/Breakable/Pumpkin_10.prefab", null),
            ["Candle"] = ("Assets/Prefabs/Light/Candle_Land.prefab", null),
            ["Candle 2"] = ("Assets/Prefabs/Light/Candle_Land_2.prefab", null),
            ["Lair Candle"] = ("Assets/Prefabs/Lair/Lair_Candle_Green.prefab", null),
            ["Lair Hanging Candle"] = ("Assets/Prefabs/Lair/Lair_Candle_Hang_Green.prefab", null),
            ["Bat Candle Holder"] = ("Assets/Prefabs/Light/Bat_Candle_Holder.prefab", null),
        };

        [MenuItem(In + "Magic Bow")] private static void In0() => Debug.Log(ComesIn("Magic Bow", !IsIn("Magic Bow")));
        [MenuItem(In + "Magic Bow", true)] private static bool In0Can() => Can(In + "Magic Bow", IsIn("Magic Bow"));
        [MenuItem(In + "Legendary Shield")] private static void In1() => Debug.Log(ComesIn("Legendary Shield", !IsIn("Legendary Shield")));
        [MenuItem(In + "Legendary Shield", true)] private static bool In1Can() => Can(In + "Legendary Shield", IsIn("Legendary Shield"));
        [MenuItem(In + "Legendary Sword")] private static void In2() => Debug.Log(ComesIn("Legendary Sword", !IsIn("Legendary Sword")));
        [MenuItem(In + "Legendary Sword", true)] private static bool In2Can() => Can(In + "Legendary Sword", IsIn("Legendary Sword"));
        [MenuItem(In + "Metal Chair")] private static void In3() => Debug.Log(ComesIn("Metal Chair", !IsIn("Metal Chair")));
        [MenuItem(In + "Metal Chair", true)] private static bool In3Can() => Can(In + "Metal Chair", IsIn("Metal Chair"));
        [MenuItem(In + "Metal Stool")] private static void In4() => Debug.Log(ComesIn("Metal Stool", !IsIn("Metal Stool")));
        [MenuItem(In + "Metal Stool", true)] private static bool In4Can() => Can(In + "Metal Stool", IsIn("Metal Stool"));
        [MenuItem(In + "Metal Candy Basket")] private static void In5() => Debug.Log(ComesIn("Metal Candy Basket", !IsIn("Metal Candy Basket")));
        [MenuItem(In + "Metal Candy Basket", true)] private static bool In5Can() => Can(In + "Metal Candy Basket", IsIn("Metal Candy Basket"));
        [MenuItem(In + "Metal Shelf Piece")] private static void In6() => Debug.Log(ComesIn("Metal Shelf Piece", !IsIn("Metal Shelf Piece")));
        [MenuItem(In + "Metal Shelf Piece", true)] private static bool In6Can() => Can(In + "Metal Shelf Piece", IsIn("Metal Shelf Piece"));
        [MenuItem(In + "Metal Table Piece")] private static void In7() => Debug.Log(ComesIn("Metal Table Piece", !IsIn("Metal Table Piece")));
        [MenuItem(In + "Metal Table Piece", true)] private static bool In7Can() => Can(In + "Metal Table Piece", IsIn("Metal Table Piece"));
        [MenuItem(In + "Bowling Ball")] private static void In9() => Debug.Log(ComesIn("Bowling Ball", !IsIn("Bowling Ball")));
        [MenuItem(In + "Bowling Ball", true)] private static bool In9Can() => Can(In + "Bowling Ball", IsIn("Bowling Ball"));
        [MenuItem(In + "Snowball Bowling Ball")] private static void In10() => Debug.Log(ComesIn("Snowball Bowling Ball", !IsIn("Snowball Bowling Ball")));
        [MenuItem(In + "Snowball Bowling Ball", true)] private static bool In10Can() => Can(In + "Snowball Bowling Ball", IsIn("Snowball Bowling Ball"));
        [MenuItem(In + "Pumpkin Bag")] private static void In11() => Debug.Log(ComesIn("Pumpkin Bag", !IsIn("Pumpkin Bag")));
        [MenuItem(In + "Pumpkin Bag", true)] private static bool In11Can() => Can(In + "Pumpkin Bag", IsIn("Pumpkin Bag"));
        [MenuItem(In + "Bag Pumpkin")] private static void In12() => Debug.Log(ComesIn("Bag Pumpkin", !IsIn("Bag Pumpkin")));
        [MenuItem(In + "Bag Pumpkin", true)] private static bool In12Can() => Can(In + "Bag Pumpkin", IsIn("Bag Pumpkin"));
        [MenuItem(In + "Small Pumpkin 00")] private static void In13() => Debug.Log(ComesIn("Small Pumpkin 00", !IsIn("Small Pumpkin 00")));
        [MenuItem(In + "Small Pumpkin 00", true)] private static bool In13Can() => Can(In + "Small Pumpkin 00", IsIn("Small Pumpkin 00"));
        [MenuItem(In + "Laughing Pumpkin 8")] private static void In14() => Debug.Log(ComesIn("Laughing Pumpkin 8", !IsIn("Laughing Pumpkin 8")));
        [MenuItem(In + "Laughing Pumpkin 8", true)] private static bool In14Can() => Can(In + "Laughing Pumpkin 8", IsIn("Laughing Pumpkin 8"));
        [MenuItem(In + "Laughing Pumpkin 9")] private static void In15() => Debug.Log(ComesIn("Laughing Pumpkin 9", !IsIn("Laughing Pumpkin 9")));
        [MenuItem(In + "Laughing Pumpkin 9", true)] private static bool In15Can() => Can(In + "Laughing Pumpkin 9", IsIn("Laughing Pumpkin 9"));
        [MenuItem(In + "Laughing Pumpkin 10")] private static void In16() => Debug.Log(ComesIn("Laughing Pumpkin 10", !IsIn("Laughing Pumpkin 10")));
        [MenuItem(In + "Laughing Pumpkin 10", true)] private static bool In16Can() => Can(In + "Laughing Pumpkin 10", IsIn("Laughing Pumpkin 10"));
        [MenuItem(In + "Candle")] private static void In18() => Debug.Log(ComesIn("Candle", !IsIn("Candle")));
        [MenuItem(In + "Candle", true)] private static bool In18Can() => Can(In + "Candle", IsIn("Candle"));
        [MenuItem(In + "Candle 2")] private static void In19() => Debug.Log(ComesIn("Candle 2", !IsIn("Candle 2")));
        [MenuItem(In + "Candle 2", true)] private static bool In19Can() => Can(In + "Candle 2", IsIn("Candle 2"));
        [MenuItem(In + "Lair Candle")] private static void In20() => Debug.Log(ComesIn("Lair Candle", !IsIn("Lair Candle")));
        [MenuItem(In + "Lair Candle", true)] private static bool In20Can() => Can(In + "Lair Candle", IsIn("Lair Candle"));
        [MenuItem(In + "Lair Hanging Candle")] private static void In21() => Debug.Log(ComesIn("Lair Hanging Candle", !IsIn("Lair Hanging Candle")));
        [MenuItem(In + "Lair Hanging Candle", true)] private static bool In21Can() => Can(In + "Lair Hanging Candle", IsIn("Lair Hanging Candle"));
        [MenuItem(In + "Bat Candle Holder")] private static void In22() => Debug.Log(ComesIn("Bat Candle Holder", !IsIn("Bat Candle Holder")));
        [MenuItem(In + "Bat Candle Holder", true)] private static bool In22Can() => Can(In + "Bat Candle Holder", IsIn("Bat Candle Holder"));

        /// <summary>The names of the things with this switch.</summary>
        public static IEnumerable<string> ComeIn => Near.Keys;

        public static bool IsIn(string name) => Near[name].of == null
            ? Regex.IsMatch(File.ReadAllText(Near[name].path), @"\n  m_FarAttachMode: 1\r?\n")
            : File.ReadAllText(Near[name].path).Contains("      propertyPath: m_FarAttachMode");

        /// <summary>One of them, taken from 10 to 40 cm away: it comes into the hand like the other weapons, or hangs there as before.</summary>
        public static string ComesIn(string name, bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            if (on == IsIn(name)) return $"{Tag} {name}: it's so already.";
            var (path, of) = Near[name];
            var parts = ThemeWeaponPaintMenu.Split(path, out string raw);
            if (of == null)
            {
                string was = "\n  m_FarAttachMode: " + (on ? 0 : 1), now = "\n  m_FarAttachMode: " + (on ? 1 : 0);
                var its = Enumerable.Range(0, parts.Count).Where(i => parts[i].Contains(was)).ToList();
                if (its.Count != 1) throw new InvalidOperationException($"{path}: {its.Count} things to hold in it, not one.");
                parts[its[0]] = parts[its[0]].Replace(was, now);
            }
            else
            {
                string guid = Regex.Match(of, @"guid: (\w+)").Groups[1].Value;
                int at = parts.FindIndex(p => p.Contains("\n    m_RemovedComponents:") && p.Contains(guid));
                string end = parts[at].Contains("\r\n") ? "\r\n" : "\n";
                string mine = string.Concat(new[] { "    - target: " + of, "        type: 3}", "      propertyPath: m_FarAttachMode", "      value: 1", "      objectReference: {fileID: 0}" }.Select(l => l + end));
                parts[at] = parts[at].Replace(mine, "");
                if (on) parts[at] = parts[at].Replace("    m_RemovedComponents:", mine + "    m_RemovedComponents:");
            }
            ThemeWeaponPaintMenu.Write(path, raw, parts, null);
            return $"{Tag} {name}: {(on ? "comes all the way in" : "as before")}.";
        }

        // ---- slimmer grips

        private const string Models = "Assets/Models/Weapons/New_Paint/";

        [MenuItem(Slim + "Skull Gun")] private static void GunSlimmer() => Debug.Log(SlimGrip("Skull Gun", !IsSlim("Skull Gun")));
        [MenuItem(Slim + "Skull Gun", true)] private static bool GunSlimCan() => Can(Slim + "Skull Gun", IsSlim("Skull Gun"));
        [MenuItem(Slim + "Tool Hammer")] private static void ToolSlim() => Debug.Log(SlimGrip("Tool Hammer", !IsSlim("Tool Hammer")));
        [MenuItem(Slim + "Tool Hammer", true)] private static bool ToolCan() => Can(Slim + "Tool Hammer", IsSlim("Tool Hammer"));
        [MenuItem(Slim + "Broom")] private static void BroomSlim() => Debug.Log(SlimGrip("Broom", !IsSlim("Broom")));
        [MenuItem(Slim + "Broom", true)] private static bool BroomCan() => Can(Slim + "Broom", IsSlim("Broom"));
        [MenuItem(Slim + "Infinity Hammer")] private static void RangeSlim() => Debug.Log(SlimGrip("Infinity Hammer", !IsSlim("Infinity Hammer")));
        [MenuItem(Slim + "Infinity Hammer", true)] private static bool RangeCan() => Can(Slim + "Infinity Hammer", IsSlim("Infinity Hammer"));

        // One of them: the model it wears, the prefabs that wear it, where the hand goes, and how slim it is along the handle (metres
        // from the hand, 0 as thick as ever to 1 the slim grip), with slopes that suit what's there.
        private class Slimmed
        {
            public string model;
            public string[] wears;
            public Vector3 handle, thumb;
            public Spec hand, plainHand;
            public (float at, float slim)[] steps;
            public float radius = 0.0225f;
        }

        private static readonly Dictionary<string, Slimmed> Slims = new()
        {
            // Foot to jaw: the whole column that's free.
            ["Skull Gun"] = new() { model = Models + "Skull_Gun.asset", wears = new[] { Gun.path }, handle = GunSlim.handle, thumb = GunSlim.thumb, hand = GunSlim, plainHand = Gun, radius = 0.023f,
                steps = new[] { (-0.032f, 0f), (-0.014f, 1f), (0.042f, 1f), (0.058f, 0.65f), (0.074f, 0f) } },
            // Inside the green wrap, that's from 125 mm below the hand to 88 mm above it.
            ["Tool Hammer"] = new() { model = Models + "Tool_Hammer.asset", wears = new[] { Tool.path }, handle = Tool.handle, thumb = Tool.thumb, hand = Tool,
                steps = new[] { (-0.098f, 0f), (-0.066f, 0.75f), (-0.046f, 1f), (0.044f, 1f), (0.058f, 0.75f), (0.083f, 0f) } },
            // Up to the gold band on one side, a long way into the shaft on the other.
            ["Broom"] = new() { model = Models + "Broom.asset", wears = new[] { Broom.path }, handle = Broom.handle, thumb = Broom.thumb, hand = Broom,
                steps = new[] { (-0.1f, 0f), (-0.068f, 0.75f), (-0.046f, 1f), (0.046f, 1f), (0.12f, 0.7f), (0.225f, 0f) } },
            // (Its hand is its own switch, above.)
            ["Infinity Hammer"] = new() { model = Models + "Range_Hammer.asset", wears = new[] { "Assets/Prefabs/Bonus/Slime_Field/Range_Hammer.prefab" }, handle = Vector3.zero, thumb = new Vector3(0f, 1f, 1f).normalized,
                steps = new[] { (-0.066f, 0f), (-0.046f, 1f), (0.046f, 1f), (0.066f, 0f) } },
        };

        private static bool IsSlim(string name)
        {
            string slim = AssetDatabase.AssetPathToGUID(SlimPath(Slims[name].model));
            return slim != "" && File.ReadAllText(Slims[name].wears[0]).Contains(slim);
        }

        private static string SlimPath(string model) => model.Replace(".asset", "_Slim_Grip.asset");

        /// <summary>Skull Gun, Tool Hammer, Broom or Infinity Hammer: the slimmer grip (and the hand on it, on the first three), or as before.</summary>
        public static string SlimGrip(string name, bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            var its = Slims[name];
            string model = its.model;
            var plain = AssetDatabase.LoadAssetAtPath<Mesh>(model);
            if (on)
            {
                // From the thing's space into the model's: its first renderer's, through its bone if it has any.
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(its.wears[0]);
                var look = prefab.GetComponentsInChildren<Renderer>(true).First(r => MeshOf(r) == plain || AssetDatabase.GetAssetPath(MeshOf(r)) == SlimPath(model));
                // (The handle's place is given on its bone, if it has one of its own.)
                var part = prefab.transform;
                if (its.hand != null && its.hand.on != "0") part = prefab.GetComponentsInChildren<Transform>(true).First(x => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(x, out _, out long id) && id.ToString() == its.hand.on);
                var to = look.transform.localToWorldMatrix;
                if (look is SkinnedMeshRenderer skin)
                {
                    int bone = skin.sharedMesh.boneWeights[NearestPoint(skin, its.handle, part)].boneIndex0;
                    to = skin.bones[bone].localToWorldMatrix * plain.bindposes[bone];
                }
                var back = to.inverse * part.localToWorldMatrix;
                var axis = back.MultiplyVector(its.thumb);
                var made = NarrowGrip.Make(plain, back.MultiplyPoint3x4(its.handle), axis, axis.magnitude / its.thumb.magnitude / part.lossyScale.x, its.steps, its.radius);
                made.name = Path.GetFileNameWithoutExtension(SlimPath(model));
                var there = AssetDatabase.LoadAssetAtPath<Mesh>(SlimPath(model));
                if (there == null) AssetDatabase.CreateAsset(made, SlimPath(model));
                else
                {
                    // (Bit by bit: Copy Serialized leaves the points of a model with bones as they were, and its triangles go astray.)
                    there.Clear();
                    there.indexFormat = made.indexFormat;
                    there.vertices = made.vertices;
                    there.normals = made.normals;
                    if (made.tangents.Length > 0) there.tangents = made.tangents;
                    if (made.uv.Length > 0) there.uv = made.uv;
                    if (made.boneWeights.Length > 0)
                    {
                        there.boneWeights = made.boneWeights;
                        there.bindposes = made.bindposes;
                    }
                    there.triangles = made.triangles;
                    there.RecalculateBounds();
                    EditorUtility.SetDirty(there);
                    UnityEngine.Object.DestroyImmediate(made);
                    AssetDatabase.SaveAssetIfDirty(there);
                }
            }
            string thick = ThemeWeaponPaintMenu.Line(plain), slim = AssetDatabase.LoadAssetAtPath<Mesh>(SlimPath(model)) is { } m ? ThemeWeaponPaintMenu.Line(m) : null;
            int n = 0;
            foreach (string path in its.wears)
            {
                var parts = ThemeWeaponPaintMenu.Split(path, out string raw);
                for (int i = 0; i < parts.Count; i++)
                {
                    string wearing = ThemeWeaponPaintMenu.MeshOf(parts[i]);
                    if (wearing == null || slim == null || wearing != (on ? thick : slim)) continue;
                    parts[i] = ThemeWeaponPaintMenu.SetMesh(parts[i], on ? slim : thick);
                    n++;
                }
                // (The skull gun has the hand on it either way, if that's switched on: on its thick column or on the slim one.)
                if (its.plainHand != null && !on) Put(parts, its.plainHand, Find(parts, Own) >= 0);
                else if (its.hand != null) Put(parts, its.hand, on);
                ThemeWeaponPaintMenu.Write(path, raw, parts, null);
            }
            return $"{Tag} {name}: slim grip {(on ? "on" : "off")}, {n} model(s).";
        }

        // ---- side by side in the headset (fourth pass)

        private const string Compare = Root + "Compare In Play/";

        [MenuItem(Compare + "Tool Hammer")] private static void CompareTool() => Debug.Log(SideBySide("Tool Hammer"));
        [MenuItem(Compare + "Tool Hammer", true)] private static bool CompareToolCan() => EditorApplication.isPlaying;
        [MenuItem(Compare + "Broom")] private static void CompareBroom() => Debug.Log(SideBySide("Broom"));
        [MenuItem(Compare + "Broom", true)] private static bool CompareBroomCan() => EditorApplication.isPlaying;

        /// <summary>In Play: two of it in front of the player, left with the grip as it is in the game, right with the slim one and the
        /// hand on it. They hang in the air, also when let go. Only for this session: no file is touched.</summary>
        public static string SideBySide(string name)
        {
            if (!EditorApplication.isPlaying || Camera.main == null) return Tag + " Only in Play mode.";
            var its = Slims[name];
            var thick = AssetDatabase.LoadAssetAtPath<Mesh>(its.model);
            var slim = AssetDatabase.LoadAssetAtPath<Mesh>(SlimPath(its.model));
            if (slim == null) return $"{Tag} {name}: switch its Slim Grip on once and off again, outside Play. That makes the slim model.";
            var eyes = Camera.main.transform;
            var ahead = Vector3.ProjectOnPlane(eyes.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, ahead);
            // (Asleep until it's dressed: Hand On Handle has to be on it before it wakes.)
            var asleep = new GameObject("Grip Trials");
            asleep.SetActive(false);
            for (int side = 0; side < 2; side++)
            {
                var made = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(its.wears[0]), asleep.transform);
                made.name = name + (side == 0 ? " (as it is)" : " (slim)");
                foreach (var r in made.GetComponentsInChildren<Renderer>(true))
                {
                    if (MeshOf(r) != thick && MeshOf(r) != slim) continue;
                    if (r is SkinnedMeshRenderer s) s.sharedMesh = side == 0 ? thick : slim;
                    else r.GetComponent<MeshFilter>().sharedMesh = side == 0 ? thick : slim;
                }
                if (made.TryGetComponent(out HandOnHandle had)) UnityEngine.Object.DestroyImmediate(had);
                if (side == 1) HandOnHandle.ShowOn(made, its.handle, its.thumb, its.hand.closed);
                if (made.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
                // Its handle at the height of the chest, an arm's length away, its thumb side up.
                made.transform.rotation = Quaternion.FromToRotation(made.transform.TransformDirection(its.thumb), Vector3.up) * made.transform.rotation;
                made.transform.position += eyes.position + ahead * 0.5f + right * (side == 0 ? -0.25f : 0.25f) + Vector3.down * 0.35f - made.transform.TransformPoint(its.handle);
                made.transform.SetParent(null, true);
            }
            UnityEngine.Object.Destroy(asleep);
            return $"{Tag} {name}: left as it is in the game, right the slim grip.";
        }

        private static Mesh MeshOf(Renderer r) => r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;

        private static int NearestPoint(SkinnedMeshRenderer skin, Vector3 handle, Transform root)
        {
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            var at = skin.transform.InverseTransformPoint(root.TransformPoint(handle));
            var vs = baked.vertices;
            int best = 0;
            for (int i = 1; i < vs.Length; i++) if ((vs[i] - at).sqrMagnitude < (vs[best] - at).sqrMagnitude) best = i;
            UnityEngine.Object.DestroyImmediate(baked);
            return best;
        }

        // The Infinity Hammer is made in code: its hand is one line in the Winter Range Settings (the tower's hammers use it too).
        private const string RangeSettings = "Assets/Resources/Winter Range Settings.asset";

        private static bool OnHammer() => File.ReadAllText(RangeSettings).Contains("\n  handOnHammer: 1");

        private static void HandOnHammer(bool on)
        {
            const string path = RangeSettings;
            string text = File.ReadAllText(path), now = Regex.Replace(text, @"  handOnHammer: \d\r?\n", "");
            // (Its own line, behind the hammer's.)
            if (on) now = Regex.Replace(now, @"(\n  hammer: \{[^}]*\})(\r?\n)", "$1$2  handOnHammer: 1$2");
            if (now == text) return;
            File.WriteAllText(path, now);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        // ---- the Bus and the Elon car

        // Their Attach's turn: the owner's own (15 degrees to the right), and straight.
        private static readonly Dictionary<string, (string path, string id, string own, string straight)> Turns = new()
        {
            ["Bus"] = (Folder + "Bus_Boong.prefab", "3389709303233604205", "{x: -0.5609855, y: 0.43045935, z: -0.43045932, w: 0.56098557}", "{x: -0.5, y: 0.5, z: -0.5, w: 0.5}"),
            ["Elon Car"] = (Folder + "Elon_Boong.prefab", "7395595408255816073", "{x: -0, y: 0.6087614, z: -0, w: 0.7933533}", "{x: -0, y: 0.70710677, z: -0, w: 0.70710677}"),
        };

        [MenuItem(Straight + "Bus")] private static void BusTurn() => Debug.Log(ShootsStraight("Bus", !IsStraight("Bus")));
        [MenuItem(Straight + "Bus", true)] private static bool BusCan() => Can(Straight + "Bus", IsStraight("Bus"));
        [MenuItem(Straight + "Elon Car")] private static void ElonTurn() => Debug.Log(ShootsStraight("Elon Car", !IsStraight("Elon Car")));
        [MenuItem(Straight + "Elon Car", true)] private static bool ElonCan() => Can(Straight + "Elon Car", IsStraight("Elon Car"));

        private static bool IsStraight(string name) => File.ReadAllText(Turns[name].path).Contains("m_LocalRotation: " + Turns[name].straight);

        /// <summary>Bus or Elon Car: it shoots where the hand points, or 15 degrees to the right of it, as the owner set it.</summary>
        public static string ShootsStraight(string name, bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            var (path, id, own, straight) = Turns[name];
            var parts = ThemeWeaponPaintMenu.Split(path, out string raw);
            int at = Find(parts, id);
            string from = "m_LocalRotation: " + (on ? own : straight), to = "m_LocalRotation: " + (on ? straight : own);
            if (at < 0 || !parts[at].Contains(from)) return $"{Tag} {name}: nothing changed (it's {(on == IsStraight(name) ? "so already" : "turned some other way")}).";
            parts[at] = parts[at].Replace(from, to);
            ThemeWeaponPaintMenu.Write(path, raw, parts, null);
            return $"{Tag} {name}: {(on ? "straight" : "15 degrees to the right, as set by hand")}.";
        }

        // ---- its lines in a prefab

        private static bool Can(string item, bool on)
        {
            Menu.SetChecked(item, on);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static int Find(List<string> parts, string id) => parts.FindIndex(p => p.StartsWith("--- !u!") && ThemeWeaponPaintMenu.Id(p) == id);

        private static bool Has(Spec s) => File.ReadAllText(s.path).Contains("\n--- !u!114 &" + Own);

        /// <summary>Magic Bow, Whack Mallet, Skull Gun, Metal Chair or Infinity Hammer: the hand on the grip, or as before. Returns the report.</summary>
        public static string HandOn(string name, bool on)
        {
            if (name != "Infinity Hammer") return HandOn(new[] { Bow, Mallet, Chair, IsSlim("Skull Gun") ? GunSlim : Gun }.First(s => s.name == name), on);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            HandOnHammer(on);
            return $"{Tag} {name}: hand on the grip {(on ? "on" : "off")}.";
        }

        private static string HandOn(Spec s, bool on)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return Tag + " Not in Play mode.";
            if (on && s == Chair && IsChairWhereTouched()) return $"{Tag} Metal Chair: it's held where you touch it, so there's no one post for the glove. Switch that off first.";
            var parts = ThemeWeaponPaintMenu.Split(s.path, out string raw);
            Put(parts, s, on);
            ThemeWeaponPaintMenu.Write(s.path, raw, parts, null);
            return $"{Tag} {s.name}: hand on the grip {(on ? "on" : "off")}.";
        }

        // Its Hand On Handle into the file, right behind the XR Grab Interactable, or out of it. (In again: with today's numbers.)
        private static void Put(List<string> parts, Spec s, bool on)
        {
            int had = Find(parts, Own);
            if (had >= 0)
            {
                parts.RemoveAt(had);
                for (int i = 0; i < parts.Count; i++) parts[i] = Regex.Replace(parts[i], @"  - component: \{fileID: " + Own + @"\}\r?\n", "");
            }
            if (!on) return;
            int grab = parts.FindIndex(p => p.Contains("\n  m_SnapToColliderVolume: "));
            string id = ThemeWeaponPaintMenu.Id(parts[grab]), owner = Regex.Match(parts[grab], @"m_GameObject: \{fileID: (-?\d+)\}").Groups[1].Value;
            string end = parts[grab].Contains("\r\n") ? "\r\n" : "\n", line = "  - component: {fileID: " + id + "}" + end;
            int thing = Find(parts, owner);
            if (!parts[thing].Contains(line)) throw new InvalidOperationException($"{s.path}: its parts aren't where they were.");
            parts[thing] = parts[thing].Replace(line, line + "  - component: {fileID: " + Own + "}" + end);
            string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "{{x: {0}, y: {1}, z: {2}}}", v.x, v.y, v.z);
            string script = AssetDatabase.AssetPathToGUID("Assets/Scripts/Weapons/HandOnHandle.cs");
            var text = new StringBuilder();
            foreach (string l in new[]
                     {
                         "--- !u!114 &" + Own, "MonoBehaviour:", "  m_ObjectHideFlags: 0", "  m_CorrespondingSourceObject: {fileID: 0}", "  m_PrefabInstance: {fileID: 0}",
                         "  m_PrefabAsset: {fileID: 0}", "  m_GameObject: {fileID: " + owner + "}", "  m_Enabled: 1", "  m_EditorHideFlags: 0",
                         "  m_Script: {fileID: 11500000, guid: " + script + ", type: 3}", "  m_Name: ", "  m_EditorClassIdentifier: Assembly-CSharp::Game.Weapons.HandOnHandle",
                         "  palm: {x: 0, y: 0.02, z: -0.077}", "  thumbSide: " + V(s.thumb), "  closed: " + s.closed.ToString(CultureInfo.InvariantCulture), "  seconds: 0.12", "  reach: " + s.reach.ToString(CultureInfo.InvariantCulture),
                         "  onlySeen: 1", "  handle: " + V(s.handle), "  handleOf: {fileID: " + s.on + "}", "  across: " + (s.across ? 1 : 0),
                     }.Concat(s.slide > 0f ? new[] { "  slide: " + s.slide.ToString(CultureInfo.InvariantCulture) } : Array.Empty<string>())) text.Append(l).Append(end);
            parts.Insert(grab + 1, text.ToString());
        }
    }
}
