"""Applies the proposed 'Red gloves in gate 2' edits to COPIES in design/src (never the project)."""
import sys, pathlib

SRC = pathlib.Path(sys.argv[1])


def edit(path, pairs):
    p = SRC / path
    text = p.read_text(encoding="utf-8")
    for old, new in pairs:
        n = text.count(old)
        if n != 1:
            sys.exit(f"{path}: expected 1 match, found {n} for:\n{old}")
        text = text.replace(old, new)
    p.write_text(text, encoding="utf-8")
    print(f"{path}: {len(pairs)} edits")


# ---------------------------------------------------------------- Gloves.cs
edit("Gloves.cs", [
    # 1. Class summary: one more paragraph.
    ("""    /// A save from before the gloves has none: no pair until the next run's Knight (user, 2026-11-12).
    /// </summary>""",
     """    /// A save from before the gloves has none: no pair until the next run's Knight (user, 2026-11-12).
    /// A pair can also be lent for a while (Lend, Give Back): the Boxing Gate puts the Red (Boxing) pair on for its fight
    /// and gives the player's own (or none) back after (user, 2026-12-07: in gate 2 the player always boxes in the Red
    /// gloves). Meanwhile the save keeps the player's own pair (Own Id), and a new run, the save read or a pair picked up
    /// ends the loan, so a lent pair never outlives the gate.
    /// </summary>"""),
    # 2. The loan's fields, after LastRunId.
    ("""        public static string LastRunId { get; private set; } = "";
""",
     """        public static string LastRunId { get; private set; } = "";

        // A pair lent for a while (Lend: the Boxing Gate's Red gloves): whether one is, what the player wore before it
        // (null: none) and who lent it (only they give it back).
        private static bool lent;
        private static GloveKinds.Kind own;
        private static object lender;
"""),
    # 3. Lent + Own Id, after OfferedId.
    ("""        public static string OfferedId => Offered != null ? Offered.id : "";
""",
     """        public static string OfferedId => Offered != null ? Offered.id : "";

        /// <summary>Whether the pair worn now is only lent (Lend), e.g. the Boxing Gate's Red gloves.</summary>
        public static bool Lent => lent;

        /// <summary>
        /// The Id of the player's own pair ("" = none): the one worn, or while a pair is lent the one they wore before.
        /// The save keeps this one (Checkpoints), so a save written during a loan never keeps the lent pair.
        /// </summary>
        public static string OwnId => lent ? (own != null ? own.id : "") : WornId;
"""),
    # 4. Picked Up also for a loan and a give-back.
    ("""        /// <summary>A pair was just picked up (not read from the save): the hands show them for a moment.</summary>""",
     """        /// <summary>
        /// A pair was just put on (picked up, lent or given back; not read from the save): the hands show them for a moment.
        /// </summary>"""),
    # 5. Reset Statics.
    ("""            LastRunId = "";
            Changed = null;
            PickedUp = null;""",
     """            LastRunId = "";
            EndLoan();
            Changed = null;
            PickedUp = null;"""),
    # 6. Pick Up ends a loan.
    ("""            if (kind == null || kind == Worn) return;
            Offered = kind;
            SetWorn(kind, true);""",
     """            if (kind == null || kind == Worn) return;
            // Picked up, a pair is the player's own: a loan under way is over (nothing is given back).
            EndLoan();
            Offered = kind;
            SetWorn(kind, true);"""),
    # 7. Take Off (tests).
    ("""        public static void TakeOff()
        {
            SetWorn(null, false);""",
     """        public static void TakeOff()
        {
            EndLoan();
            SetWorn(null, false);"""),
    # 8. New Run: a lent pair goes with the run.
    ("""        /// <summary>A new run (Checkpoints.StartNewRun): the gloves come off, and the next Knight carries a new pair.</summary>
        public static void NewRun()
        {
            if (Offered != null) LastRunId = Offered.id;
            Offered = null;
            SetWorn(null, false, false);""",
     """        /// <summary>
        /// A new run (Checkpoints.StartNewRun): the gloves come off, and the next Knight carries a new pair. A pair only
        /// lent comes off with them, and the loan is over: nothing is given back into the new run (Give Back).
        /// </summary>
        public static void NewRun()
        {
            if (Offered != null) LastRunId = Offered.id;
            Offered = null;
            EndLoan();
            SetWorn(null, false, false);"""),
    # 9. Forget.
    ("""            Offered = null;
            LastRunId = "";
            SetWorn(null, false, false);
        }""",
     """            Offered = null;
            LastRunId = "";
            EndLoan();
            SetWorn(null, false, false);
        }"""),
    # 10. Load.
    ("""            LastRunId = lastRun ?? "";
            var kind = Find(worn);""",
     """            EndLoan();
            LastRunId = lastRun ?? "";
            var kind = Find(worn);"""),
    # 11. Lend, Give Back, End Loan: before Set Worn.
    ("""        // Picked Up (a pair just picked up): a raised health cap heals too, and what the pair unlocks is told (Player Level).""",
     """        /// <summary>
        /// Puts this pair on for a while (the Boxing Gate's Red gloves, user 2026-12-07): what the player wears now (or
        /// none) is kept aside until By gives it back (Give Back). Quiet: no level-up news, no save of its own (a save
        /// meanwhile keeps the player's own pair, Own Id); its points and what it unlocks count while it's worn, as any
        /// pair's (not in a special stage). Both hands show it for a moment, as when a pair is picked up, also when it's
        /// the pair worn already (then nothing is lent). True if it was lent.
        /// </summary>
        public static bool Lend(GloveKinds.Kind kind, object by)
        {
            if (kind == null || by == null) return false;
            bool swap = kind != Worn;
            if (swap)
            {
                // The player's own pair aside (a second loan keeps the first one's).
                if (!lent) own = Worn;
                lent = true;
                lender = by;
                SetWorn(kind, false, false);
            }
            PickedUp?.Invoke(kind);
            return swap;
        }

        /// <summary>
        /// Gives back what the player wore before By's loan (Lend; none if they wore none), shown on the hands for a
        /// moment. Nothing if By lent nothing, or the loan is over already: a new run, the save read or a pair picked up
        /// ended it (so nothing comes back into a new run).
        /// </summary>
        public static void GiveBack(object by)
        {
            if (!lent || by == null || lender != by) return;
            var mine = own;
            EndLoan();
            SetWorn(mine, false, false);
            if (mine != null) PickedUp?.Invoke(mine);
        }

        // No pair lent any more: what's worn now is the player's own.
        private static void EndLoan()
        {
            lent = false;
            own = null;
            lender = null;
        }

        // Picked Up (a pair just picked up): a raised health cap heals too, and what the pair unlocks is told (Player Level)."""),
])

