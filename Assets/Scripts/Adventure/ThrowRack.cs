using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Game.Adventure
{
    /// <summary>
    /// Something to throw, always there (Wide Rooms): a ball hangs in reach, and once a hand took it the next one comes. Never
    /// more than a few lie about. They're the encounter's: worth nothing, gone with it.
    /// </summary>
    public class ThrowRack : MonoBehaviour
    {
        private const int MostLoose = 3;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private GameObject looks, puff;
        private float size, refill, emptyAt;
        private Color? tint;
        private XRGrabInteractable hangs;
        private readonly List<XRGrabInteractable> loose = new();

        /// <summary>What the encounter made of it: a paint's number.</summary>
        public int Mark { get; private set; } = -1;
        /// <summary>The one that hangs ready (tests), or null.</summary>
        public XRGrabInteractable Ready => hangs;

        public static ThrowRack Make(Transform parent, GameObject looks, Vector3 at, float size, float refill, GameObject puff, Color? tint = null, int mark = -1)
        {
            if (looks == null) return null;
            var go = new GameObject("Throw Rack");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var made = go.AddComponent<ThrowRack>();
            made.looks = looks;
            made.size = size;
            made.refill = refill;
            made.puff = puff;
            made.tint = tint;
            made.Mark = mark;
            return made;
        }

        /// <summary>This thing came from here.</summary>
        public bool Gave(GameObject thing)
        {
            if (thing == null) return false;
            if (hangs != null && hangs.gameObject == thing) return true;
            foreach (var one in loose) if (one != null && one.gameObject == thing) return true;
            return false;
        }

        /// <summary>One of its own is used up.</summary>
        public void Spend(GameObject thing)
        {
            if (!Gave(thing)) return;
            loose.RemoveAll(one => one == null || one.gameObject == thing);
            if (thing.TryGetComponent(out XRGrabInteractable grab)) LooseProp.LetGo(grab);
            Destroy(thing);
        }

        private void Update()
        {
            if (hangs != null)
            {
                if (hangs.TryGetComponent(out HangsInReach reach) && !reach.Taken) return;
                loose.Add(hangs);
                hangs = null;
                emptyAt = Time.time;
            }
            if (Time.time < emptyAt + refill) return;
            loose.RemoveAll(one => one == null);
            if (loose.Count >= MostLoose)
            {
                var old = loose.Find(one => !one.isSelected);
                if (old == null) return;
                Puff(old.transform.position, 0.3f);
                loose.Remove(old);
                Destroy(old.gameObject);
            }
            hangs = LooseProp.Make("Throw Ball", looks, transform.parent, transform.position, size, true, 8f);
            HangsInReach.Make(hangs.gameObject, transform.position);
            if (tint.HasValue)
            {
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColor, tint.Value);
                foreach (var r in hangs.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
            }
            Puff(transform.position, 0.25f);
        }

        private void Puff(Vector3 at, float big)
        {
            if (puff != null) Game.EffectPool.Play(puff, at, big);
        }

        /// <summary>All of it goes; one in the player's hand soon after they let it go.</summary>
        public void Close()
        {
            if (hangs != null) loose.Add(hangs);
            hangs = null;
            foreach (var one in loose)
            {
                if (one == null) continue;
                if (one.isSelected)
                {
                    one.transform.SetParent(transform.parent != null ? transform.parent.parent : null, true);
                    one.gameObject.AddComponent<GoneAfterUse>();
                    continue;
                }
                Puff(one.transform.position, 0.3f);
                Destroy(one.gameObject);
            }
            loose.Clear();
            Destroy(gameObject);
        }

        // (The room is cleared in the middle of it: a ball that was in a hand once isn't the encounter's child any more.)
        private void OnDestroy()
        {
            foreach (var one in loose)
            {
                if (one == null) continue;
                if (one.isSelected) one.gameObject.AddComponent<GoneAfterUse>();
                else Destroy(one.gameObject);
            }
        }
    }
}
