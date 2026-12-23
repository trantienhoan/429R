using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>A record for the gramophone: its songs, played in turn. No songs = the quiet one.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DreamToy))]
    public class DreamRecord : MonoBehaviour
    {
        public string title = "Cozy Halloween";
        public AudioClip[] songs = System.Array.Empty<AudioClip>();
        [Range(0f, 1f)] public float volume = 0.7f;
        [Tooltip("Heard softly under the songs (fire and rain).")]
        public AudioClip under;
        [Range(0f, 1f)] public float underVolume = 0.4f;

        private DreamToy toy;
        public DreamToy Toy => toy != null ? toy : toy = GetComponent<DreamToy>();
    }
}
