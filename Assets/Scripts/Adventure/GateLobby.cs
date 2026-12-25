using System;
using System.Linq;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The little corner round a gate's Free Play board (docs/429-Adventure-and-Gates.md §6): a shelf with a pumpkin for each of
    /// the gate's games (gold, silver, bronze, or dark while there's no medal), a pan to bang on for the last game again, and a
    /// few of the gate's own things. It's there only while the board is, made of looks alone: no script of theirs, no collider
    /// but the pan's.
    /// </summary>
    public class GateLobby : MonoBehaviour
    {
        public static GateLobby Current { get; private set; }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private ChoiceBoard board;
        private Action bang;
        private Transform pan;
        private int gate;
        private float swing, swingSpeed, ready;

        /// <summary>For tests: how many cups stand on the shelf, how many of them are won, how many things stand about.</summary>
        public int Cups { get; private set; }
        public int Won { get; private set; }
        public int Props { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>
        /// Puts it round a board that just opened, in front of the player. Bang: what the pan does (null: no pan). The gate's
        /// next board in its place takes it over as it stands.
        /// </summary>
        public static void Open(int gate, ChoiceBoard at, string panSays, Action bang)
        {
            var set = AdventureSettings.I.games;
            if (!set.lobby || at == null || Camera.main == null) return;
            if (Current != null)
            {
                if (Current.gate == gate)
                {
                    Current.board = at;
                    Current.bang = bang;
                    return;
                }
                Destroy(Current.gameObject);
            }
            var head = Camera.main.transform;
            var ahead = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(head.up, Vector3.up);
            var rig = head.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            var foot = new Vector3(head.position.x, rig != null ? rig.transform.position.y : head.position.y - 1.6f, head.position.z);
            var lobby = new GameObject("Gate Lobby").AddComponent<GateLobby>();
            lobby.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(ahead));
            Current = lobby;
            lobby.gate = gate;
            lobby.board = at;
            lobby.bang = bang;
            lobby.Dress(set);
            lobby.Shelf(set);
            lobby.Pan(set, panSays);
        }

        private void Dress(AdventureSettings.Games set)
        {
            foreach (var p in set.props)
            {
                if (p == null || p.look == null || p.gate != gate) continue;
                var spot = transform.TransformPoint(p.at);
                // (Over the rooftop's edge there's nothing to stand on.)
                if (p.at.y < 0.05f && !Physics.Raycast(spot + Vector3.up * 0.8f, Vector3.down, 1.6f, LayerMask.GetMask("Teleport"), QueryTriggerInteraction.Collide)) continue;
                var look = ModelLook.Make(p.look, transform, p.size, true);
                if (look == null) continue;
                look.Turn = 0f;
                look.transform.SetPositionAndRotation(spot, transform.rotation * Quaternion.Euler(0f, p.turn, 0f));
                Props++;
            }
        }

        // The shelf, to the left: one cup for each game with a medal to win.
        private void Shelf(AdventureSettings.Games set)
        {
            var games = AdventureSettings.I.gates.For(gate).Where(a => a.medals != Vector3Int.zero).Take(8).ToList();
            if (set.cup == null || games.Count == 0) return;
            float across = set.shelfSize;
            var at = transform.TransformPoint(new Vector3(-1.15f, 1.02f, 0.75f));
            var face = Quaternion.LookRotation(Vector3.ProjectOnPlane(at - transform.position, Vector3.up));
            var shelf = ModelLook.Make(set.shelf, transform, across);
            if (shelf != null)
            {
                shelf.Turn = 0f;
                shelf.transform.SetPositionAndRotation(at, face * Quaternion.Euler(0f, set.shelfTurn, 0f));
                foreach (var r in shelf.GetComponentsInChildren<Renderer>()) at.y = Mathf.Max(at.y, r.bounds.max.y);
            }
            float step = across * 0.86f / games.Count;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < games.Count; i++)
            {
                int medal = FreePlayBests.BestMedal(games[i]);
                var cup = ModelLook.Make(set.cup, transform, Mathf.Min(step * 0.92f, 0.17f), true);
                if (cup == null) continue;
                cup.Turn = medal > 0 ? 30f : 0f;
                cup.transform.SetPositionAndRotation(at + face * Vector3.right * ((i - (games.Count - 1) * 0.5f) * step), face * Quaternion.Euler(0f, 180f, 0f));
                block.SetColor(BaseColor, medal == 3 ? set.gold : medal == 2 ? set.silver : medal == 1 ? set.bronze : set.noMedal);
                foreach (var r in cup.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
                Cups++;
                if (medal > 0) Won++;
            }
        }

        // The pan, to the right, on a string: a bang is the last game again.
        private void Pan(AdventureSettings.Games set, string says)
        {
            if (bang == null || set.pan == null) return;
            pan = new GameObject("Pan").transform;
            pan.SetParent(transform, false);
            pan.localPosition = new Vector3(0.66f, 1.62f, 0.42f);
            var look = ModelLook.Make(set.pan, pan, 0.42f);
            if (look == null) return;
            look.Turn = 0f;
            look.transform.localPosition = Vector3.down * 0.3f;
            look.transform.localRotation = Quaternion.Euler(set.panTurn);
            var ball = new GameObject("Pan Hits");
            ball.transform.SetParent(pan, false);
            ball.transform.localPosition = Vector3.down * 0.36f;
            HitTarget.Make(ball, OnBang, 0.13f, Vector3.zero);
            var label = WorldUI.CreatePanel("Says", 260f, 60f, 0.0011f, Clover429.CloverLook.On ? Color.clear : new Color(0.1f, 0.08f, 0.16f, 0.9f));
            label.SetParent(transform, false);
            label.localPosition = new Vector3(0.66f, 0.98f, 0.45f);
            label.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(label.position - transform.position, Vector3.up));
            ready = Time.unscaledTime + 1f;
            if (Clover429.CloverLook.On)
            {
                Clover429.CloverLook.Panel(label, false, 16f);
                Clover429.CloverLook.Stretch(Clover429.CloverLook.Text("Text", label, says, true, 26f, 12f, Clover429.CloverLook.Gold).rectTransform, 14f);
                return;
            }
            var text = WorldUI.CreateText("Text", label, says, 26f, TMPro.FontStyles.Bold, TMPro.TextAlignmentOptions.Center, Color.white, null);
            WorldUI.Stretch(text.rectTransform);
            text.enableAutoSizing = true;
            text.fontSizeMin = 12f;
            text.fontSizeMax = 26f;
        }

        private void OnBang(HitTarget.Hit h) => Bang();

        /// <summary>The pan was hit (tests call it too). False: it does nothing now.</summary>
        public bool Bang()
        {
            if (bang == null || pan == null || Time.unscaledTime < ready) return false;
            swingSpeed += 9f;
            var set = AdventureSettings.I.games;
            if (set.panSound != null) Bonus.TrialSound.Play(set.panSound, pan.position, 1f);
            var go = bang;
            bang = null;
            go();
            return true;
        }

        private void Update()
        {
            // Gone with its board (the gate's next one opens in the same frame and takes it over).
            if (board == null)
            {
                Destroy(gameObject);
                return;
            }
            if (pan == null) return;
            swingSpeed += (-swing * 60f - swingSpeed * 2f) * Time.unscaledDeltaTime;
            swing += swingSpeed * Time.unscaledDeltaTime;
            pan.localRotation = Quaternion.Euler(swing * 12f + Mathf.Sin(Time.unscaledTime * 1.7f) * 2f, 0f, 0f);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
