using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Game.Dreamland
{
    /// <summary>Moving the player's own rig there and back, and everything that is put to sleep meanwhile.</summary>
    public static class DreamTravel
    {
        public static float Yaw(Transform head)
        {
            var f = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            return f.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(f).eulerAngles.y : 0f;
        }

        /// <summary>The feet on Spot, facing Yaw; the head keeps its place in the room and its height (as the gates do it).</summary>
        public static bool Place(XROrigin origin, Vector3 spot, float? yaw)
        {
            if (origin == null || origin.Camera == null) return false;
            var head = origin.Camera.transform;
            var body = origin.GetComponent<CharacterController>();
            bool bodyWas = body != null && body.enabled;
            if (bodyWas) body.enabled = false;
            if (origin.TryGetComponent<Game.Combat.PlayerLaunch>(out var launch)) launch.Stop();
            if (yaw.HasValue) origin.RotateAroundCameraUsingOriginUp(Mathf.DeltaAngle(Yaw(head), yaw.Value));
            var to = origin.transform.position + new Vector3(spot.x - head.position.x, 0f, spot.z - head.position.z);
            to.y = spot.y;
            origin.transform.position = to;
            Physics.SyncTransforms();
            if (bodyWas) body.enabled = true;
            return true;
        }

        private static readonly List<XRBaseInteractor> hands = new();
        private static readonly List<IXRSelectInteractable> held = new();

        /// <summary>Both hands let go of what they hold (or only of what's under Of). It drops where it is, not thrown.</summary>
        public static int LetGo(XROrigin origin, Transform of = null)
        {
            if (origin == null) return 0;
            int count = 0;
            origin.GetComponentsInChildren(true, hands);
            foreach (var hand in hands)
            {
                if (hand.interactionManager == null || !hand.hasSelection) continue;
                held.Clear();
                held.AddRange(hand.interactablesSelected);
                foreach (var thing in held)
                {
                    if (thing is not Component c || (of != null && !c.transform.IsChildOf(of) && c.GetComponent<DreamToy>() == null)) continue;   // (a held toy has no parent)
                    bool threw = false;
                    var grab = thing as XRGrabInteractable;
                    if (grab != null) { threw = grab.throwOnDetach; grab.throwOnDetach = false; }
                    hand.interactionManager.SelectExit((IXRSelectInteractor)hand, thing);
                    if (grab != null) grab.throwOnDetach = threw;
                    count++;
                }
            }
            held.Clear();
            hands.Clear();
            return count;
        }
    }

    /// <summary>
    /// What was switched off for a visit, and how it was before: put back exactly so, in reverse order. Only what was on is
    /// switched off, and only what's still there comes back.
    /// </summary>
    public class DreamSuspend
    {
        private readonly List<(Object thing, bool was)> list = new();

        public int Count => list.Count;

        public void Off(Behaviour b)
        {
            if (b == null || !b.enabled) return;
            list.Add((b, true));
            b.enabled = false;
        }

        public void Off(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            list.Add((go, true));
            go.SetActive(false);
        }

        /// <summary>Music that isn't in a place (2D): it waits where it is.</summary>
        public void Hush(AudioSource a)
        {
            if (a == null || !a.isPlaying) return;
            list.Add((a, true));
            a.Pause();
        }

        public void Restore()
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var (thing, was) = list[i];
                if (thing == null) continue;
                if (thing is AudioSource a) a.UnPause();
                else if (thing is Behaviour b) b.enabled = was;
                else if (thing is GameObject go) go.SetActive(was);
            }
            list.Clear();
        }
    }
}
