using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A table and 4 chairs on the start rooftop in the tutorial (user 2026-12-03: "I want to set up a table and 4 chairs
    /// on the rooftop in tutorial stage"). Lives in 2 Game Scene where the set should stand (move or turn this object to
    /// move the set). Once GAMESTAGES is in one of Make In States and the start rooftop has stood for Settle Seconds, it
    /// makes the table here and a chair on each side, facing it (the living room's own breakable pieces: punch, throw and
    /// break them as anywhere). When the tutorial's rooftop goes (Clean Stage 1, or the rooftop is gone) what's left of
    /// the set goes with a puff. Made again on the next run's rooftop.
    /// Tools > 429 Game > Rooftop > Set Up Tutorial Table Set puts it in the scene.
    /// </summary>
    public class TutorialTableSet : MonoBehaviour
    {
        [SerializeField] private GameObject table;
        [SerializeField] private GameObject chair;
        [Header("Tabletop")]
        [SerializeField] private GameObject candle, cup, lowerBook, upperBook, readingBook;
        [Header("Layout")]
        [Tooltip("The table's middle from its pivot (its mesh sits off its pivot), in its own space.")]
        [SerializeField] private Vector3 tableMiddle = new Vector3(-0.17f, 0f, 0f);
        [Tooltip("Half the table's size (x long side, z short side), metres.")]
        [SerializeField] private Vector2 tableHalf = new Vector2(0.785f, 0.48f);
        [Tooltip("How far a chair's middle sits out from the table's edge, metres.")]
        [SerializeField] private float chairGap = 0.3f;
        [Tooltip("GAMESTAGES states in which the set is made (the start rooftop, the walk to the Fairy).")]
        [SerializeField] private string[] makeInStates = { "Walk Tuttorial", "Move to Fairy", "Send death", "Stage 1 - The Start" };
        [Tooltip("The set goes when GAMESTAGES enters one of these (the start rooftop sinks).")]
        [SerializeField] private string[] goneInStates = { "Clean Stage 1" };
        [Tooltip("The start rooftop has stood this long before the set is made (it rises first).")]
        [SerializeField] private float settleSeconds = 1.5f;
        [SerializeField] private GameObject puff;
        [SerializeField] private float puffSize = 1f;

        private readonly List<GameObject> pieces = new List<GameObject>();
        private GameObject madeOn;
        private GameObject rooftopSeen;
        private float rooftopSince = -1f, next;

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.25f;
            var rooftop = Rooftop();
            if (rooftop != rooftopSeen)
            {
                rooftopSeen = rooftop;
                rooftopSince = rooftop != null ? Time.time : -1f;
            }
            string state = GameStages.ActiveState();

            if (madeOn != null || pieces.Count > 0)
            {
                if (rooftop == null || rooftop != madeOn || System.Array.IndexOf(goneInStates, state) >= 0) Clear();
                return;
            }
            // Still rising (its COME clip, ~3 s: the lid and walls move through the corner): wait it out first.
            if (rooftop != null && Rising(rooftop)) rooftopSince = Time.time;
            if (rooftop == null || rooftop == madeOn || Time.time - rooftopSince < settleSeconds) return;
            if (System.Array.IndexOf(makeInStates, state) < 0) return;
            Make(rooftop);
        }

        private static GameObject Rooftop()
        {
            var rooftop = GameObject.Find("Rooftop_Base_Z(Clone)");
            if (rooftop == null) rooftop = GameObject.Find("Rooftop_Base_Kit(Clone)");
            return rooftop;
        }

        private static bool Rising(GameObject rooftop)
        {
            var anim = rooftop.GetComponent<Animator>();
            if (anim == null || !anim.isActiveAndEnabled || anim.runtimeAnimatorController == null) return false;
            return anim.IsInTransition(0) || anim.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f;
        }

        private void Make(GameObject rooftop)
        {
            if (table == null || chair == null) return;
            madeOn = rooftop;
            var turn = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            var at = transform.position + Vector3.up * 0.02f;
            // The table: its middle here.
            var desk = Instantiate(table, at - turn * tableMiddle, turn);
            pieces.Add(desk);
            Dress(desk, turn);
            // A chair on each side, its seat facing the table (the chair faces its own -Z).
            float x = tableHalf.x + chairGap, z = tableHalf.y + chairGap;
            Add(at + turn * new Vector3(0f, 0f, z), turn * Quaternion.Euler(0f, 0f, 0f));
            Add(at + turn * new Vector3(0f, 0f, -z), turn * Quaternion.Euler(0f, 180f, 0f));
            Add(at + turn * new Vector3(x, 0f, 0f), turn * Quaternion.Euler(0f, 90f, 0f));
            Add(at + turn * new Vector3(-x, 0f, 0f), turn * Quaternion.Euler(0f, -90f, 0f));
            Debug.Log($"[Tutorial Table Set] a table and 4 chairs on {rooftop.name} at {at} ({GameStages.ActiveState()}).");
        }

        private void Add(Vector3 at, Quaternion turn) => pieces.Add(Instantiate(chair, at, turn));

        // Independent props stay throwable and fall naturally if the table is moved or broken.
        private void Dress(GameObject desk, Quaternion turn)
        {
            if (!desk.TryGetComponent(out BoxCollider top)) return;
            var surface = desk.transform.TransformPoint(top.center + Vector3.up * (top.size.y * 0.5f));
            var holder = Place(candle, 0.05f, -0.16f, 20f, 0.88f);
            if (holder != null && holder.GetComponentInChildren<Light>(true) is Light glow)
            {
                glow.shadows = LightShadows.None;
                glow.range = 1.15f;
                glow.intensity = 1.2f;
                glow.color = new Color(1f, 0.65f, 0.3f);
            }
            var mug = Place(cup, -0.45f, -0.136f, -35f, 0.58f);
            // Wood_Cup's original box is in import units and its axes differ from the mesh.
            if (mug != null && mug.TryGetComponent(out BoxCollider box))
            {
                var bounds = mug.GetComponent<MeshFilter>().sharedMesh.bounds;
                box.center = bounds.center;
                box.size = bounds.size;
            }
            var bottom = Place(lowerBook, 0.45f, -0.07f, -10f, 1f, true);
            float lift = bottom == null ? 0f : bottom.GetComponent<MeshFilter>().sharedMesh.bounds.size.z * bottom.transform.localScale.z + 0.003f;
            Place(upperBook, 0.436f, -0.057f, 5f, 1f, true, lift);
            Place(readingBook, -0.255f, 0.17f, 18f, 1f, true);

            GameObject Place(GameObject prefab, float x, float z, float yaw, float factor, bool flat = false, float liftBy = 0f)
            {
                if (prefab == null || !prefab.TryGetComponent(out MeshFilter mesh) || mesh.sharedMesh == null) return null;
                var bounds = mesh.sharedMesh.bounds;
                var scale = prefab.transform.localScale * factor;
                var rotation = turn * Quaternion.Euler(flat ? -90f : 0f, yaw, 0f);
                float half = flat ? bounds.extents.z * scale.z : bounds.extents.y * scale.y;
                var center = surface + turn * new Vector3(x, liftBy + half + 0.003f, z);
                var item = Instantiate(prefab, center - rotation * Vector3.Scale(bounds.center, scale), rotation);
                item.transform.localScale = scale;
                pieces.Add(item);
                return item;
            }
        }

        private void Clear()
        {
            foreach (var piece in pieces)
            {
                if (piece == null) continue;
                if (puff != null) EffectPool.Play(puff, piece.transform.position + Vector3.up * 0.4f, puffSize);
                Destroy(piece);
            }
            pieces.Clear();
            // Made again only on a new rooftop (the next run's).
            if (Rooftop() == null) madeOn = null;
        }

        /// <summary>For tests: the pieces standing now.</summary>
        public int Standing
        {
            get
            {
                int n = 0;
                foreach (var piece in pieces) if (piece != null) n++;
                return n;
            }
        }
    }
}
