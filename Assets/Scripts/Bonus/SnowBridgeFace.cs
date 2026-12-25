using Game.Enemies;
using UnityEngine;

namespace Game.Bonus
{
    /// <summary>
    /// The Snowman Bridge host's drawn face (user, 2026-12-25: "faces that can swap to show its status"): the snowman boss's
    /// drawings. He smiles behind his hands while he sings, bares his teeth when he turns round to look, laughs at a fall and
    /// when time's up, and goes dizzy when the player wins. Only looks: it reads his arms' pose and changes nothing.
    /// On Snowman_Head/Snow_Face in Prefabs/Bonus/Snowman_Bridge, put there by Tools > 429 Game > Theme > Christmas Setup >
    /// 34 New Snow Props.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public class SnowBridgeFace : MonoBehaviour
    {
        [Tooltip("The same patch of his head once per drawing, in Snow Boss Face's order: calm, attack, roar, hurt, laugh, dizzy, dead, spew.")]
        public Mesh[] faces = System.Array.Empty<Mesh>();

        private MeshFilter filter;
        private SnowmanArms arms;
        private DarumaStage stage;

        /// <summary>The face he shows now.</summary>
        public SnowBossFace.Mood Shown { get; private set; }

        private void Awake()
        {
            filter = GetComponent<MeshFilter>();
            stage = GetComponentInParent<DarumaStage>(true);
            arms = GetComponentInParent<SnowmanArms>(true);
            if (arms == null && stage != null) arms = stage.GetComponentInChildren<SnowmanArms>(true);
        }

        private void OnEnable() => Show(Reading());

        private void LateUpdate()
        {
            var mood = Reading();
            if (mood != Shown) Show(mood);
        }

        private SnowBossFace.Mood Reading()
        {
            if (stage != null && stage.Won) return SnowBossFace.Mood.Dizzy;
            return arms == null ? SnowBossFace.Mood.Calm : arms.Current switch
            {
                SnowmanArms.Pose.Guard => SnowBossFace.Mood.Attack,
                SnowmanArms.Pose.Laugh => SnowBossFace.Mood.Laugh,
                _ => SnowBossFace.Mood.Calm,
            };
        }

        private void Show(SnowBossFace.Mood mood)
        {
            if ((int)mood >= faces.Length || faces[(int)mood] == null) return;
            filter.sharedMesh = faces[(int)mood];
            Shown = mood;
        }
    }
}