# ---------------------------------------------------------------- Checkpoints.cs
edit("Checkpoints.cs", [
    ("""                gloves = Game.Combat.Gloves.WornId,""",
     """                // The player's own pair, never one only lent (the Boxing Gate's Red gloves: Gloves.Lend).
                gloves = Game.Combat.Gloves.OwnId,"""),
])

# ---------------------------------------------------------------- BoxingGate.cs
edit("BoxingGate.cs", [
    # Class summary line.
    ("""    /// The men's punches take HEALTH here (user: "Health, you can die"): the PlayerHealth FSM's events, as every enemy's.""",
     """    /// The player boxes in the Red (Boxing) gloves (user, 2026-12-07: "In gate 2, Player will always recieve the Red
    /// Gloves to fight"): lent as the card goes (Gloves.Lend; both hands show them for a moment), the player's own pair, or
    /// none, back once the pieces are taken (Gloves.Give Back). The save keeps their own pair meanwhile, and a Game Over's
    /// new run takes the lent pair off with everything else.
    /// The men's punches take HEALTH here (user: "Health, you can die"): the PlayerHealth FSM's events, as every enemy's."""),
    # Fields, after Rise Sound.
    ("""        [SerializeField] private AudioClip riseSound;

        [Header("The pick (punch one of his heads)")]""",
     """        [SerializeField] private AudioClip riseSound;

        [Header("The Red gloves")]
        [Tooltip("The pair the player fights in, by its Glove Kinds Id (Boxing: the red ones). Lent as the card goes (both " +
                 "hands show it for a moment); the player's own pair, or none, comes back once the pieces are taken. The " +
                 "save keeps their own meanwhile. Empty: they fight in their own.")]
        [SerializeField] private string fightGloves = "Boxing";
        [Tooltip("Under the card when the player gets them (not when they wear them already). Empty: nothing.")]
        [SerializeField] private string glovesLine = "Red gloves on for the fight!";

        [Header("The pick (punch one of his heads)")]"""),
    # Step 1: the card says so, the gloves go on as it goes.
    ("""            // 1. The card, after the stage's other notices (GAMESTAGES' WORKING SITE comes 1.5 s in).
            Now = Step.Card;
            yield return new WaitForSeconds(2.2f);
            while (NoticeUp()) yield return null;
            var notice = Menus.TutorialNotice.Find();
            if (notice != null && !string.IsNullOrEmpty(cardTitle))
            {
                notice.Show(new[] { new Menus.TutorialNotice.Page(cardTitle, cardLine, null) });
                yield return null;
                while (NoticeUp()) yield return null;
            }
""",
     """            // 1. The card, after the stage's other notices (GAMESTAGES' WORKING SITE comes 1.5 s in); it says so when the
            // Red gloves are new on the player's hands.
            Now = Step.Card;
            yield return new WaitForSeconds(2.2f);
            while (NoticeUp()) yield return null;
            var red = Gloves.Find(fightGloves);
            if (red == null && !string.IsNullOrEmpty(fightGloves))
                Debug.LogWarning($"[Boxing] No gloves '{fightGloves}' in Glove Kinds: the player fights in their own.", this);
            bool newGloves = red != null && Gloves.Worn != red;
            var notice = Menus.TutorialNotice.Find();
            if (notice != null && !string.IsNullOrEmpty(cardTitle))
            {
                string line = newGloves && !string.IsNullOrEmpty(glovesLine) ? cardLine + "\\n" + glovesLine : cardLine;
                notice.Show(new[] { new Menus.TutorialNotice.Page(cardTitle, line, null) });
                yield return null;
                while (NoticeUp()) yield return null;
            }
            // As the card goes, the Red gloves go on for the fight (both hands show them for a moment); the player's own
            // pair waits until step 7.
            if (red != null) Gloves.Lend(red, this);
"""),
    # Step 7: own pair back.
    ("""            // 7. Out: the seal will show these pieces; Gate Exit takes the player to the rooftop.
            Now = Step.Exit;
""",
     """            // 7. Out: the player's own gloves back (none if they had none; shown on the hands for a moment), the seal will
            // show these pieces, and Gate Exit takes the player to the rooftop.
            Now = Step.Exit;
            Gloves.GiveBack(this);
"""),
    # On Destroy: the safety net.
    ("""            if (Running == this) Running = null;
            if (song != null) song.Stop();""",
     """            if (Running == this) Running = null;
            // Gone before step 7: the player's own gloves back (after a Game Over nothing comes back: its new run has
            // taken the lent pair off already).
            Gloves.GiveBack(this);
            if (song != null) song.Stop();"""),
])
