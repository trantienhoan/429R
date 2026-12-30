using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Weapons
{
    /// <summary>
    /// A thing for one hand, squeezed by both: the hand that took it last has it. The other one can't take it back until it has
    /// let go and squeezes again. Without this the two hands take it from each other many times a second, and it hangs between
    /// them (the metal chair; GPT's fifth pass, 2026-12-30: plan/game/429-Grips-Pass-5.md).
    /// It changes nothing about how or where the thing is held. Goes on its root, next to the XR Grab Interactable. Tools > 429
    /// Game > Weapons > Grip Trials > Metal Chair Held Where You Touch It.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class LastHandHolds : MonoBehaviour, IXRSelectFilter
    {
        private XRGrabInteractable grab;
        // The hands it was taken from, still squeezed.
        private readonly List<XRBaseInputInteractor> lost = new();

        public bool canProcess => isActiveAndEnabled;

        private void Awake() => grab = GetComponent<XRGrabInteractable>();

        private void OnEnable()
        {
            grab.selectFilters.Add(this);
            grab.selectExited.AddListener(OnLeft);
        }

        private void OnDisable()
        {
            grab.selectFilters.Remove(this);
            grab.selectExited.RemoveListener(OnLeft);
            lost.Clear();
        }

        // Out of a hand that still squeezes: another hand took it (or something took it away).
        private void OnLeft(SelectExitEventArgs args)
        {
            if (args.interactorObject is XRBaseInputInteractor hand && Squeezes(hand) && !lost.Contains(hand)) lost.Add(hand);
        }

        private void Update()
        {
            for (int i = lost.Count - 1; i >= 0; i--)
                if (lost[i] == null || !Squeezes(lost[i])) lost.RemoveAt(i);
        }

        private static bool Squeezes(XRBaseInputInteractor hand) => hand.logicalSelectState.active;

        /// <summary>Asked before a hand takes it, and while it has it.</summary>
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            for (int i = 0; i < lost.Count; i++)
                if (ReferenceEquals(lost[i], interactor)) return !Squeezes(lost[i]);
            return true;
        }
    }
}
