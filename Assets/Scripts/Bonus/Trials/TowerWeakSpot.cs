using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The Totem Tower's soft spot (docs/429-Special-Stages.md P0-1, 2026-12-22): a glowing crack on the front of the bottom
    /// pumpkin, within reach sitting and standing. A punch there does Times its damage (Stage Trials > Tower), once a punch
    /// whatever hits with it (the fist, its flying fist, three of them), and the first one within Landed Seconds of a floor
    /// landing Landed Times. Every other hit counts as always: the health, the time, the candies and the board are the round's
    /// own (Bonus Round makes this, shows it on the floor that can be hurt and hides it while floors drop). The bonus is put on
    /// the hit itself before the health takes it (Enemy Hit Damage's Precise), never on the player's fists.
    /// </summary>
    public class TowerWeakSpot : MonoBehaviour
    {
        private const int Grid = 9;
        private const float Off = 0.012f;
        private const float PopSeconds = 0.18f;

        private StageTrials.TowerTrial numbers;
        private NestingPumpkin on;
        private EnemyHitDamage hits;
        private MeshRenderer look;
        private MeshFilter shape;
        private Mesh mesh;
        private MaterialPropertyBlock block;
        private readonly HashSet<int> strokes = new();
        private readonly Dictionary<Object, float> weapons = new();
        private Vector3 middle;
        private float radius;
        private float flashUntil = -1f;
        private bool landedUsed;
        private float hitAt = -10f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>It shows on a pumpkin now, and can be hit.</summary>
        public bool Shown => look != null && look.enabled;

        /// <summary>The pumpkin it's on (null: none).</summary>
        public NestingPumpkin On => on;

        /// <summary>Its middle, in the world, and how wide it is (half).</summary>
        public Vector3 Middle => on != null && on.Shape != null ? on.Shape.TransformPoint(middle) : transform.position;
        public float Radius => radius;

        /// <summary>It flashes: a floor just landed, and nothing hit it yet.</summary>
        public bool Flashing => Shown && !landedUsed && Time.time < flashUntil;

        /// <summary>Hits that got the bonus, and those of them in the flash.</summary>
        public int Hits { get; private set; }
        public int LandedHits { get; private set; }

        public static TowerWeakSpot Make(Component round)
        {
            var numbers = StageTrials.I.tower;
            if (!numbers.weakSpot) return null;
            var go = new GameObject("Tower Weak Spot");
            go.transform.SetParent(round.transform, false);
            var spot = go.AddComponent<TowerWeakSpot>();
            spot.numbers = numbers;
            return spot;
        }

        private void Awake()
        {
            shape = gameObject.AddComponent<MeshFilter>();
            look = gameObject.AddComponent<MeshRenderer>();
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.enabled = false;
            mesh = new Mesh { name = "Weak Spot" };
            mesh.MarkDynamic();
            shape.sharedMesh = mesh;
            block = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            Leave();
            if (mesh != null) Destroy(mesh);
        }

        /// <summary>
        /// The floor that can be hurt now, number 'index' from the bottom (null: none, floors are dropping or it's over).
        /// 'landed': it just dropped, so the spot flashes.
        /// </summary>
        public void PutOn(NestingPumpkin pumpkin, int index, bool landed)
        {
            Leave();
            if (pumpkin == null || pumpkin.Shape == null || pumpkin.Body == null || Camera.main == null) return;
            if (!pumpkin.Body.TryGetComponent(out hits)) return;
            on = pumpkin;
            if (!Shape(pumpkin, index % 2 == 0 ? 1f : -1f))
            {
                on = null;
                hits = null;
                return;
            }
            transform.SetParent(null, false);
            transform.localScale = Vector3.one;
            Follow();
            look.sharedMaterial = numbers.material;
            look.enabled = numbers.material != null;
            flashUntil = landed ? Time.time + numbers.landedSeconds : -1f;
            landedUsed = !landed;
            hitAt = -10f;
            hits.Precise = Precise;
            Paint();
        }

        /// <summary>Off the pumpkin (it broke, floors drop, time's up).</summary>
        public void Leave()
        {
            if (hits != null) hits.Precise = null;
            hits = null;
            on = null;
            if (look != null) look.enabled = false;
        }

        // A sheet laid on the pumpkin: a grid in front of it, each corner pressed back onto its colliders, so it follows the
        // ribs and never sinks in. In the pumpkin shape's own space, so it wobbles with it.
        private bool Shape(NestingPumpkin pumpkin, float side)
        {
            var body = pumpkin.Shape;
            var parts = pumpkin.GetComponentsInChildren<Collider>();
            var bounds = body.TryGetComponent(out Renderer r) ? r.bounds : new Bounds(body.position, Vector3.one);
            float tall = bounds.max.y - pumpkin.transform.position.y;
            float half = Mathf.Min(bounds.extents.x, bounds.extents.z);
            radius = Mathf.Min(numbers.radius, half * numbers.widestShare);
            var axis = new Vector3(bounds.center.x, pumpkin.transform.position.y + Mathf.Min(numbers.height, tall * numbers.highestShare), bounds.center.z);
            var toEyes = Camera.main.transform.position - axis;
            toEyes.y = 0f;
            if (toEyes.sqrMagnitude < 0.01f) return false;
            var way = Quaternion.Euler(0f, numbers.side * side, 0f) * toEyes.normalized;
            if (!Press(parts, axis + way * (half + 0.6f), -way, half + 0.6f, out var at, out var normal)) return false;
            normal = Vector3.Slerp(way, normal, 0.6f).normalized;
            var right = Vector3.Cross(Vector3.up, normal).normalized;
            var up = Vector3.Cross(normal, right);

            var points = new Vector3[Grid * Grid];
            var uvs = new Vector2[Grid * Grid];
            var normals = new Vector3[Grid * Grid];
            for (int y = 0; y < Grid; y++)
            {
                for (int x = 0; x < Grid; x++)
                {
                    int i = y * Grid + x;
                    float u = x / (Grid - 1f), v = y / (Grid - 1f);
                    var flat = at + right * ((u - 0.5f) * 2f * radius) + up * ((v - 0.5f) * 2f * radius);
                    if (!Press(parts, flat + normal * 0.4f, -normal, 0.8f, out var lie, out _)) lie = flat - normal * 0.05f;
                    points[i] = body.InverseTransformPoint(lie + normal * Off);
                    normals[i] = body.InverseTransformDirection(normal);
                    uvs[i] = new Vector2(1f - u, v);
                }
            }
            if (mesh.vertexCount == 0)
            {
                mesh.vertices = points;
                var tris = new int[(Grid - 1) * (Grid - 1) * 6];
                int t = 0;
                for (int y = 0; y < Grid - 1; y++)
                    for (int x = 0; x < Grid - 1; x++)
                    {
                        int i = y * Grid + x;
                        tris[t++] = i; tris[t++] = i + 1; tris[t++] = i + Grid;
                        tris[t++] = i + 1; tris[t++] = i + Grid + 1; tris[t++] = i + Grid;
                    }
                mesh.triangles = tris;
            }
            else mesh.vertices = points;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.RecalculateBounds();
            middle = body.InverseTransformPoint(at);
            return true;
        }

        private static bool Press(Collider[] parts, Vector3 from, Vector3 way, float far, out Vector3 at, out Vector3 normal)
        {
            at = from;
            normal = -way;
            float best = float.MaxValue;
            var ray = new Ray(from, way);
            foreach (var part in parts)
            {
                if (part == null || part.isTrigger || !part.enabled || !part.Raycast(ray, out var hit, far) || hit.distance >= best) continue;
                best = hit.distance;
                at = hit.point;
                normal = hit.normal;
            }
            return best < float.MaxValue;
        }

        private void Follow()
        {
            var body = on.Shape;
            transform.SetPositionAndRotation(body.position, body.rotation);
            transform.localScale = body.lossyScale;
        }

        private void LateUpdate()
        {
            if (on == null || on.Shape == null || hits == null || hits.IsDead)
            {
                if (look.enabled) Leave();
                return;
            }
            Follow();
            Paint();
        }

        private void Paint()
        {
            float since = Time.time - hitAt;
            float pop = since < PopSeconds ? 1f - since / PopSeconds : 0f;
            var colour = Game.Themes.ThemeState.Is("Christmas") ? numbers.snowColour : numbers.colour;
            colour.a *= 0.85f + 0.15f * Mathf.Sin(Time.time * 4f);
            if (Flashing) colour = Color.Lerp(numbers.landedColour, colour, 0.35f + 0.35f * Mathf.Sin(Time.time * 40f));
            colour = Color.Lerp(colour, numbers.landedColour, pop);
            block.SetColor(BaseColor, colour);
            look.SetPropertyBlock(block);
        }

        // A punch from above or the side meets the round pumpkin's curve a hand's width before it gets to the spot: it counts
        // when its own line goes through the spot, and it landed near enough.
        private bool Aimed(Collision collision, float reach, float near)
        {
            var way = collision.relativeVelocity;
            if (collision.rigidbody == null || near > numbers.aimedWithin * numbers.aimedWithin || way.sqrMagnitude < 0.25f) return false;
            return Vector3.Cross(way.normalized, Middle - collision.rigidbody.worldCenterOfMass).sqrMagnitude <= reach * reach;
        }

        // Asked by the pumpkin's Enemy Hit Damage just before a hit takes its health.
        private HitResult Precise(EnemyHitDamage enemy, HitResult hit, Collision collision, bool byPlayer)
        {
            if (!byPlayer || on == null || !Shown || hit.Damage <= 0f || collision.contactCount == 0) return hit;
            float reach = radius + numbers.forgive;
            float near = float.MaxValue;
            for (int i = 0; i < collision.contactCount; i++)
                near = Mathf.Min(near, (collision.GetContact(i).point - Middle).sqrMagnitude);
            if (near > reach * reach && !Aimed(collision, reach, near)) return hit;
            int stroke = Fist.StrokeOf(collision.rigidbody);
            if (stroke != 0)
            {
                if (!strokes.Add(stroke)) return hit;
            }
            else
            {
                Object key = collision.rigidbody != null ? collision.rigidbody : collision.collider;
                if (weapons.TryGetValue(key, out float next) && Time.time < next) return hit;
                weapons[key] = Time.time + numbers.weaponEvery;
            }
            bool landed = Flashing;
            float times = Mathf.Min(3f, landed ? Mathf.Max(numbers.times, numbers.landedTimes) : numbers.times);
            landedUsed = true;
            hitAt = Time.time;
            Hits++;
            StageLog.Count("soft spot");
            if (landed)
            {
                LandedHits++;
                StageLog.Count("on landing");
            }
            var at = Middle;
            if (numbers.crackSound != null) AudioSource.PlayClipAtPoint(numbers.crackSound, at, numbers.crackVolume);
            if (numbers.crackEffect != null) EffectPool.Play(numbers.crackEffect, at, numbers.crackEffectSize * (landed ? 1.6f : 1f));
            return hit.WithDamage(Mathf.Max(hit.Damage, HitSettings.Whole(hit.Damage * times)));
        }
    }
}
