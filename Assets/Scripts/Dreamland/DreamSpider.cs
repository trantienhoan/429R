using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The spider that plays fetch: runs after a thrown stick, brings it back and holds it up on a thread in front of the player,
    /// at a hand's height. Not taken for a while, it puts it back in its place and goes to rest.
    /// </summary>
    public class DreamSpider : DreamFriend
    {
        [Header("Fetch")]
        [Min(0.1f)] public float runSpeed = 2.6f;
        [Tooltip("Thrown at least this far from the player, in metres (nearer: they can reach it themselves).")]
        [Min(0f)] public float worthIt = 1.3f;
        [Tooltip("It holds it up this high, in metres.")]
        [Min(0.2f)] public float offerHigh = 0.85f;
        [Tooltip("Stands this far in front of the player's head, in metres.")]
        [Min(0.5f)] public float offerFrom = 1f;
        [Min(1f)] public float patience = 15f;
        [Tooltip("Where it carries it (in its own space).")]
        public Vector3 carryAt = new(0f, 0.2f, 0.36f);
        public LineRenderer thread;
        public AudioClip[] pickSounds = System.Array.Empty<AudioClip>();

        private enum Job { None, Chase, Carry }

        private Job job;
        private DreamToy toy;
        private float since, up;

        public bool Offering { get; private set; }
        public int Returned { get; private set; }

        protected override void OnDisable()
        {
            base.OnDisable();
            Free();
        }

        public override bool Called => job != Job.None || Look() != null;

        private bool Lost => toy == null || !toy.isActiveAndEnabled;

        protected override void Think(float dt)
        {
            Offering = false;
            if (job != Job.None && (Lost || toy.IsHeld))
            {
                if (!Lost && job == Job.Carry) { Returned++; Joy(1f); }
                Stop();
            }
            switch (job)
            {
                case Job.None:
                    toy = Look();
                    if (toy == null) { GoRest(dt); return; }
                    job = Job.Chase;
                    since = Time.time;
                    Busy = true;
                    Joy(0.6f);
                    return;
                case Job.Chase:
                    if (!Wanted(toy) || Time.time - since > 15f) { Stop(); return; }
                    if (!WalkTo(toy.transform.position, radius + 0.12f, dt, runSpeed)) return;
                    toy.IsStill = true;   // (a hand that takes it frees it)
                    up = 0f;
                    job = Job.Carry;
                    since = Time.time;
                    DreamSound.Play(pickSounds, Middle, volume, pitch);
                    return;
                case Job.Carry:
                    var head = DreamHands.Head;
                    if (head == null) { Stop(); return; }
                    var ahead = head.forward;
                    ahead.y = 0f;
                    var before = head.position + ahead.normalized * offerFrom;
                    var to = head.position - transform.position;
                    bool there = WalkTo(before, up > 0f ? 0.6f : 0.15f, dt, runSpeed * 0.8f);
                    if (!there) since += dt;   // (patience starts when it's there)
                    if (there) Face(to, dt);
                    Offering = there;
                    up = Mathf.MoveTowards(up, there ? 1f : 0f, dt * 2.2f);
                    Hold(to);
                    if (Time.time - since < patience) return;
                    var back = toy;
                    Stop();
                    back.GoHome();
                    return;
            }
        }

        private void Hold(Vector3 toPlayer)
        {
            toPlayer.y = 0f;
            var carried = transform.TransformPoint(carryAt);
            var shown = transform.position + toPlayer.normalized * 0.32f + Vector3.up * (offerHigh + 0.02f * Mathf.Sin(Time.time * 2.4f));
            float k = Mathf.SmoothStep(0f, 1f, up);
            var at = Vector3.Lerp(carried, shown, k);
            var t = toy.transform;
            t.rotation = Quaternion.Slerp(t.rotation, transform.rotation * Quaternion.Euler(0f, 0f, 90f), 1f - Mathf.Exp(-8f * Time.deltaTime));
            t.position += at - t.TransformPoint(toy.Body.centerOfMass);
            if (thread == null) return;
            thread.enabled = k > 0.05f;
            thread.SetPosition(0, transform.TransformPoint(new Vector3(0f, carryAt.y, 0.1f)));
            thread.SetPosition(1, at);
        }

        private void Stop()
        {
            Free();
            job = Job.None;
            Busy = false;
        }

        private void Free()
        {
            if (thread != null) thread.enabled = false;
            // Not where a hand has it.
            if (job == Job.Carry && !Lost && !toy.IsHeld) toy.IsStill = false;
            toy = null;
        }

        private DreamToy Look()
        {
            var all = DreamFetch.All;
            var head = DreamHands.Head;
            DreamToy best = null;
            float near = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                var t = all[i].Toy;
                if (!Wanted(t) || Time.time - t.FreeSince < 0.35f) continue;
                if (head != null && DreamHands.Flat(head.position, t.transform.position) < worthIt) continue;
                float d = DreamHands.Flat(t.transform.position, transform.position);
                if (d < near) { near = d; best = t; }
            }
            return best;
        }

        private bool Wanted(DreamToy t)
        {
            if (t == null || !t.isActiveAndEnabled || t.IsHeld || t.IsStill || !t.WasThrown) return false;
            var at = t.transform.position;
            return at.y > Island.FloorY - 0.3f && DreamHands.Flat(at, Island.transform.position) < Island.radius - 0.4f;
        }

        public override void Recall()
        {
            if (job != Job.None)
            {
                var t = toy;
                Stop();
                if (t != null && !t.IsHeld) t.GoHome();
            }
            base.Recall();
        }
    }
}
