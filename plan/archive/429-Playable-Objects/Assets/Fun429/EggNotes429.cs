using Game.Combat;
using UnityEngine;

namespace Game.Fun429
{
    // Put ONLY on the Lair_Roach_Eggs pile, never on the shared egg model.
    [DisallowMultipleComponent]
    public sealed class EggNotes429 : MonoBehaviour
    {
        [SerializeField] AudioClip bloop;
        [SerializeField, Range(0, 1)] float volume = .42f;
        [SerializeField, Min(.1f)] float toolSpeed = 2.5f;
        static readonly float[] Notes = { 1f, 1.12246f, 1.25992f, 1.49831f, 1.68179f };
        CapsuleCollider[] eggs;
        Renderer[][] looks;
        bool[][] original;
        bool[] popped;
        AudioSource voice;
        int count;
        public int PoppedCount => count;

        void Awake()
        {
            eggs = GetComponentsInChildren<CapsuleCollider>(true);
            if (eggs.Length != Notes.Length || GetComponentInParent<Rigidbody>() != null)
            {
                Reject();
                return;
            }
            looks = new Renderer[eggs.Length][];
            original = new bool[eggs.Length][];
            popped = new bool[eggs.Length];
            for (int i = 0; i < eggs.Length; ++i)
            {
                var egg = eggs[i];
                looks[i] = egg.GetComponentsInChildren<Renderer>(true);
                if (egg.transform.parent != transform || egg.isTrigger || !egg.enabled ||
                    egg.attachedRigidbody != null || looks[i].Length == 0 ||
                    egg.GetComponentsInChildren<Collider>(true).Length != 1 ||
                    egg.GetComponent<EggNoteContact429>() != null)
                {
                    Reject();
                    return;
                }
                original[i] = new bool[looks[i].Length];
                for (int j = 0; j < looks[i].Length; ++j)
                    original[i][j] = looks[i][j].enabled;
            }
            if (bloop != null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 1;
                voice.dopplerLevel = 0;
                voice.minDistance = 1;
                voice.maxDistance = 8;
                voice.clip = bloop;
            }
            for (int i = 0; i < eggs.Length; ++i)
                eggs[i].gameObject.AddComponent<EggNoteContact429>().Bind(this, i);
        }

        void Reject()
        {
            eggs = null;
            enabled = false;
            Debug.LogWarning("EggNotes429 skipped an unexpected pile. Check all five egg children.", this);
        }

        void OnEnable()
        {
            if (eggs != null) Fist.Landed += Punch;
        }

        void OnDisable()
        {
            Fist.Landed -= Punch;
            if (voice != null) voice.Stop();
        }

        void Punch(Fist.PunchLanded hit)
        {
            if (hit.Hit == null) return;
            for (int i = 0; i < eggs.Length; ++i)
                if (hit.Hit == eggs[i])
                {
                    if (Pop(i) && hit.By != null) hit.By.DamageBuzz(1);
                    return;
                }
        }

        internal void Contact(int i, Collision hit)
        {
            if (!isActiveAndEnabled || hit.rigidbody == null || Fist.IsFistBall(hit.rigidbody)) return;
            if (hit.relativeVelocity.sqrMagnitude >= toolSpeed * toolSpeed && HeldThings.ByPlayer(hit))
                Pop(i);
        }

        bool Pop(int i)
        {
            if (popped[i] || eggs[i] == null || !eggs[i].enabled) return false;
            popped[i] = true;
            eggs[i].enabled = false;
            foreach (var r in looks[i]) if (r != null) r.enabled = false;
            if (voice != null)
            {
                voice.pitch = Notes[count];
                voice.volume = volume;
                voice.Play();
            }
            ++count;
            return true;
        }

        // Use on a NEW pooled spawn only. Do not reset when resuming a paused room.
        public void ResetForNewSpawn()
        {
            if (eggs == null) return;
            if (voice != null) voice.Stop();
            for (int i = 0; i < eggs.Length; ++i)
            {
                if (!popped[i]) continue;
                popped[i] = false;
                if (eggs[i] != null) eggs[i].enabled = true;
                for (int j = 0; j < looks[i].Length; ++j)
                    if (looks[i][j] != null) looks[i][j].enabled = original[i][j];
            }
            count = 0;
        }
    }
}
