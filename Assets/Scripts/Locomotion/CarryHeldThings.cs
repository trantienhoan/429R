using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Locomotion
{
    /// <summary>
    /// Keeps what the player holds moving with them: when the player turns or moves by the controls (snap or smooth
    /// turning, walking with the stick or by swinging the arms, a teleport, being thrown by a big hit, the camera
    /// shaking), whatever is in their hands is carried along at once, so its speed is only what the hands themselves
    /// do. Without it a held weapon has to whip round to catch up with every turn (a snap turn swings it across 45
    /// degrees in one physics step), and hits as hard as a swing - enemies hurt, things broken, the weapon's own hit
    /// puffs - though the player never swung it. Goes on the XR Origin.
    /// After a jump (any teleport) it doesn't wait for the next physics step: when a frame came first, a thing held with
    /// a full fist (grip and trigger) was found far from its hand and let go there (Fist: No Far Grab Trigger). A thing
    /// grabbed just before the jump is still being eased into the hand, so it is eased from its new spot.
    /// </summary>
    // Before the XR Interaction Manager (-105) moves held things towards the hands in FixedUpdate, and checks in Update
    // what each hand may still hold.
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public class CarryHeldThings : MonoBehaviour
    {
        // Moved (m) or turned (degrees) this much since the last physics step: a jump, not walking or smooth turning.
        private const float Jump = 0.25f, JumpTurn = 20f;
        // For this long (seconds) after a jump, physics still glides what follows a hand directly over from the old place.
        private const float Settle = 0.1f;

        private readonly List<XRBaseInteractor> hands = new();
        private readonly HashSet<Rigidbody> carried = new();
        private Transform space;
        private Vector3 lastPosition;
        private Quaternion lastRotation;
        private bool hasLast;
        private float jumpedAt = -1f;

        private void OnEnable()
        {
            var origin = GetComponent<XROrigin>();
            if (origin == null) origin = FindAnyObjectByType<XROrigin>();
            // The play area the hands are tracked in: it moves and turns with the player, and shakes with the camera.
            space = origin != null && origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : transform;
            (origin != null ? origin.transform : transform).GetComponentsInChildren(true, hands);
            hasLast = false;
        }

        private void Update()
        {
            CarryAfterJump();
            if (jumpedAt >= 0f && Time.time - jumpedAt <= Settle) PutInHands();
        }

        private void FixedUpdate()
        {
            CarryAfterJump();
            space.GetPositionAndRotation(out var position, out var rotation);
            if (hasLast && (position != lastPosition || rotation != lastRotation)) Carry(position, rotation, false);
            lastPosition = position;
            lastRotation = rotation;
            hasLast = true;
        }

        private void CarryAfterJump()
        {
            if (!hasLast) return;
            space.GetPositionAndRotation(out var position, out var rotation);
            if ((position - lastPosition).sqrMagnitude < Jump * Jump && Quaternion.Angle(rotation, lastRotation) < JumpTurn) return;
            Carry(position, rotation, true);
            // Seen (and found by the hand) there this frame already.
            foreach (var body in carried) body.transform.SetPositionAndRotation(body.position, body.rotation);
            if (carried.Count > 0) Physics.SyncTransforms();
            jumpedAt = Time.time;
            PutInHands();
            lastPosition = position;
            lastRotation = rotation;
        }

        // Bombs, the bow, hammers: they follow the hand directly, so after a jump they may have come along already, all the way
        // or part of it. Each goes exactly where its hand holds it, and the drawn string of a bow to the hand that draws it.
        private void PutInHands()
        {
            bool any = false;
            foreach (var hand in hands)
            {
                if (hand == null || !hand.isActiveAndEnabled || !hand.hasSelection) continue;
                foreach (var held in hand.interactablesSelected)
                {
                    if (held is not XRGrabInteractable grab || grab == null || !grab.TryGetComponent<Rigidbody>(out var body)
                        || grab.movementType != XRBaseInteractable.MovementType.Instantaneous) continue;
                    var to = hand.GetAttachTransform(grab);
                    var hold = grab.GetAttachTransform(hand);
                    var turn = to.rotation * Quaternion.Inverse(hold.rotation);
                    var pose = new Pose(to.position + turn * (grab.transform.position - hold.position), turn * grab.transform.rotation);
                    body.position = pose.position;
                    body.rotation = pose.rotation;
                    grab.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    grab.SetTargetPose(pose);
                    any = true;
                }
            }
            if (!any) return;
            foreach (var hand in hands)
            {
                if (hand == null || !hand.isActiveAndEnabled || !hand.hasSelection) continue;
                foreach (var held in hand.interactablesSelected)
                {
                    if (held == null || held.transform.TryGetComponent<Rigidbody>(out _)) continue;
                    var on = held.transform.GetComponentInParent<XRGrabInteractable>();
                    if (on != null && on.isSelected) held.transform.position = hand.transform.position;
                }
            }
            Physics.SyncTransforms();
        }

        // Each held thing goes where it was in the play area, now that the play area has moved or turned.
        private void Carry(Vector3 position, Quaternion rotation, bool jumped)
        {
            var turn = rotation * Quaternion.Inverse(lastRotation);
            carried.Clear();
            foreach (var hand in hands)
            {
                if (hand == null || !hand.isActiveAndEnabled || !hand.hasSelection) continue;
                foreach (var held in hand.interactablesSelected)
                {
                    if (held == null || !held.transform.TryGetComponent<Rigidbody>(out var body) || !carried.Add(body)) continue;
                    var grab = jumped ? held as XRGrabInteractable : null;
                    body.position = position + turn * (body.position - lastPosition);
                    body.rotation = turn * body.rotation;
                    // Eased into the hand from where it is now (the toolkit's own spot may have come along already too).
                    if (grab != null) grab.SetTargetPose(new Pose(body.position, body.rotation));
                    if (body.isKinematic) continue;
                    // The hands' own swing keeps its direction in the play area.
                    body.linearVelocity = turn * body.linearVelocity;
                    body.angularVelocity = turn * body.angularVelocity;
                }
            }
        }
    }
}
