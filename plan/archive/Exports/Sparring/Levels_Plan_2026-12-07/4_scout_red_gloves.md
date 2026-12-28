> Reference copy • [Open current project source](../../../../../Exports/Sparring/Levels_Plan_2026-12-07/4_scout_red_gloves.md). If the files differ, use the current source.

# scout:red-gloves (workflow agent result, 2026-12-07, K: PC, read-only agent)

## flow

HOW GLOVES FLOW TODAY (read from Gloves.cs, GlovePickup.cs, GloveKinds.cs, Fist.cs, PlayerLevel.cs, Checkpoints.cs, SaveManager.cs, ReviveActions.cs, PauseMenu.cs, BoxingGate.cs, GateExit.cs and the 2 Game Scene GAMESTAGES YAML)

1. Offer. The Knight's "Hanging Gloves" (GlovePickup.Start) calls Gloves.OfferForThisRun(). That picks a random kind that is not LastRunId and keeps it as Offered for the run, then calls Checkpoints.RunChanged (a save). If the player already wears a pair (a save resumed at the very start), the Knight carries none.

2. Pick up (by touch). GlovePickup.PickUp calls Gloves.PickUp(kind), which sets Offered = kind and calls SetWorn(kind, pickedUp: true, save: true). That runs, in order:
   - PlayerLevel.GlovesChanged(true): ApplyHealth(heal), ApplySpeed, then ApplyUnlocks quietly. Each new unlock goes to TellOnce. About 3 s later PlayerLevel.Update tells it through PunchUnlocked, and LevelUpNotice shows a fly-out card. This happens once per save slot (ShowOnce "GloveNews.<name>"). PlayerLevel.Changed then marks a save.
   - Gloves.Changed: GlovePickup hides any pair still hanging.
   - Checkpoints.RunChanged → Changed → SaveManager.MarkChanged, so a save happens 1.5 s later.
   - Gloves.PickedUp → Fist.OnGlovesPickedUp: both gloves pop onto empty hands for ShowOnPickupSeconds (0.9 s), with the pop sound and puff. Only Fist listens to PickedUp.
   - GlovePickup adds its own pickup sound, a puff, and the "GLOVES!" tutorial once per slot (it pauses the game).

3. Hands. Fist.Update checks Gloves.Worn every frame. When it changes, the fist opens and MakeGlove(kind) runs: it instantiates the L/R prefab and reads the mesh vertices (GloveThumb). The look stays hidden until the fist closes. The glove's colliders are copied onto the fist body as the punch shape. Grip + trigger pops the glove on, and opening the hand pops it away.
   - With no gloves and Need Gloves on, bare fists only tap for 1 with no knock-outs. Fist.Landed still fires, so PumpkinBoxer and BoxerPick still feel bare punches.
   - Fist.EasyFlyingPunches is true when no pair is worn, or when the kind has easyFlyingPunches (Boxing does).

4. Stats.
   - PlayerLevel.RunPoints adds Gloves.PointsFor(stat): +3 to the kind's stat, together with candy points at most 10.
   - UnlockPoints counts the glove points toward the unlock trees.
   - ApplyUnlocks adds Worn.unlocks: Boxing gives Jab, Swing and Uppercut; Throwing gives Explosive 1; Soldier gives Impact 1.
   - All of this is off while StatsDown is true, which is any special stage (Play Bonus Round and Daruma add SpecialStageStats). There the gloves only punch.
   - Gloves.CanPunch decides when punch news can be told.

5. Save. SaveManager.SaveNow calls Checkpoints.ToSaveData, which writes gloves = WornId, glovesOffered = OfferedId and glovesLastRun = LastRunId. While IsDying (revive coins in the air) it writes "", "" and Offered-or-LastRunId instead.
   - Saves happen on MarkChanged, 1.5 s after any Checkpoints, PlayerLevel (EXP), inventory (candies) or ShowOnce change.
   - They also happen at once on a checkpoint, on pause, on app pause, focus loss or quit, on Get a Rest and on Re-Dream, and in StartDying, StopDying and EndRun.

6. Load. SaveManager.Load → Checkpoints.LoadSaveData → Gloves.Load(worn, offered, lastRun). This is a quiet SetWorn (no save, no news), with Offered = worn ?? offered. A save left at CP Boss calls Gloves.NewRun instead.

