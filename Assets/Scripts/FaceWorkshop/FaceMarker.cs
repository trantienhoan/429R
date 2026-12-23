using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.FaceWorkshop
{
    /// <summary>
    /// A pen (or the eraser) of the painting booth: either hand takes it off its place, its tip draws on the Face Board. Let
    /// go anywhere, it floats back to its place, so it can't get lost. It weighs nothing, hits nothing and hurts nobody.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class FaceMarker : MonoBehaviour
    {
        [Tooltip("The point that draws.")]
        public Transform tip;
        [Tooltip("It rubs out instead.")]
        public bool eraser;
        [Tooltip("What shows the ink's colour.")]
        public Renderer inkLook;
        [Min(0.05f)] public float homeSeconds = 0.35f;

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static MaterialPropertyBlock block;
        private Vector3 homeAt, from;
        private Quaternion homeTurn, fromTurn;
        private Transform home;
        private float back = 1f;

        public XRGrabInteractable Grab { get; private set; }
        public bool Held => Grab != null && Grab.isSelected;
        /// <summary>The hand that holds it: 0 left, 1 right, -1 none.</summary>
        public int Hand { get; private set; } = -1;

        private void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            home = transform.parent;
            homeAt = transform.localPosition;
            homeTurn = transform.localRotation;
            Grab.selectEntered.AddListener(OnTaken);
            Grab.selectExited.AddListener(OnLetGo);
        }

        private void OnDestroy()
        {
            if (Grab == null) return;
            Grab.selectEntered.RemoveListener(OnTaken);
            Grab.selectExited.RemoveListener(OnLetGo);
        }

        private void OnTaken(SelectEnterEventArgs args)
        {
            back = 1f;
            Hand = -1;
            var by = args.interactorObject?.transform;
            for (int i = 0; i < 2 && by != null; i++)
            {
                var hand = FaceBoard.Hand(i);
                if (hand != null && by.IsChildOf(hand.transform)) Hand = i;
            }
        }

        private void OnLetGo(SelectExitEventArgs args)
        {
            Hand = -1;
            back = 0f;
        }

        private void Update()
        {
            if (Held || back >= 1f) return;
            if (home != null && transform.parent != home) transform.SetParent(home, true);
            if (back <= 0f)
            {
                from = transform.localPosition;
                fromTurn = transform.localRotation;
            }
            back = Mathf.Min(1f, back + Time.unscaledDeltaTime / homeSeconds);
            float e = back * back * (3f - 2f * back);
            transform.localPosition = Vector3.Lerp(from, homeAt, e);
            transform.localRotation = Quaternion.Slerp(fromTurn, homeTurn, e);
        }

        /// <summary>Out of the hand, back in its place at once.</summary>
        public void GiveBack()
        {
            if (Held && Grab.interactionManager != null) Grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)Grab);
            if (home != null && transform.parent != home) transform.SetParent(home, true);
            transform.localPosition = homeAt;
            transform.localRotation = homeTurn;
            back = 1f;
        }

        public void ShowInk(Color c)
        {
            if (inkLook == null) return;
            block ??= new MaterialPropertyBlock();
            inkLook.GetPropertyBlock(block);
            block.SetColor(BaseColour, c);
            inkLook.SetPropertyBlock(block);
        }
    }
}
