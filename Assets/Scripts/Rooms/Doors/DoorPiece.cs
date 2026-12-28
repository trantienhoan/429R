using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Rooms
{
    /// <summary>
    /// A broken door's piece the player can pick up and throw (one plank and one metal piece of each door,
    /// plan/art/Doors/README.md, 2026-12-26). Its "Drop and Gone" FSM would shrink it and leave a pumpkin after 5 to 9
    /// seconds: that waits while it's held and starts over when it's let go, so it still leaves exactly one pumpkin. It
    /// can't be picked up once it shrinks. Held, it no longer goes with the rest of the pieces when those are cleared.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class DoorPiece : MonoBehaviour
    {
        [Tooltip("Its own Drop and Gone FSM.")]
        [SerializeField] private PlayMakerFSM dropAndGone;

        private XRGrabInteractable grab;
        private Transform home;
        private float size;

        private void Awake()
        {
            TryGetComponent(out grab);
            size = transform.localScale.x;
            grab.retainTransformParent = false;
            grab.enabled = CastleDoorSettings.Shared.PiecesCanBeGrabbed;
            grab.firstSelectEntered.AddListener(Held);
            grab.lastSelectExited.AddListener(LetGo);
        }

        // (Not in Awake: the door's FSM puts the pieces in their place just after.)
        private void Start()
        {
            // The pieces' parent goes after about 10 seconds; what's around it is the room's loose things.
            home = transform.parent != null ? transform.parent.parent : null;
        }

        private void Update()
        {
            if (grab.enabled && !grab.isSelected && transform.localScale.x < size * 0.98f) grab.enabled = false;
        }

        private void Held(SelectEnterEventArgs args)
        {
            if (dropAndGone != null) dropAndGone.enabled = false;
        }

        private void LetGo(SelectExitEventArgs args)
        {
            if (home != null && home.gameObject.activeInHierarchy) transform.SetParent(home, true);
            if (dropAndGone != null) dropAndGone.enabled = true;
        }
    }
}
