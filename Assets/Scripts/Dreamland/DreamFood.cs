using System.Collections.Generic;
using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// Something the friends eat, the fire burns or the cauldron cooks. Only on the island: eating it heals nobody and is never
    /// put in the player's inventory. Kind is the word the recipes use (Dream Kitchen).
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamFood : MonoBehaviour
    {
        public static readonly List<DreamFood> All = new();

        [Tooltip("candy, pumpkin, berries, marshmallow, or a dish.")]
        public string kind = "candy";
        [Tooltip("Its colour: the smoke it makes in the campfire, the bubbles in the cauldron, a slime that eats it.")]
        public Color colour = new(1f, 0.5f, 0.75f);
        [Tooltip("A cooked dish (friends like it even more).")]
        public bool dish;
        [Tooltip("All the colours at once (rainbow soup).")]
        public bool rainbow;
        [Tooltip("Where the eatable part is (the end of a stick). Empty = its middle.")]
        public Transform point;
        [Tooltip("Eaten, only the food is gone: the thing (the stick) stays in the hand.")]
        public bool staysInHand;

        public DreamToy Toy { get; private set; }
        /// <summary>Its supply takes it back when it's eaten; without one it's destroyed.</summary>
        public System.Action<DreamFood> Eaten;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        private void Awake() => Toy = GetComponent<DreamToy>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public Vector3 Middle => point != null ? point.position : Toy != null && Toy.Body != null ? Toy.Body.worldCenterOfMass : transform.position;

        /// <summary>Gone: eaten, burnt or cooked. Out of the hand first.</summary>
        public void Use()
        {
            if (!staysInHand && Toy != null && Toy.IsHeld) Toy.Grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)Toy.Grab);
            if (Eaten != null) Eaten(this);
            else if (!staysInHand) Destroy(gameObject);
        }
    }
}
