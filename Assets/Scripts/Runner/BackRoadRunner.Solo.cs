using System.Collections;
using System.Collections.Generic;
using Clover429;
using Game.Adventure;
using Game.Coins;
using Game.Dreamland;
using Game.Locomotion;
using Game.Menus;
using Game.Saving;
using Game.Story;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Runner
{
    /// <summary>
    /// The back road by itself (docs/429-All-Gates-and-Runner.md section 6, 2026-12-25; Gate Games' Road switch). It needs no
    /// seal, key or Fairy, and it changes nothing on the start rooftop:
    /// - A trail of candies and a running Knight show the way down the south arm. The road rolls out as before, to look at; a
    ///   gold line on it starts the run. Back on the rooftop before the line: the wall stands again.
    /// - The giant comes down in the arm, not on the Fairy. The catch: he hops over the player's head and laughs in front of them.
    /// - Then how far, the coins, RETRY (at once, from the line) or HOME (the arm, the story where it was).
    /// - The pause menu: Finish the Run (its results and coins), or Leave the Run (neither).
    /// Scores, records and the little EXP count as before. Coins go by the metres the player really steered through.
    /// </summary>
    public partial class BackRoadRunner
    {
        [System.Serializable]
        public class SoloRules
        {
            [Tooltip("The gold line the run starts at, metres down the road.")]
            [Min(0.2f)] public float line = 1.2f;
            [Tooltip("He lands this far in front of the player.")]
            [Min(3f)] public float lands = 5f;
            [Tooltip("Seconds from the catch to the results.")]
            [Min(0f)] public float resultsAfter = 2.2f;
            [Header("Coins: only metres the player played for")]
            [Tooltip("The road in parts of this many metres: one counts when, in it, the player went this far to the side ...")]
            [Min(5f)] public float part = 50f;
            [Min(0.05f)] public float steer = 0.35f;
            [Tooltip("... or ran this many seconds faster than the road carries them.")]
            [Min(0.1f)] public float runs = 1f;
            [Header("The way in")]
            [Tooltip("The sign and the candies on the arm. Off (user 2026-12-26: \"that is for a surprise, for anyone who wandering " +
                     "around and maybe find it\"): nothing points at the road. The best runs still show after the first run.")]
            public bool invite;
            [Tooltip("The running Knight on the sign: its pictures one after the other, so many a second.")]
            public Sprite[] knight = System.Array.Empty<Sprite>();
            [Min(1f)] public float knightSpeed = 6f;
            [Tooltip("Candies on the way down the arm, and how fast they go (metres a second).")]
            [Range(0, 16)] public int trail = 9;
            [Min(0f)] public float trailSpeed = 1.8f;
        }

        private static readonly Color Gold = new(1f, 0.78f, 0.2f);
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private bool solo, finishing, carriedAside, running, settled, leaving;
        // Retry: the road closes and opens again in one go. Simulated: a test button opened it (Test: Open Now).
        private bool retrying, simulated;
        private CloverWallet.Receipt paid;
        private readonly DreamSuspend asleep = new();
        private readonly HashSet<int> played = new();
        private CloverWallet.Ticket ticket;
        private float healthWas, lastX, side, sideLeast, sideMost, ownSeconds;
        private int partNow, coinsAt = -1;
        private string coinsLine = "";
        private Transform line;
        private ChoiceBoard results;
        private PauseMenu menu;
        private Button finishButton, leaveButton;

        private static SoloRules Rules => GateGameSettings.I.backRoad;
        private static float StartLine => Rules.line;

        /// <summary>A run by itself is on, or its results are up.</summary>
        public bool Solo => solo && phase is Phase.Chasing or Phase.Caught;
        public ChoiceBoard Results_ => results;

        /// <summary>The metres that count for coins: the parts of the road the player played through.</summary>
        public int Earned
        {
            get
            {
                float part = Rules.part, sum = 0f;
                foreach (int p in played) sum += Mathf.Clamp(bestS - p * part, 0f, part);
                return Mathf.Min(Metres, Mathf.FloorToInt(sum + 0.01f));
            }
        }

        // ---------- the way in ----------

        // The sign on the arm: a Knight who runs, and the candies that go down the path.
        private bool SoloInvite(Transform sign, TextMeshPro label)
        {
            if (!GateGameSettings.Road) return false;
            if (CloverLook.On) CloverLook.Dress(label, true, CloverLook.Gold);
            label.text = "<size=145%><b>ENDLESS RUN</b></size>\nTHE BACK ROAD";
            label.margin = new Vector4(0f, 0.07f, 0f, 0f);   // (clear of the clover on the top edge)
            var invite = sign.gameObject.AddComponent<RoadInvite>();
            invite.Make(transform, Rules, candies, candyScale, new Vector3(0f, 0.65f, armMouthZ - 1.5f), new Vector3(0f, 0.65f, roadStart.z + 1.5f));
            return true;
        }

        // The arm's two boards on an emerald panel, in the Knight's letters (the entrance is a copy of the best runs' one).
        private void KnightBoard()
        {
            if (!GateGameSettings.Road || !CloverLook.On) return;
            var plain = boardRoot.Find("Back");
            if (plain != null) plain.gameObject.SetActive(false);
            var panel = WorldUI.CreatePanel("Knight Back", 1.96f / 0.0025f, 1.5f / 0.0025f, 0.0025f, Color.clear);
            panel.SetParent(boardRoot, false);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.localPosition = new Vector3(0f, 0f, 0.02f);
            panel.localRotation = Quaternion.identity;
            CloverLook.Panel(panel, true, 34f, 92f);
            foreach (var g in panel.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            CloverLook.Dress(boardText, false, CloverLook.Ivory);
            boardText.sortingOrder = 1;
        }

        private static string BoardTitle => GateGameSettings.Road && CloverLook.On
            ? "<size=140%><color=#FFD34D><b>BACK ROAD: BEST RUNS</b></color></size>\n" : "<size=140%><b>BACK ROAD - BEST RUNS</b></size>\n";

        // The line the run starts at, on the road that has just rolled out.
        private void SoloLine()
        {
            line = new GameObject("Start Line").transform;
            line.SetParent(road.transform, false);
            line.localPosition = new Vector3(0f, 0.03f, StartLine);
            var strip = new GameObject("Strip");
            strip.transform.SetParent(line, false);
            strip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            strip.transform.localScale = new Vector3(roadWidth, 0.28f, 1f);
            strip.AddComponent<MeshFilter>().sharedMesh = QuadMesh();
            var look = strip.AddComponent<MeshRenderer>();
            look.sharedMaterial = GateGameSettings.I.valley.lines != null ? GateGameSettings.I.valley.lines : roadLights;
            look.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, Gold);
            look.SetPropertyBlock(block);
            var go = new GameObject("Word");
            go.transform.SetParent(line, false);
            go.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            var word = go.AddComponent<TextMeshPro>();
            if (milestoneFont != null) word.font = milestoneFont;
            word.alignment = TextAlignmentOptions.Center;
            word.textWrappingMode = TextWrappingModes.NoWrap;
            word.fontStyle = FontStyles.Bold;
            word.fontSize = 5f;
            word.color = Gold;
            KnightSkin.Letters(word);
            word.rectTransform.sizeDelta = new Vector2(6f, 1f);
            word.text = "START";
        }

        // ---------- the run ----------

        private void SoloBegin()
        {
            if (line != null) Destroy(line.gameObject);
            running = true;
            settled = finishing = false;
            played.Clear();
            partNow = 0;
            coinsAt = -1;
            side = sideLeast = sideMost = ownSeconds = 0f;
            lastX = road.transform.InverseTransformPoint(HeadPosition).x;
            ticket = CoinDesk.Open();
            // Nothing on the rooftop moves on meanwhile: the start pumpkin's 5-minute wait, and the player's health.
            foreach (var fsm in FindObjectsByType<PlayMakerFSM>(FindObjectsSortMode.None))
                if (fsm.FsmName == "Wait and Transform") asleep.Off(fsm);
            PlayerBoosts.TryGetHealth(out healthWas);
            mine.Clear();
            mine.AddRange(FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None));
            PauseMenu.PauseChanged -= OnSoloPause;
            PauseMenu.PauseChanged += OnSoloPause;
        }

        private void SoloTick(Vector3 head, float dt)
        {
            if (!running) return;
            if (!Checkpoints.IsDying && PlayerBoosts.TryGetHealth(out float health) && health > 0f && health < healthWas) PlayerBoosts.SetHealth(healthWas);
            if (phase != Phase.Chasing || road == null || dt <= 0f) return;
            // Steering is going aside by themselves (not round a barrel, that's the road's doing); swaying isn't.
            float x = road.transform.InverseTransformPoint(head).x, went = x - lastX;
            lastX = x;
            int part = Mathf.FloorToInt(bestS / Rules.part);
            if (part != partNow)
            {
                partNow = part;
                sideLeast = sideMost = side = ownSeconds = 0f;
            }
            if (!carriedAside && Mathf.Abs(went) < 0.5f)
            {
                side += went;
                sideLeast = Mathf.Min(sideLeast, side);
                sideMost = Mathf.Max(sideMost, side);
            }
            if (Progress - CarryNow > 0.4f) ownSeconds += dt;
            if (sideMost - sideLeast >= Rules.steer || ownSeconds >= Rules.runs) played.Add(part);
        }

        // By itself the run counts on a small Knight board just over the heart, instead of the plain words: the metres, and one
        // line. Nothing new is made while they stay the same.
        private GameHud count;
        private int lineCoins = -1, lineNext = -1;
        private string lineWords = "";

        private bool KnightHud()
        {
            if (!solo || !CloverLook.On) return false;
            if (hud.text.Length > 0) hud.text = "";
            if (phase != Phase.Chasing)
            {
                if (count != null) count.Close();
                count = null;
                return true;
            }
            if (count == null)
            {
                count = GameHud.Open("BACK ROAD", "METRES", null, false, 1, heartHud != null ? 0.24f : 1f);
                count.On(hudRoot, heartHud != null);
                if (riddles != null) count.Picture(null);   // (made now, not in the middle of the run)
            }
            count.Count(Metres);
            bool start = Time.time - chaseStart < 2.5f || (roaredAt >= 0f && Time.time - roaredAt < 2.5f);
            count.Title(start ? "RUN!" : "BACK ROAD");
            // A riddle's shield or magnet: its picture and seconds, no words.
            int left = 0;
            var prize = extras != null ? extras.Prize(out left) : null;
            if (riddles != null) count.Picture(prize);
            if (prize != null)
            {
                count.Say(Seconds(left));
                return true;
            }
            string help = extras != null ? extras.Line : "";
            count.Say(string.IsNullOrEmpty(help) ? CoinWords() : help.Trim());
            return true;
        }

        private static readonly string[] seconds = new string[100];

        private static string Seconds(int left)
        {
            left = Mathf.Clamp(left, 0, seconds.Length - 1);
            return seconds[left] ??= left.ToString();
        }

        private string CoinWords()
        {
            var set = CoinSettings.I;
            if (set == null || !set.Pays(CoinGame.Road)) return "";
            int metres = Earned;
            if (metres == coinsAt) return lineWords;
            coinsAt = metres;
            int has = CoinMath.RoadCoins(set, metres);
            var (next, coins) = CoinMath.NextMark(set, metres);
            if (has != lineCoins || next != lineNext) lineWords = has > 0 ? $"{has} COINS · {coins} AT {next} m" : $"{coins} COINS AT {next} m";
            (lineCoins, lineNext) = (has, next);
            return lineWords;
        }

        // On the score by the heart: the coins the run has, and the next mark.
        private string SoloLineOfCoins()
        {
            var set = CoinSettings.I;
            if (!solo || set == null || !set.Pays(CoinGame.Road)) return "";
            int metres = Earned;
            if (metres == coinsAt) return coinsLine;
            coinsAt = metres;
            var (next, coins) = CoinMath.NextMark(set, metres);
            return coinsLine = $"\nCOINS {CoinMath.RoadCoins(set, metres)}   {next} m: {coins}";
        }

        // ---------- its end ----------

        /// <summary>The player has had enough: the run's results and coins, as after a catch.</summary>
        public void Finish()
        {
            if (!solo || phase != Phase.Chasing || leaving) return;
            finishing = true;
            Catch();
        }

        /// <summary>Home without a word: no score, no coins.</summary>
        public void LeaveRun()
        {
            if (!solo || leaving || phase is not (Phase.Chasing or Phase.Caught)) return;
            if (phase == Phase.Chasing)
            {
                if (extras != null) extras.Stop();
                Game.Bonus.StageLog.End("left");
            }
            StartCoroutine(Away(false));
        }

        private void SoloCaught(bool helped, int furthest)
        {
            settled = true;
            var claim = CoinClaim.Road(Metres, Earned, true);
            claim.mode = finishing ? CoinClaim.Stopped : CoinClaim.Caught;
            claim.solo = true;
            claim.simulated = simulated && !SaveManager.Profile.StartsWith("_");   // (the test profiles may)
            claim.active = claim.wall = Time.time - chaseStart;
            paid = CoinDesk.Settle(ticket, claim);
            if (giant != null)
            {
                var front = road.transform.InverseTransformPoint(PlayerFeet);
                giant.HopOver(road.transform.TransformPoint(new Vector3(0f, 0f, front.z + Rules.lands)));
            }
            if (rumbleSource != null) rumbleSource.volume = 0f;
            StartCoroutine(SoloResults(helped, furthest));
        }

        private IEnumerator SoloResults(bool helped, int furthest)
        {
            yield return new WaitForSeconds(Rules.resultsAfter);
            while (PauseMenu.IsPaused) yield return null;
            if (phase != Phase.Caught || leaving) yield break;
            string far = Metres > furthest ? "FURTHEST YET!" : $"Best {furthest} m";
            string place = finalPlace == 0 && !helped ? "   NEW BEST!" : "";
            string next = RunnerExtras.NextScenery(Metres);
            string words = $"{Metres} METRES   {far}\n{picked} candies   Score {finalScore}{place}" + (next.Length > 0 ? "\nNext: " + next : "");
            bool row = EnduranceRow.For(paid);
            results = ChoiceBoard.Open(finishing ? "RUN FINISHED" : "CAUGHT!", words, new[]
            {
                new ChoiceBoard.Choice { id = "retry", title = "RETRY", line = "From the line." },
                new ChoiceBoard.Choice { id = "home", title = "HOME", small = true },
            }, id =>
            {
                if (!leaving) StartCoroutine(Away(id == "retry"));
                return true;
            }, null, row ? EnduranceRow.High : 0f);
            if (row) EnduranceRow.Put(results, paid);
        }

        // RETRY: the same road from the line, everything of the last run gone. HOME: in the arm, looking at the rooftop.
        private IEnumerator Away(bool again)
        {
            leaving = true;
            PauseMenu.BlockOpening(this);
            var fade = HeadsetFade.Find();
            if (fade != null)
            {
                fade.FadeOut(0.3f);
                yield return new WaitForSeconds(0.4f);
            }
            if (giant != null) Destroy(giant.gameObject);
            giant = null;
            BringBack();
            retrying = again;   // (not a moment of the Adventure's walking speed in between)
            Again();
            retrying = false;
            if (again && Available())
            {
                StartOfTheRoad(out var at, out var outward);
                DreamTravel.Place(origin, at + outward * (StartLine + 0.3f), Quaternion.LookRotation(outward).eulerAngles.y);
                Open();
                Drop();
                Sink();
            }
            else
            {
                Endurance.LetGo(this);
                var back = transform.TransformPoint(new Vector3(0f, roadStart.y, openAtZ + 5f));
                DreamTravel.Place(origin, back, Quaternion.LookRotation(transform.TransformDirection(-roadOutward)).eulerAngles.y);
            }
            hasLast = false;
            velocity = Vector3.zero;
            yield return null;
            yield return null;
            if (fade != null) fade.FadeIn(0.4f);
            PauseMenu.AllowOpening(this);
            leaving = false;
        }

        // What was there before the run and was let go of on the road: the road goes, so it lies in the arm again.
        private readonly List<XRGrabInteractable> mine = new();

        private void BringBack()
        {
            int n = 0;
            foreach (var thing in mine)
            {
                if (thing == null || !thing.gameObject.activeInHierarchy || thing.isSelected) continue;
                if (road != null && thing.transform.IsChildOf(road.transform)) continue;
                if (transform.InverseTransformPoint(thing.transform.position).z > armMouthZ) continue;
                var at = transform.TransformPoint(new Vector3((n % 3 - 1) * 0.5f, roadStart.y + 0.4f, openAtZ + 3f - n / 3 * 0.4f));
                n++;
                thing.transform.position = at;
                if (!thing.TryGetComponent(out Rigidbody body)) continue;
                body.position = at;
                if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
            }
        }

        // Whatever way it ended: the rooftop and the player as they were.
        private void SoloOver()
        {
            PauseMenu.PauseChanged -= OnSoloPause;
            if (count != null) count.Close();
            count = null;
            if (finishButton != null) Destroy(finishButton.gameObject);
            if (leaveButton != null) Destroy(leaveButton.gameObject);
            if (results != null) results.Close();
            results = null;
            if (!running)
            {
                solo = false;
                return;
            }
            running = solo = finishing = false;
            mine.Clear();
            asleep.Restore();
            if (!settled) CoinLog.Left("Back Road", Time.time - chaseStart);
            if (!Checkpoints.IsDying && PlayerBoosts.TryGetHealth(out float health) && health > 0f && health < healthWas) PlayerBoosts.SetHealth(healthWas);
        }

        // The little EXP of the last run. Not before the first meeting: any EXP counts as having met the Fairy (Story Start).
        private static void PayExp()
        {
            if (pendingExp <= 0 || pendingSlot != SaveManager.CurrentSlot || !SaveManager.IsLoaded || Game.Bonus.Practice.On) return;
            if (StoryStart.Current == StoryStart.Mode.FirstMeeting) return;
            Game.Leveling.PlayerLevel.AddExp(pendingExp);
            Debug.Log($"[Back Road] +{pendingExp} EXP for the last run.");
            pendingExp = 0;
        }

        // ---------- the pause menu ----------

        private void OnSoloPause()
        {
            bool show = PauseMenu.IsPaused && solo && phase == Phase.Chasing && !leaving;
            if (show && finishButton == null)
            {
                menu = FindAnyObjectByType<PauseMenu>(FindObjectsInactive.Include);
                if (menu != null)
                {
                    finishButton = menu.ExtraButton("Finish the Run", new Color(0.2f, 0.55f, 0.3f, 1f), () => FromMenu(Finish));
                    leaveButton = menu.ExtraButton("Leave the Run", new Color(0.8f, 0.3f, 0.25f, 1f), () => FromMenu(LeaveRun));
                    if (leaveButton != null) ((RectTransform)leaveButton.transform).anchoredPosition = new Vector2(0f, -84f);
                }
            }
            if (finishButton != null) finishButton.gameObject.SetActive(show);
            if (leaveButton != null) leaveButton.gameObject.SetActive(show);
        }

        private void FromMenu(System.Action what)
        {
            if (menu != null) menu.Resume();
            what();
        }
    }

    /// <summary>The way into the back road, on its sign (it goes on and off with it): candies on their way down the arm, and a
    /// Knight who runs. Only looks: nothing here can be picked up.</summary>
    public class RoadInvite : MonoBehaviour
    {
        private Transform roof;
        private BackRoadRunner.SoloRules rules;
        private SpriteRenderer knight;
        private Transform[] trail;
        private Vector3 from, to;
        private float size;

        public void Make(Transform rooftop, BackRoadRunner.SoloRules set, RunnerRoad.CandyLook[] looks, float scale, Vector3 start, Vector3 end)
        {
            (roof, rules, size, from, to) = (rooftop, set, scale, start, end);
            if (set.knight.Length > 0 && set.knight[0] != null)
            {
                var go = new GameObject("Running Knight");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, -0.26f, -0.01f);
                knight = go.AddComponent<SpriteRenderer>();
                knight.sortingOrder = 1;
                knight.sprite = set.knight[0];
                go.transform.localScale = Vector3.one * (0.82f / Mathf.Max(0.01f, set.knight[0].bounds.size.y));
            }
            trail = new Transform[looks != null && looks.Length > 0 ? set.trail : 0];
            for (int i = 0; i < trail.Length; i++)
            {
                var look = looks[i % looks.Length];
                var go = new GameObject("Trail Candy");
                trail[i] = go.transform;
                trail[i].SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = look.mesh;
                var shown = go.AddComponent<MeshRenderer>();
                shown.sharedMaterials = look.materials;
                shown.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void Update()
        {
            if (roof == null) return;
            if (knight != null) knight.sprite = rules.knight[(int)(Time.time * rules.knightSpeed) % rules.knight.Length];
            float way = Mathf.Max(1f, Vector3.Distance(from, to));
            for (int i = 0; i < trail.Length; i++)
            {
                float u = Mathf.Repeat(Time.time * rules.trailSpeed / way + (float)i / trail.Length, 1f);
                var at = Vector3.Lerp(from, to, u);
                at.x += 0.9f * Mathf.Sin(u * 9f);
                at.y += 0.12f * Mathf.Sin(Time.time * 3f + i);
                trail[i].SetPositionAndRotation(roof.TransformPoint(at), Quaternion.Euler(0f, Time.time * 90f + i * 40f, 0f));
                trail[i].localScale = Vector3.one * (size * Mathf.Clamp01(Mathf.Min(u, 1f - u) * 12f));
            }
        }
    }
}
