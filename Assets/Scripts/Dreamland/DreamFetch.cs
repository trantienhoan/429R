using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>A toy the spider fetches when it's thrown (the stick, the old boot).</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy))]
    public class DreamFetch : MonoBehaviour
    {
        public static readonly List<DreamFetch> All = new();

        public DreamToy Toy { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake() => Toy = GetComponent<DreamToy>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
    }
}
