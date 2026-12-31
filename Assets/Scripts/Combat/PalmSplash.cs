using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The sparks where the palm beam hits, in the palm power's colour (Palm Colours). On Prefabs/Player/Palm_Beam_Hit, the
    /// beam's own copy of the Fairy's dart hit (Set Up Palm Colours): the Fairy's darts and the finger drawings keep theirs.
    /// </summary>
    [DisallowMultipleComponent]
    public class PalmSplash : MonoBehaviour
    {
        private PalmTint tint;

        private void OnEnable() => (tint ??= new PalmTint(gameObject)).Listen();

        private void OnDisable() => tint?.Stop();

        private void Update() => tint.Step();
    }
}
