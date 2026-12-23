using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>A rocket's cap: held near a rocket's nose it snaps on, and says what the burst looks like.</summary>
    [RequireComponent(typeof(DreamToy))]
    public class DreamRocketCap : MonoBehaviour
    {
        public DreamBurstShape shape = DreamBurstShape.Star;
        [Tooltip("How near to the nose it has to be, in metres.")]
        [Min(0.02f)] public float reach = 0.11f;
        public AudioClip[] snapSounds = System.Array.Empty<AudioClip>();

        private DreamToy toy;

        private void Awake() => toy = GetComponent<DreamToy>();

        private void Update()
        {
            // Out of the hand onto the rocket, or the held rocket onto the cap that's held or lies loose.
            if (toy.IsStill && !toy.IsHeld) return;
            var at = toy.Body.worldCenterOfMass;
            for (int i = 0; i < DreamRocket.All.Count; i++)
            {
                var r = DreamRocket.All[i];
                if (!r.CanBuild || (!toy.IsHeld && !r.Toy.IsHeld && !toy.WasThrown) || (r.Nose - at).sqrMagnitude > reach * reach) continue;
                r.PutCap(shape);
                DreamSound.Play(snapSounds, at, 0.5f, new Vector2(1f, 1.15f));
                toy.GiveBack();
                return;
            }
        }
    }
}
