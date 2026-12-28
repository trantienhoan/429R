using System.Collections.Generic;
using Game.Combat;
using Game.Story;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// The sea of clouds under a kit room's floor (made by Codex, 2026-12-22; fitted to the game the same day). It shows
    /// with the Floor Edge Fade: while the room's walls are down. Moonlit blue when calm, it turns to a storm while something the
    /// player can fight is alive near the room, and clears again after. In the green path's dark it dims like the sky.
    /// The Skydome's black ground (a flat 150 m disc just under the floor) would cover it, so that isn't drawn meanwhile;
    /// its collider and everything else of it stay as they are.
    /// A soft bank of cloud (Shore) laps over the floor's edge and hides the black line there; the floor inside stays
    /// clear. It goes while a green path is out, as the path leaves over the edge.
    /// Only a look: no collider. Tools > 429 Game > Rooms > Cloud Sea puts it on both kit rooms, or takes it away.
    /// </summary>
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class CloudSea429 : MonoBehaviour
    {
        public Renderer edge;
        public bool automatic = true;
        public bool fighting;
        [Min(0)] public float clearDelay = 1.5f;
        [Min(.05f)] public float darkenSeconds = .75f, brightenSeconds = 2.5f;
        [Min(1)] public float detectionRadius = 25f;
        public string enemyTag = "Enemy";
        [Header("The bank over the floor's edge (in the room's own size)")]
        [Tooltip("Empty = no bank.")]
        public Material shore;
        [Tooltip("How far in over the floor its last wisps reach.")]
        [Min(.05f)] public float shoreIn = .6f;
        [Tooltip("How high over the floor it stands at the edge.")]
        [Min(0)] public float shoreHeight = .07f;
        [Tooltip("How far out it has sunk into the sea.")]
        [Min(.5f)] public float shoreOut = 3.2f;
        readonly List<GameObject> nearby = new(128);
        MeshRenderer sea;
        MaterialPropertyBlock block;
        static readonly int Storm = Shader.PropertyToID("_Storm");
        static readonly int Dim = Shader.PropertyToID("_Dim");
        float dim = -1, blend, clearAt, nextCheck;
        bool danger;
        public void SetCombat(bool active) { automatic = false; fighting = active; }

        void Awake()
        {
            sea = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            nextCheck = clearAt = 0;
            danger = false;
            blend = dim = -1;
        }
        void OnDisable()
        {
            if (sea) sea.enabled = false;
            if (bank) bank.enabled = false;
            ShowGround();
        }
        void OnDestroy() { if (bankMesh) Destroy(bankMesh); }

        // The bank: strips along the floor's outline (Floor Edge Fade's), from thin wisps on the floor up over the edge and
        // down into the sea. Made again when the floor changes (the secret room, the playroom's arms).
        FloorEdgeFade rim;
        MeshRenderer bank;
        Mesh bankMesh;
        MaterialPropertyBlock bankBlock;
        int bankVersion = -1;
        float bankShown;
        static readonly int Shore = Shader.PropertyToID("_Shore");
        static readonly int[] FromSeaColours = { Shader.PropertyToID("_Low"), Shader.PropertyToID("_High"), Shader.PropertyToID("_Dark"), Shader.PropertyToID("_Rim") };
        static readonly int Scale = Shader.PropertyToID("_Scale");

        /// <summary>For tests: how much of the bank shows (0..1).</summary>
        public float ShoreNow => bank && bank.enabled ? bankShown : 0;

        void Bank(bool show)
        {
            if (!shore || (!rim && !(edge && edge.TryGetComponent(out rim)))) return;
            var path = GreenPathRun.Current;
            bool leaving = (path && !path.Done) || GreenPathDarkness.Darkness > .01f;
            bankShown = !show ? 0 : Mathf.MoveTowards(bankShown, leaving ? 0 : 1, Time.deltaTime);
            float shown = bankShown * rim.Shown;
            if (shown <= .001f) { if (bank) bank.enabled = false; return; }
            if (!bank)
            {
                var go = new GameObject("Cloud Shore 429") { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                bankMesh = new Mesh { name = "Cloud Shore 429" };
                go.AddComponent<MeshFilter>().sharedMesh = bankMesh;
                bank = go.AddComponent<MeshRenderer>();
                bank.sharedMaterial = shore;
                bank.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bank.receiveShadows = false;
                bank.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                bank.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                bank.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                bankBlock = new MaterialPropertyBlock();
            }
            if (bankVersion != rim.Version) { bankVersion = rim.Version; BuildBank(); }
            bank.enabled = true;
            var look = sea.sharedMaterial;
            foreach (int id in FromSeaColours) bankBlock.SetColor(id, look.GetColor(id));
            bankBlock.SetFloat(Scale, look.GetFloat(Scale));
            bankBlock.SetFloat(Dim, dim);
            bankBlock.SetFloat(Storm, blend * blend * (3 - 2 * blend));
            bankBlock.SetFloat(Shore, shown);
            bank.SetPropertyBlock(bankBlock);
        }

        void BuildBank()
        {
            // Per row: how far out past the edge, how high over the floor, how solid.
            float under = -.03f - (rim.Top - transform.localPosition.y);
            var rows = new[] { new Vector3(-shoreIn, .012f, 0), new Vector3(-shoreIn * .5f, shoreHeight * .6f, .55f),
                               new Vector3(0, shoreHeight, 1), new Vector3(.45f, shoreHeight * .4f, 1),
                               new Vector3(1.2f, under * .3f, 1), new Vector3(Mathf.Max(1.5f, shoreOut), under, 1) };
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float y0 = rim.Top - transform.localPosition.y;
            foreach (var (corners, inward) in rim.Rims)
                for (int k = 0; k < corners.Length; k++)
                {
                    int k1 = (k + 1) % corners.Length;
                    int steps = Mathf.Max(1, Mathf.RoundToInt((corners[k1] - corners[k]).magnitude / .3f));
                    int first = verts.Count;
                    for (int s = 0; s <= steps; s++)
                    {
                        float along = s / (float)steps;
                        Vector2 at = Vector2.Lerp(corners[k], corners[k1], along), out1 = -Vector2.Lerp(inward[k], inward[k1], along);
                        // Uneven like cloud, the same at a corner for both its sides.
                        float puff = Mathf.Lerp(.55f, 1.45f, Mathf.PerlinNoise(at.x * 1.1f + 40, at.y * 1.1f + 40));
                        foreach (var row in rows)
                        {
                            Vector2 p = at + out1 * (row.x < 0 ? row.x * puff : row.x);
                            verts.Add(new Vector3(p.x, y0 + (row.y > .02f ? row.y * puff : row.y), p.y));
                            uvs.Add(new Vector2(row.z, 0));
                        }
                    }
                    int n = rows.Length;
                    for (int s = 0; s < steps; s++)
                        for (int r = 0; r < n - 1; r++)
                        {
                            int a = first + s * n + r, b = a + n;
                            tris.Add(a); tris.Add(b); tris.Add(b + 1);
                            tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
                        }
                }
            bankMesh.Clear();
            bankMesh.SetVertices(verts);
            bankMesh.SetUVs(0, uvs);
            bankMesh.SetTriangles(tris, 0);
            bankMesh.RecalculateBounds();
        }

        // The Skydome's ground (its own flat renderer), not drawn while the clouds show; given back only by the sea that
        // took it.
        Renderer ground;
        void HideGround()
        {
            if (!ground)
            {
                var dome = HutongGames.PlayMaker.FsmVariables.GlobalVariables.FindFsmGameObject("Skydome");
                if (dome == null || !dome.Value || !dome.Value.TryGetComponent(out Renderer flat)) return;
                if (!flat.enabled || flat.bounds.size.y > .5f || flat.bounds.max.y < transform.position.y) return;
                ground = flat;
            }
            if (ground.enabled) ground.enabled = false;
        }
        void ShowGround()
        {
            if (ground) ground.enabled = true;
            ground = null;
        }

        /// <summary>For tests: how stormy (0..1) and how bright (0..1) it is now.</summary>
        public float StormNow => Mathf.Max(0, blend);
        public float DimNow => dim;

        // Something alive to fight: not a part of a dead one, nor a thing that only carries the tag (the living room
        // bookshelf's spider web does, and kept the storm on for good).
        static bool Fights(GameObject tagged)
        {
            var hits = tagged.GetComponentInParent<EnemyHitDamage>();
            return hits && hits.CountsAsKill && !hits.IsDead;
        }

        bool EnemyNear()
        {
            nearby.Clear();
            GameObject.FindGameObjectsWithTag(enemyTag, nearby);
            var center = transform.position;
            foreach (var enemy in nearby)
                if (enemy && (enemy.transform.position - center).sqrMagnitude <= detectionRadius * detectionRadius && Fights(enemy))
                    return true;
            return false;
        }

        void LateUpdate()
        {
            // (The green path brings its own sheet of the same clouds: user 2026-12-25.)
            bool show = edge && edge.gameObject.activeInHierarchy && edge.enabled && !GreenPathClouds.Current;
            if (sea.enabled != show) sea.enabled = show;
            if (!show) { nextCheck = 0; ShowGround(); Bank(false); return; }
            HideGround();
            float now = Time.time;
            if (!automatic || now >= nextCheck)
            {
                nextCheck = now + .25f;
                danger = automatic ? EnemyNear() : fighting;
                if (danger) clearAt = now + clearDelay;
            }
            float target = danger || now < clearAt ? 1f : 0f;
            float value = blend < 0 ? target : Mathf.MoveTowards(blend, target,
                Time.deltaTime / Mathf.Max(.05f, target > blend ? darkenSeconds : brightenSeconds));
            // The dark: far below the sky's share, as these glow by themselves (only the green path is lit there).
            float left = GreenPathSettings.Instance.SkyLeft;
            float bright = Mathf.Lerp(1f, left * left, GreenPathDarkness.Darkness);
            bool same = value == blend && bright == dim;
            blend = value;
            dim = bright;
            Bank(true);
            if (same) return;
            block.SetFloat(Dim, dim);
            block.SetFloat(Storm, blend * blend * (3 - 2 * blend));
            sea.SetPropertyBlock(block);
        }
    }
}
