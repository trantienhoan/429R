using UnityEngine;

namespace Game.Themes
{
    /// <summary>
    /// A snowball's drawn face (user, 2026-12-09: "I want the face of them snow ball be 2D image, make them punchable,
    /// make them so people get annoyed just by looking at it, make at least 6 of them and swap randomly"). Each time the
    /// face shows it wears one of Faces at random, never the one picked just before: one mesh per face, all the same
    /// patch on the snowball's front with their UVs on another cell of the face atlas (Snow_Faces.png), so every face
    /// shares one material and batches. Set up by Tools > 429 Game > Theme > Christmas Setup > 22 Snowball Faces; the
    /// part is off on Halloween.
    /// The player's own drawings (the Face Workshop) are decided here too, first: with its choice on The Game's Own (the
    /// default) nothing changes; Game Faces Only keeps this one out of it (a face that tells the player something).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public class RandomFace : MonoBehaviour
    {
        [Tooltip("The faces to pick from (the same patch, each on another atlas cell).")]
        public Mesh[] faces = System.Array.Empty<Mesh>();
        [Tooltip("Never one of the player's own drawings: this face, or what's round it, tells the player something.")]
        public bool gameFacesOnly;

        // The last face picked by any snowball: the next one picks another.
        private static int last = -1;
        private MeshFilter filter;
        private FaceWorkshop.WornFace worn;

        /// <summary>The funny one it picked (Snow Mood goes back to it).</summary>
        public Mesh Picked { get; private set; }

        /// <summary>It wears one of the player's own drawings now.</summary>
        public bool WearsDrawing => worn != null && worn.Look != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => last = -1;

        private void OnEnable()
        {
            if (faces == null || faces.Length == 0) return;
            if (filter == null) filter = GetComponent<MeshFilter>();
            if (!gameFacesOnly && FaceWorkshop.FaceLooks.Dress(filter, faces[0], ref worn)) return;
            int n = faces.Length;
            int pick = Random.Range(0, n);
            if (n > 1 && pick == last) pick = (last + 1 + Random.Range(0, n - 1)) % n;
            last = pick;
            if (faces[pick] != null) filter.sharedMesh = Picked = faces[pick];
        }

        private void OnDestroy() => worn?.Forget();
    }
}
