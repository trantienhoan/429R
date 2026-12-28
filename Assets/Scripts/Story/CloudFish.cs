using UnityEngine;

namespace Game.Story
{
    /// <summary>
    /// One pumpkin fish beside the green path: the Dreamland fish's look (its body, face, fins and tail) without its toy,
    /// its pond or a body. Cloud Fishing moves it; this waves its tail and fins and keeps its colours in the path's dark.
    /// Made by Tools > 429 Game > Story > Cloud Fishing > Set Up (Prefabs/Story/Cloud_Fish).
    /// </summary>
    public sealed class CloudFish : MonoBehaviour
    {
        public Transform tail;
        public Transform[] fins = System.Array.Empty<Transform>();
        public Renderer[] looks = System.Array.Empty<Renderer>();

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor"), ColourId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap"), MapId = Shader.PropertyToID("_BaseMap");
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f);

        private Quaternion tailTurn;
        private Quaternion[] finTurn;
        // Its own copies of the materials, one each: the Dreamland's are never changed.
        private Material[] skins, from;
        private float glow = -1f;
        private bool golden;

        /// <summary>How wildly it waves: 1 = swimming, more in the air.</summary>
        public float Wave { get; set; } = 1f;

        private void Awake()
        {
            tailTurn = tail.localRotation;
            finTurn = new Quaternion[fins.Length];
            for (int i = 0; i < fins.Length; i++) finTurn[i] = fins[i].localRotation;
            var seen = new System.Collections.Generic.List<Material>();
            foreach (var r in looks)
                if (!seen.Contains(r.sharedMaterial)) seen.Add(r.sharedMaterial);
            from = seen.ToArray();
            skins = new Material[from.Length];
            for (int i = 0; i < from.Length; i++)
            {
                skins[i] = new Material(from[i]) { name = from[i].name + " (cloud fish)" };
                // Its own picture is what glows, so its colours stay its colours in the dark.
                if (skins[i].HasProperty(EmissionMapId) && skins[i].HasProperty(MapId))
                {
                    skins[i].SetTexture(EmissionMapId, skins[i].GetTexture(MapId));
                    skins[i].EnableKeyword("_EMISSION");
                }
            }
            foreach (var r in looks) r.sharedMaterial = skins[seen.IndexOf(r.sharedMaterial)];
        }

        private void OnDestroy()
        {
            if (skins == null) return;
            foreach (var m in skins)
                if (m != null) Destroy(m);
        }

        /// <summary>A golden one, or the usual orange.</summary>
        public void Dress(bool gold)
        {
            golden = gold;
            for (int i = 0; i < skins.Length; i++)
                if (skins[i].HasProperty(ColourId)) skins[i].SetColor(ColourId, gold ? Gold : from[i].GetColor(ColourId));
            glow = -1f;
        }

        /// <summary>How much of its colour it gives off by itself (0..1).</summary>
        public void Glow(float share)
        {
            if (Mathf.Abs(share - glow) < 0.01f) return;
            glow = share;
            var c = (golden ? Gold : Color.white) * share;
            foreach (var m in skins)
                if (m.HasProperty(EmissionId)) m.SetColor(EmissionId, c);
        }

        private void Update()
        {
            float s = Mathf.Sin(Time.time * (6f + 8f * Wave)) * (16f + 8f * Wave);
            tail.localRotation = tailTurn * Quaternion.Euler(0f, s, 0f);
            for (int i = 0; i < fins.Length; i++) fins[i].localRotation = finTurn[i] * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? s : -s) * 0.7f);
        }
    }
}
