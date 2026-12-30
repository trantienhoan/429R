using Game.Combat;
using Game.Weapons;
using UnityEngine;

namespace Game.Rooms
{
    /// <summary>
    /// A standing candle that fell over goes out: a soft puff and a few sparks, once. Shaking it lights it again (Lighter), as always.
    /// Never while someone holds it. Only with Cup And Candles > Candles Go Out on. Goes on the candle's root, next to its Lighter.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Lighter))]
    public class CandleTip : MonoBehaviour
    {
        // Right after it appears it may still be falling into place.
        private const float Settle = 1f;
        private Lighter lighter;
        private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grab;
        private float since, leaning;

        private void Awake()
        {
            lighter = GetComponent<Lighter>();
            grab = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        }

        private void OnEnable()
        {
            since = Time.time;
            leaning = 0f;
        }

        private void Update()
        {
            if (!CupAndCandles.CandlesGoOut || Time.time < since + Settle) return;
            var set = CupAndCandles.I;
            if (!lighter.IsLit || (grab != null && grab.isSelected) || Vector3.Angle(transform.up, Vector3.up) < set.lean)
            {
                leaning = 0f;
                return;
            }
            leaning += Time.deltaTime;
            if (leaning < set.leanSeconds) return;
            leaning = 0f;
            var at = lighter.FlamePoint;
            if (lighter.PutOut(set.leanSparks) && set.puff != null) EffectPool.Play(set.puff, at, 0.35f);
        }
    }
}
