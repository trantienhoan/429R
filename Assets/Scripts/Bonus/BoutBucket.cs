using System;
using Game.Combat;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The steel bucket on an Expert rival's head (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md, 2026-12-28): only a look. No
    /// collider, no health, nothing it takes off a punch: what a hit does is Pumpkin Boxer's alone. It rings and tips at a clean
    /// punch on his head, has a dent once he's half dazed and another before he falls, flies off as he falls and is back on his
    /// head, whole, when he stands. One object for the whole fight; its three shapes are meshes made beforehand.
    /// </summary>
    public class BoutBucket : MonoBehaviour
    {
        [Serializable]
        public class Look
        {
            [Tooltip("Whole, with one dent, with two (Smash_Kit.fbx). Empty: no bucket.")]
            public Mesh[] shapes = Array.Empty<Mesh>();
            public Material material;
            [Tooltip("Its rim's middle over the underside of his head (metres, his own size), and how far it's tipped back (degrees).")]
            public Vector3 at = new(0f, 0.225f, -0.005f);
            [Range(-20f, 40f)] public float back = 13f;
            [Range(0.5f, 1.5f)] public float size = 1.06f;
            [Tooltip("Parts of his head put away while he has a bucket (his winter hat).")]
            public string[] instead = { "Snow_Hat" };
            [Tooltip("A dent once he's this dazed (0 to 1, 1: he falls), and the second.")]
            [Range(0f, 1f)] public float firstDent = 0.4f, secondDent = 0.75f;
            public AudioClip[] sounds = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = 0.3f;
            [Tooltip("The Champion's rim.")]
            public Color gold = new(1f, 0.76f, 0.25f);

            public bool Ready => shapes != null && shapes.Length > 0 && shapes[0] != null && material != null;
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Look look;
        private PumpkinBoxer man;
        private Transform head;
        private MeshFilter shape;
        private float floor, landed;
        private Vector2 tip, tipVel;
        private Vector3 vel, spin;
        private bool off;
        private float backOn = -1f;
        private Vector3 fromAt;
        private Quaternion fromTurn;

        /// <summary>How many dents it shows (for tests), and whether it's off his head.</summary>
        public int Dents { get; private set; }
        public bool Off => off;

        /// <summary>Puts one on him; null when there's none to put on.</summary>
        public static BoutBucket Put(PumpkinBoxer man, Look look, Color stripe, bool gold)
        {
            var on = man != null ? man.transform.Find("Body/Head") : null;
            if (on == null || look == null || !look.Ready) return null;
            var go = new GameObject("Steel Bucket") { layer = on.gameObject.layer };
            var b = go.AddComponent<BoutBucket>();
            b.look = look;
            b.man = man;
            b.head = on;
            b.shape = go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { look.material, look.material, look.material };
            var tint = new MaterialPropertyBlock();
            tint.SetColor(BaseColor, stripe);
            r.SetPropertyBlock(tint, 1);
            if (gold)
            {
                tint.SetColor(BaseColor, look.gold);
                r.SetPropertyBlock(tint, 2);
            }
            b.Show(0);
            go.transform.SetParent(on, false);
            foreach (var part in on.GetComponentsInChildren<Renderer>(true))
                if (look.instead != null && Array.IndexOf(look.instead, part.name) >= 0) part.enabled = false;
            b.Sit(0f);
            man.HeadPunched += b.OnHeadPunched;
            man.KnockedDown += b.OnDown;
            return b;
        }

        private void OnDestroy()
        {
            if (man == null) return;
            man.HeadPunched -= OnHeadPunched;
            man.KnockedDown -= OnDown;
        }

        private void Show(int dents)
        {
            Dents = dents;
            shape.sharedMesh = look.shapes[Mathf.Min(dents, look.shapes.Length - 1)];
        }

        // On his head, tipped by its little spring round its rim.
        private void Sit(float dt)
        {
            if (dt > 0f)
            {
                const float w = 2f * Mathf.PI * 3.2f;
                dt = Mathf.Min(dt, 0.05f);
                for (float left = dt; left > 0f; left -= 0.01f)
                {
                    float step = Mathf.Min(left, 0.01f);
                    tipVel += (-w * w * tip - 2f * 0.28f * w * tipVel) * step;
                    tip += tipVel * step;
                }
                tip = Vector2.ClampMagnitude(tip, 16f);
            }
            transform.SetLocalPositionAndRotation(look.at + Vector3.up * (0.0011f * tip.magnitude), Quaternion.Euler(-look.back + tip.x, 0f, tip.y));
            transform.localScale = Vector3.one * look.size;
        }

        private void OnHeadPunched(PumpkinBoxer.HeadPunch p)
        {
            if (off || head == null) return;
            var way = head.InverseTransformDirection(p.Direction);
            float strong = Mathf.Lerp(60f, 210f, p.Strength) * (p.Counter ? 1.25f : 1f);
            tipVel += new Vector2(-Mathf.Abs(way.z) - 0.3f, -way.x) * strong;
            Ring(p.At, Mathf.Lerp(0.45f, 1f, p.Strength));
        }

        private void Ring(Vector3 at, float loud)
        {
            if (look.sounds == null || look.sounds.Length == 0 || look.volume <= 0f) return;
            var clip = look.sounds[UnityEngine.Random.Range(0, look.sounds.Length)];
            if (clip != null) AudioSource.PlayClipAtPoint(clip, at, look.volume * loud);
        }

        // He falls: it flies up and away from the player, and rolls to a stop beside him.
        private void OnDown(int knockdowns)
        {
            if (off) return;
            off = true;
            backOn = -1f;
            landed = 0f;
            floor = man.transform.position.y;
            transform.SetParent(man.transform.parent, true);
            var side = man.transform.right * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            vel = Vector3.up * 2.6f - man.transform.forward * 0.9f + side * 0.9f;
            spin = side * 300f + UnityEngine.Random.insideUnitSphere * 160f;
            Ring(transform.position, 1f);
        }

        private void LateUpdate()
        {
            if (man == null || head == null)
            {
                Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (!off)
            {
                float dazed = man.IsDown ? 0f : man.Daze / Mathf.Max(0.01f, man.KnockdownDaze);
                int dents = dazed >= look.secondDent ? 2 : dazed >= look.firstDent ? 1 : 0;
                if (dents > Dents) Show(dents);
                Sit(dt);
                return;
            }
            if (man.IsDown || man.Beaten)
            {
                Fall(dt);
                return;
            }
            // He stands again: back on his head, whole, in a quarter of a second.
            if (backOn < 0f)
            {
                backOn = 0f;
                fromAt = transform.position;
                fromTurn = transform.rotation;
                Show(0);
            }
            backOn += dt / 0.25f;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(backOn));
            var to = head.TransformPoint(look.at);
            transform.SetPositionAndRotation(Vector3.Lerp(fromAt, to, k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI)),
                Quaternion.Slerp(fromTurn, head.rotation * Quaternion.Euler(-look.back, 0f, 0f), k));
            if (backOn < 1f) return;
            off = false;
            transform.SetParent(head, true);
            tip = Vector2.zero;
            tipVel = new Vector2(-70f, 30f);
            Ring(to, 0.4f);
        }

        private void Fall(float dt)
        {
            if (landed > 0.6f) return;
            float low = floor + 0.17f * look.size * man.Size;
            vel += Physics.gravity * dt;
            var at = transform.position + vel * dt;
            transform.rotation = Quaternion.Euler(spin * dt) * transform.rotation;
            if (at.y <= low)
            {
                at.y = low;
                if (vel.y < -0.8f) Ring(at, 0.35f);
                vel = new Vector3(vel.x * 0.6f, vel.y < -0.8f ? -vel.y * 0.35f : 0f, vel.z * 0.6f);
                spin *= 0.55f;
                if (vel.y <= 0f)
                {
                    landed += dt;
                    // (Comes to lie on its side.)
                    var lie = Quaternion.FromToRotation(transform.up, Vector3.ProjectOnPlane(transform.up, Vector3.up).normalized) * transform.rotation;
                    transform.rotation = Quaternion.Slerp(transform.rotation, lie, 12f * dt);
                }
            }
            transform.position = at;
        }
    }
}
