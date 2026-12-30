using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Bonus;
using Game.Coins;
using Game.FaceWorkshop;
using Game.Menus;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// What Boxing Arena and Fight Club share (docs/429-Gate2-and-Clover-Coins.md, 2026-12-25): the club's ring, one board to
    /// pick how good the fighters are (a press starts it), the drawn face as a small button beside that, and the fight itself
    /// (Sparring Round.Club). AGAIN is the same at once; the other button on the results opens the board again.
    /// </summary>
    public abstract class ClubGame : BoxingGame, ICoinGame
    {
        [System.Serializable]
        protected class Terms
        {
            public int level, rival;
            /// <summary>The drawing he wears (its id), or "": his own face.</summary>
            public string face = "";
            /// <summary>Fight Club's Expert in the trial's rules, where they're offered (Gate Games, Expert Trial).</summary>
            public bool trial;
        }

        private static bool sameAgain;
        protected static readonly string[] Levels = { "EASY", "HARD", "EXPERT" };
        private static readonly Color[] Colours = { new(0.16f, 0.42f, 0.16f), new(0.5f, 0.3f, 0.06f), new(0.5f, 0.12f, 0.1f) };

        protected Terms terms;
        protected ChoiceBoard board;
        private bool started, ready;
        private FaceLook look;

        protected static GateGameSettings Set => GateGameSettings.I;
        protected abstract string Goal { get; }
        /// <summary>What a level's card pays ("10 COINS").</summary>
        protected abstract string Pays(int level);
        protected abstract SparringRound.ClubTerms Rules();

        protected override string Start()
        {
            Club();
            Put(A.at + Vector3.back * 1.1f, 0f);
            string kept = FreePlayBests.Setting(A.id);
            terms = (string.IsNullOrEmpty(kept) ? null : JsonUtility.FromJson<Terms>(kept)) ?? new Terms();
            terms.level = Mathf.Clamp(terms.level, 0, 2);
            terms.rival = Mathf.Clamp(terms.rival, 0, Mathf.Max(0, Set.rivals.Length - 1));
            if (Faces().All(f => f.id != terms.face)) terms.face = "";
            ready = sameAgain;
            sameAgain = false;
            return Set.rivals.Length == 0 ? "no fighters in Gate Games.asset" : null;
        }

        public override void Tick()
        {
            if (ready && !started)
            {
                started = true;
                FreePlayBests.Setting(A.id, JsonUtility.ToJson(terms));
                var rules = Rules();
                rules.title = A.title;
                rules.comes = Set.comes;
                rules.greets = Set.greets;
                rules.rebuild = Set.rebuild;
                rules.engaged = Set.engaged;
                // (A drawing fits the snowman's head only: he wears it whatever the season.)
                look = terms.face.Length > 0 ? Read(terms.face) : null;
                if (look != null)
                {
                    rules.man = FaceWorkshopSettings.Instance.Boxer;
                    rules.made = Dress;
                }
                string why = Fight(new SparringRound.Bout
                {
                    rounds = 1,
                    // (Only for the song: a match without a clock loops it.)
                    seconds = rules.seconds > 0f ? rules.seconds : 9999f,
                    level = (PumpkinBoxer.Level)terms.level,
                    koKnockdowns = 0,
                    club = rules,
                });
                if (why != null) Debug.LogError("[Free Play] " + why);
            }
            else if (!ready && board == null && !PauseMenu.IsPaused) Ask();
            base.Tick();
        }

        // One press on a level starts it. The small buttons only change what they say.
        private void Ask()
        {
            var choices = new List<ChoiceBoard.Choice>();
            for (int i = 0; i < 3; i++)
                choices.Add(new ChoiceBoard.Choice { id = "level" + i, title = Levels[i], line = Best(i), tag = Pays(i), colour = Colours[i] });
            More(choices);
            if (Faces().Count > 0) choices.Add(new ChoiceBoard.Choice { id = "face", title = FaceWords, small = true });
            board = ChoiceBoard.Open(A.title, Goal, choices, id =>
            {
                if (id.StartsWith("level"))
                {
                    terms.level = id[5] - '0';
                    ready = true;
                    return true;
                }
                if (id == "face") NextFace();
                else Changed(id);
                return false;
            });
        }

        protected virtual void More(List<ChoiceBoard.Choice> choices) { }
        protected virtual void Changed(string id) { }
        protected abstract string KeyOf(int level);

        private string Best(int level) => FreePlayBests.Best(KeyOf(level)) is int best ? "Best: " + FreePlayBests.Say(A, best) : "No best yet";

        // (Another rival, other bests: the cards' lines are made with the board, so it opens anew.)
        protected void AskAgain()
        {
            board.Close();
            board = null;
        }

        // ------------------------------------------------------------------------------------------------ his drawn face

        private static List<FaceGallery.Face> Faces()
        {
            var set = FaceWorkshopSettings.Instance;
            return set != null && set.InThisBuild && set.Boxer != null ? FaceLooks.Gallery.Enabled() : new List<FaceGallery.Face>();
        }

        private string FaceWords
        {
            get
            {
                var f = Faces().Find(x => x.id == terms.face);
                return "FACE: " + (f == null ? "HIS OWN" : string.IsNullOrEmpty(f.name) ? "DRAWN" : f.name.ToUpperInvariant());
            }
        }

        // His own, then each drawing of the player's, and round again.
        private void NextFace()
        {
            var all = Faces();
            int next = all.FindIndex(f => f.id == terms.face) + 1;
            terms.face = next < all.Count ? all[next].id : "";
            board.Allow("face", true, FaceWords);
        }

        private static FaceLook Read(string id)
        {
            string path = FaceLooks.Gallery.PathOf(id);
            if (path == null || !FaceFile.IsFace(path)) return null;
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = "Drawn Face", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (picture.LoadImage(File.ReadAllBytes(path), true) && picture.width == FaceCanvas.Size) return new FaceLook(id, picture);
            }
            catch (System.Exception e) { Debug.LogWarning("[Boxing] " + e.Message); }
            Object.Destroy(picture);
            return null;
        }

        private void Dress(PumpkinBoxer man)
        {
            var head = man.transform.Find("Body/Head");
            var face = FaceHead.Wear(head != null ? head.gameObject : man.gameObject, look);
            if (face != null && FaceWorkshopSettings.Instance.reactions) FaceReactions.On(face, man);
        }

        public override void End()
        {
            if (board != null) board.Close();
            look?.Destroy();
            look = null;
        }

        // ------------------------------------------------------------------------------------------------ its end

        public override bool Over => started && base.Over;
        /// <summary>Really played to its end: only then it's scored and paid.</summary>
        protected bool Done => started && Round != null && Round.FightOver && Round.PlayedOut;
        public override bool PlayedOut => Done;
        public override float ResultsAfter => 1.4f;
        public override string BestKey => KeyOf(terms.level);
        public override void OnAgain() => sameAgain = true;
        public abstract CoinClaim? Claim { get; }

        protected CoinClaim With(CoinClaim claim)
        {
            claim.mode = Set.rivals[terms.rival].way.ToString();
            claim.active = Round.Active;
            claim.hits = Round.CleanHits;
            return claim;
        }

        // ------------------------------------------------------------------------------------------------ the gate's list

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => sameAgain = false;
    }

    /// <summary>
    /// Boxing Arena: five fighters, one knockdown each, then the Champion, three. The Knight has health for this match alone.
    /// Its best is the quickest win.
    /// </summary>
    public class ArenaGame : ClubGame
    {
        protected override string Goal => "Beat five fighters. Then the Champion.";
        protected override string Pays(int level) => CoinSettings.I != null ? CoinSettings.I.arenaPays[level] + " COINS" : "";
        protected override string KeyOf(int level) => A.id + ":" + level;

        protected override SparringRound.ClubTerms Rules() => new()
        {
            trial = Set.expertTrial.on && Set.expertTrial.arena ? Set.expertTrial : null,
            rivals = Set.rivals,
            health = Set.knightHealth,
            back = Set.healthBack,
            hurts = Set.hurts,
            levelHurts = Set.levelHurts,
            powerHurts = Set.powerHurts,
            tougher = Set.arenaTougher,
        };

        public override int Score => Round != null ? Mathf.CeilToInt(Round.Active) : 0;
        public override bool Scored => Done && Round.Won;
        public override CoinClaim? Claim => Done ? With(CoinClaim.Arena(terms.level, Round.Won)) : null;
        public override string Extra => "OTHER LEVEL";

        public override string Line
        {
            get
            {
                if (Round == null || !Done) return "";
                string end = Round.Won ? "You are the Champion!" : $"{Set.rivals[Mathf.Clamp(Round.RivalNow, 0, Set.rivals.Length - 1)].name} got you.";
                return $"{end}\n{Levels[terms.level]} \u2022 {Clock(Round.Active)} \u2022 {Round.CleanHits} hits \u2022 {Round.Stopped} stopped";
            }
        }
    }

    /// <summary>
    /// Fight Club: one rival, three minutes, as many knockdowns as fit in them. Bests are kept for each rival and level.
    /// </summary>
    public class FightClubGame : ClubGame
    {
        protected override string Goal => $"{Mathf.RoundToInt(Set.clubSeconds / 60f)} minutes. Every knockdown counts.";
        // (The trial's bests are its own: the real ones stay as they are, and the gate's list shows only those.)
        protected override string KeyOf(int level) => $"{A.id}{(OnTrial(level) ? ".trial" : "")}:{level}.{Set.rivals[terms.rival].way}";

        // Expert's trial: for everybody when it's on, else a small button in a build for testing.
        private bool Offered => !Set.expertTrial.on && Set.expertTrial.offer && CoinLog.Playtest && Set.expertTrial.For(Set.rivals[terms.rival], PumpkinBoxer.Level.Devil);
        private bool OnTrial(int level) => (Set.expertTrial.on || (Offered && terms.trial)) && Set.expertTrial.For(Set.rivals[terms.rival], (PumpkinBoxer.Level)level);

        protected override string Pays(int level)
        {
            var pay = CoinSettings.I;
            return pay == null ? "" : $"{pay.clubPays} TO {pay.clubPays + pay.clubMostExtra} COINS";
        }

        protected override SparringRound.ClubTerms Rules() => new()
        {
            rivals = new[] { Set.rivals[terms.rival] },
            seconds = Set.clubSeconds,
            trial = OnTrial(terms.level) ? Set.expertTrial : null,
        };

        private string RivalWords => "RIVAL: " + Set.rivals[terms.rival].name;

        protected override void More(List<ChoiceBoard.Choice> choices)
        {
            choices.Add(new ChoiceBoard.Choice { id = "rival", title = RivalWords, small = true });
            if (Offered) choices.Add(new ChoiceBoard.Choice { id = "trial", title = terms.trial ? "EXPERT: TRIAL" : "EXPERT: AS BEFORE", small = true });
        }

        protected override void Changed(string id)
        {
            if (id == "trial") terms.trial = !terms.trial;
            else terms.rival = (terms.rival + 1) % Set.rivals.Length;
            AskAgain();
        }

        public override int Score => Round != null ? Round.Kos : 0;
        public override bool Scored => Done;
        public override CoinClaim? Claim => Done ? With(CoinClaim.Club(terms.level, Round.Kos, Round.EngagedMinutes, true)) : null;
        public override string Extra => "OTHER RIVAL";

        public override string Line
        {
            get
            {
                if (Round == null || !Done) return "";
                string quick = Round.FastestKo > 0f ? $" \u2022 fastest {Round.FastestKo:0.0} s" : "";
                return $"{Round.Kos} {(Round.Kos == 1 ? "KO" : "KOs")}{quick}\n{Set.rivals[terms.rival].name}, {Levels[terms.level]}{(OnTrial(terms.level) ? " TRIAL" : "")} \u2022 {Round.CleanHits} hits \u2022 {Round.Stopped} stopped";
            }
        }
    }
}
