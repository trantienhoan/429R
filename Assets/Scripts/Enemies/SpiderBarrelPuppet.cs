using System.Collections.Generic;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// What a spider barrel wears once it wakes (plan/art/Furniture/Barrels: hide, peek, unfold, brace, charge): the real
    /// spider's own model under it, in the skin of the season (its prefab wears it), with its belly small and hidden in the
    /// barrel, its face under the front lip and its eight legs out from under the foot; and a copy of the barrel's wood that
    /// can lean and bob while the barrel itself, with its collider, only rises and slides. Only looks and sounds: no
    /// colliders, no rigidbody, no brain. Made ahead of time (Make) and shown when the barrel wakes; nothing here allocates
    /// while it moves.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpiderBarrelPuppet : MonoBehaviour
    {
        // The spider's size under the barrel (its own model is 0.6 m wide). The Everyday one's legs are thin and its face is
        // small, so it's a little bigger under there; its front pair is thick already.
        private const float NewSize = 1.12f, OldSize = 1.32f, NewFront = 2.1f, OldFront = 1.3f;
        private const float BellySize = 0.2f;

        private class Leg
        {
            public readonly Transform[] bones = new Transform[4];
            public readonly float[] lengths = new float[4];
            // Each bone's turn that puts its length along +Y and its bend's axis along +Z.
            public readonly Quaternion[] settle = new Quaternion[4];
            public float yaw;
            public int group;
            // How soon it comes out (0 first), and where it leaves the barrel.
            public float late, hipOut;
        }

        private Transform wood, look, belly, spine, head;
        private MeshFilter woodMesh;
        private MeshRenderer woodLook;
        private readonly List<Leg> legs = new();
        private Quaternion headRest;
        private AudioSource voice, feet;
        private float halfWidth, stride, size = NewSize;

        /// <summary>Which of the spider's looks it wears (the name of its model): the one that falls out wears the same.</summary>
        public string Look { get; private set; }

        /// <summary>How far the barrel itself should stand over the floor now (metres): Tell and Run set it.</summary>
        public float Lift { get; private set; }

        /// <summary>Makes one for this barrel, hidden. Null when the spider's model isn't what it knows.</summary>
        public static SpiderBarrelPuppet Make(GameObject spider, MeshFilter barrel)
        {
            if (spider == null || barrel == null || !spider.TryGetComponent(out SpiderBrain brain) || brain.LookModels == null) return null;
            var made = new GameObject("Spider In The Barrel");
            // (Asleep from the start: nothing on the copy wakes.)
            made.SetActive(false);
            var t = made.transform;
            t.SetParent(barrel.transform, false);
            Vector3 size = barrel.transform.lossyScale;
            t.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            var puppet = made.AddComponent<SpiderBarrelPuppet>();
            if (puppet.Build(brain.LookModels, barrel, size)) return puppet;
            Destroy(made);
            return null;
        }

        private bool Build(Transform models, MeshFilter barrel, Vector3 barrelSize)
        {
            halfWidth = barrel.sharedMesh.bounds.extents.x * barrelSize.x;
            wood = new GameObject("Wood").transform;
            wood.SetParent(transform, false);
            wood.localScale = barrelSize;
            woodMesh = wood.gameObject.AddComponent<MeshFilter>();
            woodLook = wood.gameObject.AddComponent<MeshRenderer>();
            woodMesh.sharedMesh = barrel.sharedMesh;
            if (barrel.TryGetComponent(out MeshRenderer own))
            {
                woodLook.sharedMaterials = own.sharedMaterials;
                woodLook.shadowCastingMode = own.shadowCastingMode;
                woodLook.receiveShadows = own.receiveShadows;
            }

            look = Instantiate(models.gameObject, transform).transform;
            look.name = "Spider";
            look.localPosition = Vector3.zero;
            look.localRotation = Quaternion.identity;
            look.gameObject.SetActive(true);
            // One of its looks, as its brain picks one when it's born.
            var skins = look.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (skins.Length == 0) return false;
            var worn = skins[Random.Range(0, skins.Length)];
            foreach (var one in skins) if (one.gameObject.activeSelf && one.enabled) worn = one;
            worn.gameObject.SetActive(true);
            Look = worn.name;
            bool drawn = false;
            foreach (var m in worn.sharedMaterials) drawn |= BugFace.IsFaces(m);
            size = drawn ? NewSize : OldSize;
            look.localScale = models.localScale * size;
            foreach (var part in look.GetComponentsInChildren<Component>(true))
            {
                switch (part)
                {
                    case SkinnedMeshRenderer skin:
                        if (skin != worn) { Discard(skin.gameObject); break; }
                        // (Its bones go where its bind pose never had them.)
                        skin.updateWhenOffscreen = true;
                        BugFace.Wear(skin, BugMood.Attack);
                        break;
                    case Behaviour behaviour: behaviour.enabled = false; Discard(behaviour); break;
                    case Collider hit: hit.enabled = false; Discard(hit); break;
                    case Rigidbody body: body.isKinematic = true; Discard(body); break;
                }
                if (part is Transform) part.gameObject.tag = "Untagged";
            }

            belly = Find(look, "Butt");
            spine = Find(look, "Spine");
            head = Find(look, "Head");
            if (belly == null || spine == null || head == null) return false;
            headRest = Quaternion.Inverse(transform.rotation) * head.rotation;
            // Round the barrel, thicker than its own (it carries a barrel). The front pair is short on it: grown the most.
            foreach (bool right in new[] { false, true })
            {
                string end = right ? ".R" : ".L";
                float side = right ? 1f : -1f;
                if (!AddLeg("F_Up_0", end, side * 34f, right ? 0 : 1, 0f, 0.86f, 0.0585f, drawn ? NewFront : OldFront)) return false;
                if (!AddLeg("M_Up_0", end, side * 66f, right ? 1 : 0, 0.05f, 0.74f, 0.063f, 1.35f)) return false;
                if (!AddLeg("M2_Up_0", end, side * 102f, right ? 0 : 1, 0.25f, 0.74f, 0.095f, 1.2f)) return false;
                if (!AddLeg("B_Up_0", end, side * 141f, right ? 1 : 0, 0.4f, 0.74f, 0.087f, 1.2f)) return false;
            }

            voice = Speaker("Knock", 1f);
            feet = Speaker("Feet", 0.6f);
            Tell(0f);
            return true;
        }

        private bool AddLeg(string name, string end, float yaw, int group, float late, float hipOut, float lastLength, float grown)
        {
            var leg = new Leg { yaw = yaw, group = group, late = late, hipOut = hipOut };
            for (int i = 0; i < 4; i++)
                if ((leg.bones[i] = Find(head, name + (i + 1) + end)) == null) return false;
            leg.bones[0].localScale *= grown;
            // The way it lies in the model: out to its side and bent up and down, about one level axis.
            Vector3 outward = Vector3.ProjectOnPlane(leg.bones[3].position - leg.bones[0].position, transform.up).normalized;
            Vector3 axis = Vector3.Cross(transform.up, outward);
            for (int i = 0; i < 4; i++)
            {
                leg.lengths[i] = i < 3 ? Vector3.Distance(leg.bones[i].position, leg.bones[i + 1].position) / transform.lossyScale.y : lastLength * size * grown;
                Vector3 along = leg.bones[i].up;
                Vector3 bend = Vector3.ProjectOnPlane(axis, along).normalized;
                leg.settle[i] = Quaternion.Inverse(Quaternion.LookRotation(bend, along)) * leg.bones[i].rotation;
            }
            legs.Add(leg);
            return true;
        }

        private AudioSource Speaker(string name, float nearest)
        {
            var made = new GameObject(name);
            made.transform.SetParent(transform, false);
            made.transform.localPosition = Vector3.up * 0.3f;
            var source = made.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = nearest;
            source.maxDistance = 15f;
            return source;
        }

        /// <summary>The spiral eyes, the angry ones (nothing on a spider without drawn faces).</summary>
        public void Face(BugMood mood)
        {
            foreach (var skin in look.GetComponentsInChildren<SkinnedMeshRenderer>()) BugFace.Wear(skin, mood);
        }

        public void Knock(AudioClip clip, float volume)
        {
            if (clip != null) voice.PlayOneShot(clip, volume);
        }

        /// <summary>The patter of its feet, from now on.</summary>
        public void Patter(AudioClip loop, float volume)
        {
            if (loop == null) return;
            feet.clip = loop;
            feet.volume = volume;
            feet.loop = true;
            feet.pitch = 1.25f;
            feet.Play();
        }

        // ---- Its poses ----

        // The warning's parts, in shares of it: 0.25, 0.65 and 0.95 of 0.95 seconds.
        private const float PeekShare = 0.263f, UnfoldShare = 0.684f;

        /// <summary>The share of the warning at which its second knock comes.</summary>
        public static float SecondKnock => PeekShare;

        /// <summary>
        /// The warning, 0 to 1. Peek: the front lip lifts, two eyes and the front toes. Unfold: it stands up on eight legs.
        /// Brace: its knees bend, and it holds still.
        /// </summary>
        public void Tell(float share, float stand = 0.08f)
        {
            float peek = Smooth(share / PeekShare);
            float out01 = Smooth((share - PeekShare) / (UnfoldShare - PeekShare));
            float brace = Smooth((share - UnfoldShare) / 0.16f);
            // It pops up a little too far, and settles.
            float hop = Mathf.Sin(Mathf.Clamp01((share - PeekShare) / (UnfoldShare - PeekShare)) * Mathf.PI) * 0.25f * out01;
            Lift = stand * (0.22f * peek + (0.78f + hop) * out01 - 0.34f * brace);
            // The jolt of each knock: a quick shake that dies away.
            float jolt = Jolt(share / PeekShare) + Jolt((share - PeekShare) / PeekShare);
            float lean = 6.5f * peek - 1.5f * out01 - 6f * brace;
            Pose(peek, out01, brace, lean, jolt, 0f);
        }

        /// <summary>The rush: two groups of four feet in turn, the front lip a little up so its face shows.</summary>
        public void Run(float speed, float stand = 0.08f)
        {
            Lift = stand;
            stride += Time.deltaTime * Mathf.PI * 2f * Mathf.Clamp(speed * 1.55f, 3f, 8f);
            Pose(1f, 1f, 0f, 6.5f, 0f, 1f);
        }

        /// <summary>Folded away again (the warning is called off): 1 as it stood, 0 all in.</summary>
        public void Fold(float share, float stand = 0.08f)
        {
            Lift = stand * Smooth(share);
            Pose(Smooth(share), Smooth(share), 0f, 0f, 0f, 0f);
        }

        private void Pose(float peek, float out01, float brace, float lean, float jolt, float run)
        {
            float bob = run * Mathf.Abs(Mathf.Sin(stride)) * 0.018f;
            // The wood leans about its back edge (lip up) or its front edge (nose down), so it never sinks into the floor.
            float edge = lean >= 0f ? -halfWidth * 0.8f : halfWidth * 0.8f;
            Quaternion turn = Quaternion.Euler(-lean, 0f, jolt * 3.2f + run * 2f * Mathf.Sin(stride));
            var pivot = new Vector3(0f, 0f, edge);
            wood.localPosition = pivot - turn * pivot + new Vector3(jolt * 0.008f, bob, 0f);
            wood.localRotation = turn;

            // Its face: up in the barrel, then low in the gap (the floor hides its chin), then out under the lip.
            var inside = new Vector3(0f, 0.24f, -halfWidth * 0.35f);
            var low = new Vector3(0f, -0.07f, -halfWidth * 0.12f);
            var front = new Vector3(0f, 0.05f - 0.02f * brace + bob, halfWidth * 0.5f);
            Vector3 at = Vector3.Lerp(Vector3.Lerp(inside, low, peek), front, out01);
            belly.localScale = Vector3.one * BellySize;
            belly.position = transform.TransformPoint(new Vector3(0f, 0.26f, 0f));
            spine.localScale = Vector3.one / BellySize;
            head.position = transform.TransformPoint(at);
            head.rotation = transform.rotation * Quaternion.Euler(Mathf.Lerp(-6f, 2f, out01) + 5f * brace, 0f, run * 3f * Mathf.Sin(stride)) * headRest;

            foreach (var leg in legs) PoseLeg(leg, peek, out01, run, at);
        }

        private void PoseLeg(Leg leg, float peek, float out01, float run, Vector3 face)
        {
            bool front = Mathf.Abs(leg.yaw) < 45f;
            // Front feet peek out with the eyes; the rest follow, the back ones last.
            float early = leg.late < 0.1f ? 0.38f * peek : 0f;
            float show = Mathf.Max(early, Smooth((out01 - leg.late * 0.5f) / (1f - leg.late * 0.5f)));
            float phase = stride + leg.group * Mathf.PI;
            float yaw = leg.yaw + run * Mathf.Sin(phase) * 15f * (leg.yaw > 0f ? -1f : 1f);
            float step = run * Mathf.Max(0f, Mathf.Cos(phase)) * 0.07f;
            Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
            float rim = halfWidth * leg.hipOut;
            float height = Mathf.Lerp(0.02f, 0.03f, out01);
            Vector3 hip = heading * Vector3.forward * Mathf.Lerp(rim * 0.35f, rim, show) + Vector3.up * Mathf.Lerp(0.16f, height, show);
            // Folded: up inside the barrel and back down along itself.
            float a2 = Mathf.Lerp(-80f, front ? 38f : -22f, show), a3 = Mathf.Lerp(-86f, front ? -62f : -70f, show), a4 = Mathf.Lerp(-88f, -84f, show);
            float down = leg.lengths[1] * Mathf.Sin(a2 * Mathf.Deg2Rad) + leg.lengths[2] * Mathf.Sin(a3 * Mathf.Deg2Rad) + leg.lengths[3] * Mathf.Sin(a4 * Mathf.Deg2Rad);
            // The first part stands as steep as its foot needs to touch the floor (the barrel stands Lift over it).
            float a1 = Mathf.Asin(Mathf.Clamp((-Lift + step - hip.y - down) / leg.lengths[0], -0.98f, 0.98f)) * Mathf.Rad2Deg;
            leg.bones[0].position = transform.TransformPoint(hip);
            Quaternion bend = transform.rotation * heading;
            Aim(leg, 0, bend, a1);
            Aim(leg, 1, bend, a2);
            Aim(leg, 2, bend, a3);
            Aim(leg, 3, bend, a4);
        }

        private static void Aim(Leg leg, int bone, Quaternion heading, float up)
        {
            // Its length up this many degrees along the heading; its bend's axis level, across it.
            Vector3 along = heading * new Vector3(0f, Mathf.Sin(up * Mathf.Deg2Rad), Mathf.Cos(up * Mathf.Deg2Rad));
            leg.bones[bone].rotation = Quaternion.LookRotation(heading * Vector3.right, along) * leg.settle[bone];
        }

        private static float Jolt(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * 26f) * (1f - t) * (1f - t);

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static Transform Find(Transform under, string name)
        {
            if (under.name == name) return under;
            for (int i = 0; i < under.childCount; i++)
            {
                var found = Find(under.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void Discard(Object part)
        {
            if (Application.isPlaying) Destroy(part);
            else DestroyImmediate(part);
        }
    }
}