7. Run end. Checkpoints.StartNewRun calls Gloves.NewRun, which sets LastRunId = Offered.id, Offered = null and Worn = null, quietly. StartNewRun is reached from:
   - TryRevive's game over → EndRun
   - Checkpoint?'s Die() with no checkpoint
   - Re-Dream
   - "clean all" after beating the game
   - the demo
   Reset Progress calls Gloves.Forget.

8. Revive. There is no glove code: the pair stays. TryRevive's StartDying saves the run as lost until the coins land; StopDying saves it back.

9. Gate 2 today has no glove code at all.
   - GAMESTAGES goes Stage 1 - The Start → Clean for Path 2 → Path 2 ON. Its CreateObject makes Boxing_Gate (guid 65dc20a2…) under CurrentlySpawnedStuffs.
   - There is no gate checkpoint (the scene only has CP Bedroom, CP 2.5 - BR, CP LivingRoom, CP Scale LR, CP Rooftop and CP Boss). So Checkpoints.Current is "" for the whole gate, and a save written mid-gate resumes at the run's very start, using the saved gloves.
   - After a win, GateExit takes the gate out of CurrentlySpawnedStuffs and destroys it once the rooftop is up. On a Game Over, GAMESTAGES' Game Over state destroys it, about 4.3 s after TryRevive's EndRun has already started the new run.

## design

DESIGN: LEND THE RED PAIR FOR THE FIGHT, GIVE THE PLAYER'S OWN PAIR BACK AFTER
"Red Gloves" means the Boxing kind (id "Boxing", red, +3 Fist Size, easy flying punches, unlocks Jab, Swing and Uppercut).

Why lend and not keep:
- The user's glove rule (2026-11-12) is that the Knight's random pair is the run's pair, kept until Game Over.
- Keeping the Red pair would take a Throwing or Soldier player's pair for the rest of the run (rooftop tree defence and the boss), along with its unlocks (exploding throws, Impact).
- Gloves.PickUp(Boxing) would also set Offered = Boxing. Then LastRunId becomes Boxing, so the next run's Knight could never carry Boxing, and the IsDying save would write glovesLastRun "Boxing".
- With a loan, everything outside the gate stays exactly as it was.
- Only a player with no gloves loses nothing by keeping them. Ask the user whether that player should keep the Red pair: it is a one-line choice.

