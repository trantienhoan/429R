using System.Collections;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The rooftop's tree makes the little green shoot's move (plan/game/429-Knight-Protects-the-Green.md, 2026-12-26): it shrinks
    /// away from the giants as they climb up; when they stand tall it turns to the Knight and bends over them, and when it really takes the blow the
    /// Green answers with the same light and sound as the pillow in the Bedroom, once. Only looks and sounds: the giants, the
    /// smash, the tree's health and the boss are the rooftop's own (its Info FSM and Giant Smash), and each step here follows a
    /// state or an event of theirs, never a guessed time. A tree that has fallen does nothing. (Adventure Flow starts it.)
    /// </summary>
    public class TreeEcho : MonoBehaviour
    {
        // The Info FSM's states: guarding the tree, the giants come up, the last breath before the smash.
        private const string Guard = "Roof_Start", Coming = "Call Boss", Breath = "Wait", Smash = "End";
        // The giants stand tall: a head this high over the tree's foot (metres). They climb for 4 s, and hit 3 s later.
        private const float Tall = 5f;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public enum Step { Guarding, Away, Over, Saved, Gone }

        /// <summary>For tests: what it does now, and how far the tree leans (degrees).</summary>
        public static TreeEcho Current { get; private set; }
        public Step Now { get; private set; }
        public float Leaning => lean;

        private ProtectSettings set;
        private PlayMakerFSM info, health;
        private Transform tree;
        private Quaternion rest;
        private Vector3 toward;
        private float lean, wantLean, leanSpeed, turn, shiver, shine;
        private SkinnedMeshRenderer leaves;
        private int leafPart;
        private Color plain;
        private MaterialPropertyBlock block;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>The rooftop's fight for the tree is on.</summary>
        public static void Begin()
        {
            if (!ProtectSettings.EchoOn) return;
            if (Current != null) Destroy(Current.gameObject);
            Current = new GameObject("Tree Echo").AddComponent<TreeEcho>();
        }

        private IEnumerator Start()
        {
            set = ProtectSettings.I;
            var roof = Game.Gates.GateExit.Global("Rooftop_Base");
            if (roof != null)
                foreach (var fsm in roof.GetComponents<PlayMakerFSM>()) if (fsm.FsmName == "Info") info = fsm;
            // (Nothing to follow, or already past it.)
            while (info != null && info.ActiveStateName != Coming && info.ActiveStateName != Breath && info.ActiveStateName != Smash) yield return null;
            health = info != null ? GiantSmash.Standing("PumpkinTree") : null;
            if (health == null)
            {
                Destroy(gameObject);
                yield break;
            }
            tree = health.transform;
            rest = tree.rotation;
            FindLeaves();
            GiantSmash.TreeSaved += OnSaved;
            var shield = LeafShield.Begin(health);

            // The giants come: it leans away from them, all its leaves trembling, as the shoot did from the shot.
            var giants = Giants();
            Go(Step.Away, tree.position - giants, set.treeAway);
            shiver = 1f;
            while (Stands && info != null && (info.ActiveStateName == Coming || info.ActiveStateName == Breath) && !StandTall()) yield return null;
            // They stand over it, fists going up: it turns to the Knight and bends over them.
            if (Stands && info != null)
            {
                Go(Step.Over, Knight() - tree.position, set.treeOver);
                shiver = 0f;
                shine = 1f;
                if (set.openSound != null) Game.Bonus.TrialSound.Play(set.openSound, tree.position + Vector3.up * 2f, 0.5f, 0.8f, 0f, 8f);
                if (tree.TryGetComponent(out Game.VFX.LeafBurst burst)) burst.Burst(set.treeLeaves);
                if (shield != null) shield.Raise();
            }
            while (Stands && info != null && (info.ActiveStateName == Breath || info.ActiveStateName == Smash)) yield return null;
            yield return new WaitForSeconds(1f);
            Destroy(gameObject);
        }

        private bool Stands => tree != null && health != null && health.FsmVariables.FindFsmFloat("health") is { } left && left.Value > 0f;

        private void Go(Step step, Vector3 way, float degrees)
        {
            Now = step;
            way.y = 0f;
            toward = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            wantLean = degrees;
        }

        // It really took the giants' blow (Giant Smash says so): the same answer as the pillow's, once.
        private void OnSaved(GameObject saved)
        {
            if (Now == Step.Saved || tree == null || saved != tree.gameObject) return;
            Now = Step.Saved;
            var at = Vector3.Lerp(tree.position + Vector3.up * 1.6f, Knight(), 0.35f);
            if (set.greenPuff != null) Game.EffectPool.Play(set.greenPuff, at, 1.4f);
        }

        private readonly System.Collections.Generic.List<Transform> heads = new();

        private void FindHeads()
        {
            heads.RemoveAll(h => h == null);
            if (heads.Count > 0) return;
            foreach (var giant in FindObjectsByType<Game.Enemies.GiantPumpkin>(FindObjectsSortMode.None))
                foreach (var bone in giant.GetComponentsInChildren<Transform>())
                    if (bone.name == "head") heads.Add(bone);
        }

        private bool StandTall()
        {
            FindHeads();
            foreach (var head in heads) if (head.position.y > tree.position.y + Tall) return true;
            return false;
        }

        // Where the giants are: the middle of their heads. All round it (or none yet): where the Knight is, so that it bends
        // back first and over them after.
        private Vector3 Giants()
        {
            FindHeads();
            var sum = Vector3.zero;
            foreach (var head in heads) sum += head.position;
            if (heads.Count > 0) sum /= heads.Count;
            return heads.Count > 0 && Vector3.ProjectOnPlane(sum - tree.position, Vector3.up).magnitude > 1.5f ? sum : Knight();
        }

        private static Vector3 Knight() => Camera.main != null ? Camera.main.transform.position : Vector3.zero;

        // ------------------------------------------------------------------------------------------------ how it moves

        private void LateUpdate()
        {
            if (Now == Step.Guarding || !Stands) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            leanSpeed += ((wantLean - lean) * 9f - leanSpeed * 4.2f) * dt;
            lean += leanSpeed * dt;
            shine = Mathf.MoveTowards(shine, Now == Step.Over ? 0.45f : 0f, dt * 0.6f);
            float shake = shiver * 0.5f * Mathf.Sin(Time.time * 31f);
            tree.rotation = Quaternion.AngleAxis(lean + shake, Vector3.Cross(Vector3.up, toward)) * rest;
            if (leaves == null) return;
            block.SetColor(EmissionColor, plain + set.green * (shine * 0.8f + LastGarden.Crown));
            leaves.SetPropertyBlock(block, leafPart);
        }

        private void FindLeaves()
        {
            foreach (var r in tree.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                int part = r.sharedMesh != null ? Game.Story.SeedTreeLeaves.LeafSubmesh(r) : -1;
                if (part < 0) continue;
                var mat = r.sharedMaterials[part];
                if (mat == null || !mat.HasProperty(EmissionColor)) continue;
                leaves = r;
                leafPart = part;
                plain = mat.IsKeywordEnabled("_EMISSION") ? mat.GetColor(EmissionColor) : Color.black;
                block = new MaterialPropertyBlock();
                return;
            }
        }

        private void OnDestroy()
        {
            GiantSmash.TreeSaved -= OnSaved;
            if (Current == this) Current = null;
            // (Still there after all: as it stood.)
            if (tree == null || Now == Step.Guarding) return;
            if (Stands) tree.rotation = rest;
            if (leaves != null) leaves.SetPropertyBlock(null, leafPart);
        }
    }
}
