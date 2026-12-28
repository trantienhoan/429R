using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;


/// <summary>
/// Sends the controller's grip and trigger (0 to 1) to the hand's Animator ("Grip", "Trigger"). With the Knight hands'
/// poses (Tools > 429 Game > Player > Hand Poses: Grip + Trigger, user 2026-12-01) the grip closes the middle finger,
/// the pinky and the thumb, the trigger the index finger, and both together make the full fist.
/// </summary>
public class AnimateHandOnInput : MonoBehaviour
{
    public InputActionProperty pinchAnimationAction;
    public InputActionProperty gripAnimationAction;
    public Animator handAnimator;

    [Tooltip("While this hand holds something (a weapon, a lollipop, ...) it shows the full fist round it, as if the " +
             "grip and the trigger were both pressed (user 2026-12-01), so the index finger doesn't stick out of the " +
             "handle. Off: the buttons alone decide, holding or not.")]
    public bool fistWhileHolding = true;

    /// <summary>How closed it is then: a full fist, or less round a handle that lies in the palm (Hand On Handle sets it).</summary>
    [System.NonSerialized] public float heldClose = 1f;

    // The controller's interactors: the hand model sits under the controller, next to them.
    private readonly List<IXRSelectInteractor> interactors = new List<IXRSelectInteractor>();

    void Awake()
    {
        var controller = transform.parent != null ? transform.parent : transform;
        controller.GetComponentsInChildren(true, interactors);
    }

    // Update is called once per frame
    void Update()
    {
        float triggerValue = pinchAnimationAction.action.ReadValue<float>();
        float gripValue = gripAnimationAction.action.ReadValue<float>();
        if (fistWhileHolding && Holding())
        {
            triggerValue = heldClose;
            gripValue = heldClose;
        }
        handAnimator.SetFloat("Trigger", triggerValue);
        handAnimator.SetFloat("Grip", gripValue);
    }

    // Something in this hand (a teleport ray landing on the floor doesn't count).
    private bool Holding()
    {
        foreach (var interactor in interactors)
        {
            if (!(interactor is MonoBehaviour behaviour) || behaviour == null || !interactor.hasSelection) continue;
            if (interactor.firstInteractableSelected is BaseTeleportationInteractable) continue;
            return true;
        }
        return false;
    }
}