1. New static loan state in Gloves: lent, own (what the player wore, or null) and lender (object).
   - Lend(kind, by): if kind is not the pair worn, keep Worn aside (only on the first loan), set lent and lender, then SetWorn(kind, pickedUp: false, save: false). It always raises PickedUp(kind) so the hands show the pair. Returns whether it lent anything.
   - GiveBack(by): only when lent and lender == by. Ends the loan, puts `own` back with a quiet SetWorn, and raises PickedUp(own) if own is not null.
   - EndLoan() is called in ResetStatics, PickUp (a picked-up pair is the player's own), TakeOff, NewRun, Forget and Load.
   - The loan never touches Offered or LastRunId.

2. When in the gate: once only, right as the BOXING GATE card closes, before the chest and the pick heads. The pick's heads and the "FISTS UP!" bell are then done in the Red pair. Never lend per man: a Game Over's new run starts about 4.3 s before GAMESTAGES removes the gate, and a later lend in that window would leak Red gloves into the new run.

3. The visible "receive" moment:
   - The card gets one more line, "Red gloves on for the fight!" (new field glovesLine), only when the pair is new on the player's hands.
   - The moment the card closes, both hands pop the red gloves on for 0.9 s, with the same fwump and puff as a Knight pickup.
   - If the player already wears Boxing, the same pop plays but there is no line and nothing is lent.
   - The lend is quiet: no glove news cards, so the once-per-slot "GloveNews.*" keys are not used up by a loan, and no heal. Jab, Swing and Uppercut unlock silently and work in the ring.

4. Giving back: at step 7 (all pieces taken, just before Gate Exit's fade), GiveBack(this). The player's own pair pops on for 0.9 s; a player with no gloves simply loses the red pair.
   - This is deliberately not on the Super Man's KO frame, which already has a 42-candy fountain, fireworks and +30 EXP; a glove swap costs two prefab instantiations and a mesh vertex read.
   - OnDestroy also calls GiveBack(this) as a safety net.

5. Save safety: Checkpoints.ToSaveData writes Gloves.OwnId instead of WornId. During a loan, OwnId is the player's own id ("" if none).
   - So every mid-gate save (EXP and candies via MarkChanged, pause, app pause or focus, quit, Get a Rest) keeps the player's own pair.
   - Offered and LastRunId are untouched, so glovesOffered and the IsDying branch stay correct.
   - Resuming such a save starts at the run's very start (Current = "") with the player's own pair. The Knight carries none, or this run's pair again if they had none.

6. Game Over or new run during the gate: TryRevive's game over → EndRun → StartNewRun → Gloves.NewRun, which ends the loan, takes the gloves off and sets LastRunId to the Knight's pair (not Boxing). About 4.3 s later GAMESTAGES' Game Over destroys the gate, and its GiveBack(this) does nothing: the loan is over and the lender is cleared. Nothing is restored into the new run.
   - Re-Dream: StartNewRun runs before the reload, so the same applies.
   - Reset Progress: Forget, same.
   - The slot read after the reload: Load ends any loan.

7. Revive: nothing to do. The loan stays through the coins and the get-up. The gate already pauses the man while the player is down. The StartDying save says "no gloves" (a lost run); StopDying saves OwnId again.

8. Quitting mid-gate:
   - Get a Rest: SaveNow writes OwnId, then quits. The GiveBack from OnDestroy during the quit is harmless.
   - Closing the app or the headset pausing it: the last save already has OwnId.
   - Re-Dream starts a new run.

9. Boxing pair already worn: Lend returns false. Nothing is lent and nothing is given back; the hands still show the pair.

10. No gloves worn: the Red pair is lent and own is none. Meanwhile OwnId is "", and at step 7 the player is back to no gloves (see the question to the user above).

11. Special stages: the Boxing_Gate prefab has no SpecialStageStats (0 references to guid 1a6e241a…), so StatsDown is false in the ring. The Red pair's +3 Fist Size (with candies at most 10), the easy flying-punch set, Jab, Swing and Uppercut all count, and Swollen Hand or Triple can come from own points + 3. In real special stages (Play Bonus Round and Daruma) nothing changes: the gloves only punch there. Hot Hands is already off while any PumpkinBoxer runs.

12. Sparring round: unchanged. Only BoxingGate calls Lend; SparringRound, BoxerPick and PumpkinBoxer have no glove calls.

13. Shipping:
   - Code only, in 3 files.
   - The two new BoxingGate fields take their defaults on the existing Boxing_Gate prefab. There are no menu, scene or GAMESTAGES changes.
   - Compile-checked with Unity's Roslyn using scratch copies: Assembly-CSharp, 1748 files, 0 errors. Not play-tested.
   - Play-test plan (Editor, bot profile only):
     a. Throwing worn: after the card, Worn = Boxing, Lent = true, OwnId = Throwing; after SaveNow the slot's checkpoint.gloves is "Throwing"; finish the gate (TestKnockDown x5 plus the Super Man x3, then the pieces) and Worn is Throwing again.
     b. No gloves: OwnId "" during the gate, no gloves after.
     c. Boxing worn: no line on the card, Lent = false.
     d. Game Over mid-gate: right after EndRun, Worn = null, Lent = false, LastRunId = Throwing; after GAMESTAGES' Game Over, still null.
     e. Coins mid-gate: the save during the coin toss has gloves ""; after a clover the save has the player's own pair; Lent is still true.
     f. Re-Dream and Get a Rest mid-gate behave as in point 8.

## code

Compile-checked (Assembly-CSharp, 0 errors). Patched copies: C:\Users\Admin\AppData\Local\Temp\claude\s\716804502928\scratchpad\design\src\ (anchor-based applier: ...\design\make_edits.py; checker: ...\design\csc_check_swap.py).

===== Assets/Scripts/Combat/Gloves.cs =====
@@ class summary, after "A save from before the gloves has none: ... (user, 2026-11-12)."
+    /// A pair can also be lent for a while (Lend, Give Back): the Boxing Gate puts the Red (Boxing) pair on for its fight
+    /// and gives the player's own (or none) back after (user, 2026-12-07: in gate 2 the player always boxes in the Red
+    /// gloves). Meanwhile the save keeps the player's own pair (Own Id), and a new run, the save read or a pair picked up
+    /// ends the loan, so a lent pair never outlives the gate.
@@ after: public static string LastRunId { get; private set; } = "";
+        // A pair lent for a while (Lend: the Boxing Gate's Red gloves): whether one is, what the player wore before it
+        // (null: none) and who lent it (only they give it back).
+        private static bool lent;
+        private static GloveKinds.Kind own;
+        private static object lender;
@@ after: public static string OfferedId => ...;
+        /// <summary>Whether the pair worn now is only lent (Lend), e.g. the Boxing Gate's Red gloves.</summary>
+        public static bool Lent => lent;
+
+        /// <summary>
+        /// The Id of the player's own pair ("" = none): the one worn, or while a pair is lent the one they wore before.
+        /// The save keeps this one (Checkpoints), so a save written during a loan never keeps the lent pair.
+        /// </summary>
+        public static string OwnId => lent ? (own != null ? own.id : "") : WornId;
@@ PickedUp doc becomes:
+        /// <summary>
+        /// A pair was just put on (picked up, lent or given back; not read from the save): the hands show them for a moment.
+        /// </summary>
@@ ResetStatics, after LastRunId = "";
+            EndLoan();
@@ PickUp, after: if (kind == null || kind == Worn) return;
+            // Picked up, a pair is the player's own: a loan under way is over (nothing is given back).
+            EndLoan();
@@ TakeOff, first line:
+            EndLoan();
@@ NewRun (doc + body):
+        /// <summary>
+        /// A new run (Checkpoints.StartNewRun): the gloves come off, and the next Knight carries a new pair. A pair only
+        /// lent comes off with them, and the loan is over: nothing is given back into the new run (Give Back).
+        /// </summary>
         public static void NewRun()
         {
             if (Offered != null) LastRunId = Offered.id;
             Offered = null;
+            EndLoan();
             SetWorn(null, false, false);
         }
@@ Forget, before SetWorn(null, false, false):
+            EndLoan();
@@ Load, first line:
+            EndLoan();
@@ new methods, just above "// Picked Up (a pair just picked up): ..." (SetWorn):
+        /// <summary>
+        /// Puts this pair on for a while (the Boxing Gate's Red gloves, user 2026-12-07): what the player wears now (or
+        /// none) is kept aside until By gives it back (Give Back). Quiet: no level-up news, no save of its own (a save
+        /// meanwhile keeps the player's own pair, Own Id); its points and what it unlocks count while it's worn, as any
+        /// pair's (not in a special stage). Both hands show it for a moment, as when a pair is picked up, also when it's
+        /// the pair worn already (then nothing is lent). True if it was lent.
+        /// </summary>
+        public static bool Lend(GloveKinds.Kind kind, object by)
+        {
+            if (kind == null || by == null) return false;
+            bool swap = kind != Worn;
+            if (swap)
+            {
+                // The player's own pair aside (a second loan keeps the first one's).
+                if (!lent) own = Worn;
+                lent = true;
+                lender = by;
+                SetWorn(kind, false, false);
+            }
+            PickedUp?.Invoke(kind);
+            return swap;
+        }
+
+        /// <summary>
+        /// Gives back what the player wore before By's loan (Lend; none if they wore none), shown on the hands for a
+        /// moment. Nothing if By lent nothing, or the loan is over already: a new run, the save read or a pair picked up
+        /// ended it (so nothing comes back into a new run).
+        /// </summary>
+        public static void GiveBack(object by)
+        {
+            if (!lent || by == null || lender != by) return;
+            var mine = own;
+            EndLoan();
+            SetWorn(mine, false, false);
+            if (mine != null) PickedUp?.Invoke(mine);
+        }
+
+        // No pair lent any more: what's worn now is the player's own.
+        private static void EndLoan()
+        {
+            lent = false;
+            own = null;
+            lender = null;
+        }

===== Assets/Scripts/Save/Checkpoints.cs (ToSaveData, normal branch; the IsDying branch stays) =====
-                gloves = Game.Combat.Gloves.WornId,
+                // The player's own pair, never one only lent (the Boxing Gate's Red gloves: Gloves.Lend).
+                gloves = Game.Combat.Gloves.OwnId,

===== Assets/Scripts/Gates/BoxingGate.cs =====
@@ class summary, before "The men's punches take HEALTH here ..."
+    /// The player boxes in the Red (Boxing) gloves (user, 2026-12-07: "In gate 2, Player will always recieve the Red
+    /// Gloves to fight"): lent as the card goes (Gloves.Lend; both hands show them for a moment), the player's own pair, or
+    /// none, back once the pieces are taken (Gloves.Give Back). The save keeps their own pair meanwhile, and a Game Over's
+    /// new run takes the lent pair off with everything else.
@@ fields, after: [SerializeField] private AudioClip riseSound;
+        [Header("The Red gloves")]
+        [Tooltip("The pair the player fights in, by its Glove Kinds Id (Boxing: the red ones). Lent as the card goes (both " +
+                 "hands show it for a moment); the player's own pair, or none, comes back once the pieces are taken. The " +
+                 "save keeps their own meanwhile. Empty: they fight in their own.")]
+        [SerializeField] private string fightGloves = "Boxing";
+        [Tooltip("Under the card when the player gets them (not when they wear them already). Empty: nothing.")]
+        [SerializeField] private string glovesLine = "Red gloves on for the fight!";
@@ OnDestroy, after: if (Running == this) Running = null;
+            // Gone before step 7: the player's own gloves back (after a Game Over nothing comes back: its new run has
+            // taken the lent pair off already).
+            Gloves.GiveBack(this);
@@ Run(), step 1 becomes:
            // 1. The card, after the stage's other notices (GAMESTAGES' WORKING SITE comes 1.5 s in); it says so when the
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
                string line = newGloves && !string.IsNullOrEmpty(glovesLine) ? cardLine + "\n" + glovesLine : cardLine;
                notice.Show(new[] { new Menus.TutorialNotice.Page(cardTitle, line, null) });
                yield return null;
                while (NoticeUp()) yield return null;
            }
            // As the card goes, the Red gloves go on for the fight (both hands show them for a moment); the player's own
            // pair waits until step 7.
            if (red != null) Gloves.Lend(red, this);
@@ Run(), step 7 becomes:
            // 7. Out: the player's own gloves back (none if they had none; shown on the hands for a moment), the seal will
            // show these pieces, and Gate Exit takes the player to the rooftop.
            Now = Step.Exit;
            Gloves.GiveBack(this);
            HutongGames.PlayMaker.Actions.SeedsIntoSoil.GatePieces = PiecesToWin;   // (unchanged from here)

## risks

- If the one-line Checkpoints.ToSaveData change (OwnId instead of WornId) is left out, any save written mid-gate keeps 'Boxing'. A quit or crash mid-gate would then make the Red pair the player's own and lose their Throwing or Soldier pair. Test that the slot's checkpoint.gloves holds the player's own pair while Gloves.Lent is true.
- Do not lend with Gloves.PickUp. It sets Offered = Boxing, so the next run's LastRunId becomes Boxing and that Knight can never carry Boxing. The IsDying save would also write glovesLastRun 'Boxing', and the player's own pair would be overwritten.
- The lend must stay a one-off when the card closes. EndRun's new run starts about 4.3 s before GAMESTAGES' Game Over destroys the gate. A lend done per man or per fight in that window would carry Red gloves into the new run. GiveBack is keyed by lender, and NewRun ends the loan, so the OnDestroy call does nothing after a Game Over.
- Throwing and Soldier players lose their pair's points and unlocks (exploding throws, Impact) for the whole gate. This is by design; the card line says so, and the pair comes back at step 7.
- A player with no gloves goes back to no gloves at step 7. Ask the user whether that player should keep the Red pair instead: a gift costs them nothing, and it is a one-line change (end the loan without restoring when own is null).
- The player's Red gloves sit next to the men's red-orange tell glows (Easy 1/0.42/0.02, Hard 1/0.16/0, Devil 1/0.02/0). HotHands already refuses red hands during boxer fights because they would look like the man's tells. The player's gloves are matte and near the face, so it is probably fine, but check in the headset, especially with the new orange gloves for the men from the look job in this same request.
- Gloves.PickedUp now also fires for a loan and a give-back. Only Fist listens today (the 0.9 s pop show). Any future listener that means 'a real pickup' must check Gloves.Lent.
- When the Red pair goes on, GlovePickup hides the Knight's untaken pair, and it does not come back after the give-back. This is harmless: the Knight cannot be reached again in that run, and a new run spawns a new Knight.
- Each glove swap costs 2 prefab instantiations plus a mesh vertex read per hand, which allocates garbage, the same as any pickup. Both swaps are at calm moments (after the card, after the pieces), not on the Super Man's KO frame.
- The two new serialized fields (fightGloves, glovesLine) take their script defaults on the existing Boxing_Gate prefab. Changing the wording means editing the prefab's Boxing Gate component. No menu, scene or GAMESTAGES change is needed.
- BoxingGate.cs is untracked in git (a new file), so there is no history to restore from: back it up before editing. Other jobs in this request (PumpkinBoxer AI, the men's gloves) may also edit BoxingGate.cs or PumpkinBoxer.cs. Apply by anchor text, re-run the compile check after merging, and never edit .cs files during Play.
- So far this is compile-checked only (Assembly-CSharp, 1748 files, 0 errors, using the scratch copies). It is not play-tested or headset-tested. Play tests must use the bot or throwaway save profile, because all 3 save slots are the user's real saves.

