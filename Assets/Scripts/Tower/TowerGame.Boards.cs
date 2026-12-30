using System.Collections.Generic;
using Game.Adventure;
using Game.Combat;
using UnityEngine;
using Phase = Game.Tower.TowerSim.Phase;

namespace Game.Tower
{
    // What the player reads and presses: the wave and the points over the field, the small board at their left (the weapon before
    // it starts, CASH OUT from then on), the ring that starts it, and the cards of a level between two waves. All around the
    // tower both boards are there only while nobody comes, low, where the player looks: during a wave the view is free.
    public partial class TowerGame
    {
        public GameHud Hud => hud;
        /// <summary>CASH OUT was pressed during a wave: it stops after this one.</summary>
        public bool CashAfter { get; private set; }
        /// <summary>The cards of a level, or the question about the Bloom, are up.</summary>
        public bool Choosing => cards != null;

        private GameHud hud;
        private GameObject ring;
        private ChoiceBoard side, cards;
        private float said, saidUntil, sideAgain;
        private string sideSays = "", words = "";
        private int hudWave = -1;

        // ------------------------------------------------------------------------------------------------ the ring

        private void Ring()
        {
            const float size = 0.9f;
            ring = new GameObject("Start Ring");
            ring.transform.SetParent(Field.transform, false);
            ring.transform.position = Out(new Vector3(0f, set.rules.High + 1.35f, 4.6f));
            for (int i = 0; i < Set.rings.Length; i++)
            {
                var one = ModelLook.Make(Set.rings[i], ring.transform, size * (1f - i / (float)Set.rings.Length));
                if (one == null) continue;
                one.enabled = false;
                one.transform.localPosition = Vector3.back * (0.02f * i);
                one.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            ring.AddComponent<BoxCollider>().size = new Vector3(size, size, 0.12f);
            var mark = ring.AddComponent<RangeMark>();
            mark.what = RangeMark.What.Start;
            mark.radius = size * 0.42f;
            HitTarget.Make(ring, _ => HitRing());
            Field.marks.Add(mark);
        }

        /// <summary>The ring was hit, with whatever.</summary>
        public void HitRing()
        {
            if (Begun || Closed || !settled) return;
            Field.Puff(ring.transform.position, 1.2f);
            Sound(Set.hitSound, ring.transform.position);
            Begin();
        }

        /// <summary>Where the ring is, while it's there.</summary>
        public RangeMark RingMark => ring != null && ring.activeSelf ? ring.GetComponent<RangeMark>() : null;

        // ------------------------------------------------------------------------------------------------ over the field

        private void OpenHud()
        {
            if (hud != null) hud.Close();
            hudWave = -1;
            bool foot = Place != null && Place.Down;
            if (Around)
            {
                hud = GameHud.Open(Begun ? $"WAVE {Sim.Wave}" : "THE LAST TOWER", "POINTS", foot ? "KNIGHT" : null, clock: false, lines: 1, size: foot ? 1f : 1.5f);
                if (foot) hud.Ahead();
                else FaceThem();
                hud.Say(words);
                return;
            }
            hud = GameHud.Open(Begun ? $"WAVE {Sim.Wave}" : "THE LAST TOWER", "POINTS", foot ? "KNIGHT" : null, clock: false, lines: 1, size: foot ? 2.4f : 2.9f);
            hud.At(Out(foot ? new Vector3(0f, 2.9f, 6.2f) : new Vector3(0f, set.rules.High + 2.35f, 6.5f)));
            hud.Say(words);
        }

        // (All around.) Nobody's out and nothing opened yet: the boards may be there. And which way they are.
        private bool calm = true, boards = true;
        private float boardWay;

        private void FaceThem()
        {
            var look = TowerSim.Flat(Head.forward);
            boardWay = !Begun || look.sqrMagnitude < 0.01f ? 0f : Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            if (hud != null && !Place.Down) hud.At(Low(0f, 2.5f, 0.3f));
        }

        // Over the deck's edge, so many degrees off where they looked.
        private Vector3 Low(float off, float far, float up) => Out(Vector3.up * (set.rules.High + up) + Quaternion.Euler(0f, boardWay + off, 0f) * Vector3.forward * far);

        private void Free()
        {
            if (!Around || hud == null) return;
            bool may = calm && !Place.Falling || Over;
            if (may == boards) return;
            boards = may;
            if (may) FaceThem();
            // (On foot it hangs under the view and stays: the Knight's health is on it.)
            if (!Place.Down) hud.gameObject.SetActive(may);
            if (may || side == null) return;
            side.Close();
            side = null;
        }

        /// <summary>A few words under the points, for a moment.</summary>
        private void Say(string what, float seconds = 2.6f)
        {
            said = Time.time;
            saidUntil = Time.time + seconds;
            words = what;
            if (hud != null) hud.Say(what);
        }

        private void Boards()
        {
            Free();
            if (hud != null)
            {
                if (Begun && hudWave != Sim.Wave) hud.Title($"WAVE {hudWave = Sim.Wave}");
                hud.Count(Begun ? Sim.Points : 0);
                if (Sim.OnFoot) hud.Bar(Sim.KnightHealth / set.rules.knight);
                if (Time.time > saidUntil && words != (words = Quietly())) hud.Say(words);
            }
            if (Over || Place.Falling || !settled) return;
            if (Choosing) return;
            if (Sim.Now == Phase.Break)
            {
                if (CashAfter)
                {
                    CashOut();
                    return;
                }
                if (Skills != null && Skills.Waiting && Sim.Points > 0)
                {
                    // (A breath first: the last slime's end is seen.)
                    Sim.Hold = true;
                    if (Time.time > said + 1.1f) OpenCards();
                    return;
                }
                Sim.Hold = false;
            }
            if (Around && Begun && !calm) return;
            Side();
        }

        // What it says when nothing happens: the best so far, or how near it is.
        private string Quietly()
        {
            if (!Begun) return "HIT THE RING TO START";
            if (Sim.Now == Phase.Break) return $"NEXT WAVE IN {Mathf.CeilToInt(Sim.NextIn)}";
            int best = FreePlayBests.Best(BestKey) ?? 0;
            if (best <= 0 || Tainted) return $"SLIMES LEFT {Sim.Left}";
            return Sim.Points > best ? "NEW BEST!" : best - Sim.Points <= 150 ? $"{best - Sim.Points + 1} TO YOUR BEST" : $"SLIMES LEFT {Sim.Left}";
        }

        // ------------------------------------------------------------------------------------------------ the board at the left

        private Vector3 SideAt => !Around ? Floor(new Vector3(-1.2f, 1.35f, 0.35f))
            : Place.Down ? Out(TowerSim.Flat(In(Head.position))) + Quaternion.Euler(0f, boardWay, 0f) * new Vector3(-1.1f, 1.2f, 0.9f) : Low(-50f, 1.35f, 1.15f);

        private void Side()
        {
            if (side != null)
            {
                string says = SideLine();
                if (says == sideSays) return;
                sideSays = says;
                side.Say(says);
                return;
            }
            if (ChoiceBoard.IsOpen || Menus.PauseMenu.IsPaused || Time.time < sideAgain) return;
            var keys = new List<ChoiceBoard.Choice>();
            if (!Begun)
            {
                foreach (string w in TowerLoadout.Legal())
                    keys.Add(new ChoiceBoard.Choice { id = w, title = TowerWeapon.TitleOf(w), small = true, colour = w == Loadout ? new Color(0.2f, 0.55f, 0.3f) : null });
                if (Skills != null) keys.Add(new ChoiceBoard.Choice { id = "element", title = "ELEMENT: " + TowerLoadout.Element.ToString().ToUpperInvariant(), small = true });
            }
            else keys.Add(new ChoiceBoard.Choice { id = "cash", title = CashTitle, small = true });
            sideSays = SideLine();
            side = ChoiceBoard.Open(A.title, sideSays, keys, SidePicked, SideAt);
        }

        private string CashTitle => CashAfter ? "KEEP PLAYING" : "CASH OUT";

        private string SideLine()
        {
            if (!Begun)
            {
                int wave = TowerRecords.Wave(Loadout);
                return $"{TowerWeapon.TitleOf(Loadout)}. HIT THE RING TO START.\n{(wave > 0 ? $"BEST WAVE {wave}" : "NO BEST YET")}";
            }
            if (CashAfter) return "IT STOPS AFTER THIS WAVE.\n" + CoinWords(Sim.Cleared + 1);
            return Sim.Now == Phase.Break ? "STOP HERE AND KEEP IT?\n" + CoinWords(Sim.Cleared) : "STOP AFTER THIS WAVE?\n" + CoinWords(Sim.Cleared + 1);
        }

        private string CoinWords(int cleared)
        {
            var pays = Coins.CoinSettings.I;
            if (Tainted || pays == null || !pays.Pays(Coins.CoinGame.Tower)) return " ";
            int coins = pays.TowerCoins(cleared);
            return coins > 0 ? $"{coins} COINS AT WAVE {cleared}" : $"COINS FROM WAVE {Mathf.RoundToInt(pays.towerWaves.x)}";
        }

        private bool SidePicked(string id)
        {
            if (Closed) return true;
            if (id == "cash")
            {
                if (Sim.Now == Phase.Break)
                {
                    CashOut();
                    return true;
                }
                CashAfter = !CashAfter;
                side.Allow("cash", true, CashTitle);
                return false;
            }
            if (Begun) return true;
            if (id == "element")
            {
                int at = System.Array.IndexOf(TowerSkills.Real, TowerLoadout.Element);
                TowerLoadout.Element = TowerSkills.Real[(at + 1) % TowerSkills.Real.Length];
                Arm();
                side.Allow("element", true, "ELEMENT: " + TowerLoadout.Element.ToString().ToUpperInvariant());
                return false;
            }
            if (id == Loadout) return false;
            Loadout = id;
            TowerLoadout.Now = id;
            Arm();
            // (It opens again with the right one lit.)
            sideAgain = Time.time + 0.25f;
            return true;
        }

        private void CashOut()
        {
            if (!Sim.CashOut()) return;
            cashed = true;
            Say("CASHED OUT!");
        }

        private void CloseSide()
        {
            if (side != null) side.Close();
            if (cards != null) cards.Close();
            side = cards = null;
        }

        // ------------------------------------------------------------------------------------------------ the cards of a level

        private void OpenCards()
        {
            CloseSide();
            var list = new List<ChoiceBoard.Choice>();
            if (Skills.AskEvolve)
            {
                list.Add(new ChoiceBoard.Choice { id = "evolve", title = "DRAGON'S BREATH", line = "Fire and Blast become one. Every third hit breathes fire down the lane.", tag = "NEEDS THE BLOOM" });
                list.Add(new ChoiceBoard.Choice { id = "later", title = "LATER", small = true });
                cards = ChoiceBoard.Open("THE BLOOM", "It opens a new power.", list, Picked);
                return;
            }
            if (Skills.Cards.Count == 0) Skills.Deal();
            for (int i = 0; i < Skills.Cards.Count; i++)
            {
                var c = Skills.Cards[i];
                var (title, line) = Words(c);
                list.Add(new ChoiceBoard.Choice { id = i.ToString(), title = title, line = line, tag = c.kind == TowerSkills.CardKind.Rank ? $"RANK {c.rank} OF {TowerSkills.Ranks}" : "PERK", colour = Tint(c) });
            }
            if (Skills.CanReroll) list.Add(new ChoiceBoard.Choice { id = "reroll", title = "OTHER CARDS", small = true });
            cards = ChoiceBoard.Open($"LEVEL {Skills.Level}", Skills.Picks > 1 ? $"PICK ONE. {Mathf.Min(Skills.Picks, set.skillRules.picksPerBreak)} TO GO." : "PICK ONE.", list, Picked);
        }

        private static Color? Tint(TowerSkills.Card c) => c.kind != TowerSkills.CardKind.Rank ? null : c.element switch
        {
            TowerElement.Fire => new Color(0.55f, 0.2f, 0.08f),
            TowerElement.Blast => new Color(0.4f, 0.32f, 0.1f),
            _ => null,
        };

        // (Plain words, and the number that changes.)
        private (string, string) Words(TowerSkills.Card c)
        {
            var r = set.skillRules;
            string Metres(float m) => m.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
            int i = Mathf.Clamp(c.rank - 1, 0, TowerSkills.Ranks - 1);
            return c.kind switch
            {
                TowerSkills.CardKind.Sharp => Loadout switch
                {
                    TowerWeapon.Hammer => ("HEAVY HAMMERS", $"Hammers hurt {Mathf.RoundToInt(r.sharp * 100f)}% more."),
                    TowerWeapon.Arsenal => ("SHARP SWORD", $"The sword hurts {Mathf.RoundToInt(r.sharp * 100f)}% more."),
                    _ => ("SHARP ARROWS", $"Arrows hurt {Mathf.RoundToInt(r.sharp * 100f)}% more."),
                },
                TowerSkills.CardKind.Wide => Loadout switch
                {
                    TowerWeapon.Hammer => ("BIG SPLASH", $"The splash reaches {Mathf.RoundToInt(r.wideTimes * 100f)}% further."),
                    TowerWeapon.Arsenal => ("WIDE BLADES", $"Air blades are {Mathf.RoundToInt(r.wideTimes * 100f)}% wider."),
                    _ => ("WIDE ARROWS", $"Arrows hit {Mathf.RoundToInt(r.wide * 100f)} cm wider."),
                },
                _ => c.element == TowerElement.Fire
                    ? ("FIRE", $"Burns the ground {Metres(r.fireReach[i])} m around for {Metres(r.fireSeconds)} s.")
                    : ("BLAST", $"Hits all within {Metres(r.blastReach[i])} m and throws them back."),
            };
        }

        private bool Picked(string id)
        {
            if (Closed || Skills == null) return true;
            cards = null;
            switch (id)
            {
                case "evolve":
                    if (Skills.Evolve()) Say("DRAGON'S BREATH!", 4f);
                    break;
                case "later":
                    Skills.Later();
                    break;
                case "reroll":
                    Skills.Reroll();
                    break;
                default:
                    if (int.TryParse(id, out int i)) Skills.Take(i);
                    break;
            }
            Leaves();
            if (Skills.Waiting) said = Time.time - 0.8f;
            else
            {
                Sim.Hold = false;
                Sim.Rest(2f);
            }
            return true;
        }

        // The king left a Bloom: a flower's bud where he fell, that's all of it. (It's the player's as soon as he's beaten.)
        private void Bloomed()
        {
            Say("A BLOOM!", 3.5f);
            if (bloom == null)
            {
                bloom = TowerShapes.Show("Bloom", Place.transform, TowerShapes.Bud, set.clover, false);
                bloom.transform.localScale = Vector3.one * 0.3f;
            }
            bloom.gameObject.SetActive(true);
            bloom.transform.position = Out(Vector3.up * ((Place.Down ? 0f : set.rules.High) + 1.15f) + Way * Vector3.forward * 2.2f);
            bloomUntil = Time.time + 6f;
        }

        private MeshRenderer bloom;
        private float bloomUntil;
        // (Three for each hand: a hammer in the other one has its own.)
        private const int LeavesEach = 3;
        private readonly MeshRenderer[] leaves = new MeshRenderer[LeavesEach * 2];
        private bool leavesOn;
        private MaterialPropertyBlock tint;

        // Three small leaves on the weapon: they light up one by one, all three lit: the next hit breathes fire.
        private void Leaves()
        {
            int lit = Skills?.Leaves ?? 0;
            leavesOn = Skills != null && Skills.HasBreath && !Closed;
            if (!leavesOn) return;
            tint ??= new MaterialPropertyBlock();
            for (int i = 0; i < leaves.Length; i++)
            {
                if (leaves[i] == null)
                {
                    leaves[i] = TowerShapes.Show("Breath Leaf", Place.transform, TowerShapes.Leaf, set.clover, false);
                    leaves[i].gameObject.SetActive(false);
                }
                bool on = i % LeavesEach < lit;
                var c = on ? new Color(1f, 0.5f, 0.12f) : new Color(0.2f, 0.24f, 0.2f);
                tint.SetColor("_BaseColor", c);
                tint.SetColor("_EmissionColor", c * (on ? 1.6f : 0.05f));
                leaves[i].SetPropertyBlock(tint);
            }
        }

        // (They go along with the weapon, over the hand; not its children, so nothing of them can get in a string's or a grip's way.)
        private void LateLeaves()
        {
            if (bloom != null && bloom.gameObject.activeSelf)
            {
                bloom.transform.Rotate(0f, 60f * Time.deltaTime, 0f);
                if (Time.time > bloomUntil) bloom.gameObject.SetActive(false);
            }
            for (int i = 0; i < leaves.Length; i++)
            {
                if (leaves[i] == null) continue;
                var held = !leavesOn || Closed ? null : i < LeavesEach ? Weapon?.Grip : Weapon?.OtherGrip;
                if (leaves[i].gameObject.activeSelf != (held != null)) leaves[i].gameObject.SetActive(held != null);
                if (held == null) continue;
                // (Up the bow. A hammer's head or a blade would hide them there: side by side before the wrist, on the player's side.)
                int k = i % LeavesEach;
                bool bow = Loadout == TowerWeapon.Bow;
                leaves[i].transform.localScale = Vector3.one * (bow ? 0.07f : 0.045f);
                leaves[i].transform.position = bow
                    ? held.position + held.up * (0.13f + 0.045f * k) - Head.forward * 0.03f
                    : Vector3.MoveTowards(held.position, Head.position, 0.11f) + Vector3.up * 0.04f + Head.right * (0.045f * (k - 1));
                leaves[i].transform.rotation = Quaternion.LookRotation(Vector3.up, Head.position - leaves[i].transform.position);
            }
        }
    }
}
