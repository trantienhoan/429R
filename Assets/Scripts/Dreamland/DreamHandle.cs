using System;
using Game.Combat;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Dreamland
{
    /// <summary>
    /// A part a hand takes hold of and pulls while the thing itself stays put (the slingshot's pouch, the rod's reel). Pull is
    /// how far that hand has moved since it took hold, so it works the same near and with the far ray, seated or standing.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class DreamHandle : MonoBehaviour
    {
        public event Action<DreamHandle> Taken;
        public event Action<DreamHandle> LetGo;

        public bool IsHeld => hand != null;
        public Fist Hand => hand;
        /// <summary>How far the hand has moved since it took hold, in world metres (the player walking doesn't count).</summary>
        public Vector3 Pull => hand == null ? Vector3.zero : Turn(hand) * (Spot(hand) - from);

        private XRSimpleInteractable grab;
        private Fist hand;
        private Vector3 from;

        private void Awake()
        {
            grab = GetComponent<XRSimpleInteractable>();
            grab.selectEntered.AddListener(OnTaken);
            grab.selectExited.AddListener(OnLetGo);
        }

        private void OnDestroy()
        {
            grab.selectEntered.RemoveListener(OnTaken);
            grab.selectExited.RemoveListener(OnLetGo);
        }

        private void OnDisable() => End();

        // The hand in its play area, so walking or turning with it held pulls nothing.
        private static Vector3 Spot(Fist f) => f.transform.parent != null ? f.transform.parent.InverseTransformPoint(f.transform.position) : f.transform.position;
        private static Quaternion Turn(Fist f) => f.transform.parent != null ? f.transform.parent.rotation : Quaternion.identity;

        private void OnTaken(SelectEnterEventArgs args)
        {
            hand = null;
            if (args.interactorObject is Component by)
                for (int i = 0; i < DreamHands.Count; i++)
                    if (by.transform.IsChildOf(DreamHands.Get(i).transform)) hand = DreamHands.Get(i);
            if (hand == null) return;
            from = Spot(hand);
            Taken?.Invoke(this);
        }

        private void OnLetGo(SelectExitEventArgs args) => End();

        private void End()
        {
            if (hand == null) return;
            LetGo?.Invoke(this);   // (Pull still reads true in here)
            hand = null;
        }

        /// <summary>Out of the hand.</summary>
        public void Drop()
        {
            if (grab != null && grab.isSelected && grab.interactionManager != null) grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            End();
        }
    }
}
