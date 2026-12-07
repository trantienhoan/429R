using System.Collections.Generic;
using Game.Bonus;
using UnityEngine;

namespace Game.Gates
{
    /// <summary>
    /// The Boxing Gate's audience (user 2026-12-07: "fake audience outside the ring to make the area look livelier", then
    /// "make the crowd bigger and cheer louder ... the pumpkin_on_tree with random funny faces"). Its children are plain
    /// props made by Tools > 429 Game > Gates > Set Up Boxing Gate / Remake Boxing Gate Crowd: each "Fan" holds a
    /// Pumpkin_On_Tree pumpkin with a "Face" (one cell of the Crowd_Faces picture). No colliders, no animation clips: this
    /// moves each pumpkin as a whole and swaps its face:
    /// - a bob and sway while they wait, a quicker bob while a man fights, turning a little to watch the fight;
    /// - hops and laughing faces when a man goes down (more on a KO, a party with star eyes and spins on the Super Man's KO);
    /// - scared faces and a shiver when the Super Man comes, gasps and a lean back when the player is hit;
    /// - voices: the pumpkins' own laughs and ouches, many at once from round the ring, higher pitched (small pumpkins);
    ///   and whole-crowd sounds if given (a KO cheer, the Super KO party, a gasp, a scared squeal).
    /// The ring hides it with the ring when the rooftop comes. Game time: it stops while the game is paused.
    /// </summary>
    public class BoxingCrowd : MonoBehaviour
    {
        [Header("Waiting")]
        [Tooltip("Metres each pumpkin bobs up while nothing happens.")]
        [SerializeField] private float bobHeight = 0.035f;
        [Tooltip("Bobs a second while nothing happens.")]
        [SerializeField] private float bobSpeed = 1.2f;
        [Tooltip("Degrees each pumpkin rocks side to side.")]
        [SerializeField] private float swayDegrees = 4f;

        [Header("Watching a fight")]
        [Tooltip("Metres each pumpkin bobs up while a man fights.")]
        [SerializeField] private float fightBobHeight = 0.06f;
        [Tooltip("Bobs a second while a man fights.")]
        [SerializeField] private float fightBobSpeed = 2.4f;
        [Tooltip("Most degrees a pumpkin turns from facing the ring's middle to watch the fight.")]
        [SerializeField] private float watchDegrees = 35f;
        [Tooltip("Degrees a second a pumpkin turns to watch.")]
        [SerializeField] private float watchTurnSpeed = 90f;

        [Header("Cheers")]
        [Tooltip("Seconds one hop takes.")]
        [SerializeField] private float hopSeconds = 0.42f;
        [Tooltip("Most seconds a pumpkin waits before it hops (they don't all hop at once).")]
        [SerializeField] private float reactSpread = 0.3f;
        [Tooltip("A new man comes: hops, metres.")]
        [SerializeField] private int newManHops = 1;
        [SerializeField] private float newManHopHeight = 0.15f;
        [Tooltip("The Super Man goes down (not out yet): hops, metres.")]
        [SerializeField] private int downHops = 3;
        [SerializeField] private float downHopHeight = 0.3f;
        [Tooltip("A man is out: hops, metres.")]
        [SerializeField] private int koHops = 4;
        [SerializeField] private float koHopHeight = 0.45f;
        [Tooltip("The Super Man is out: hops, metres (half the pumpkins spin on their last hop).")]
        [SerializeField] private int superKoHops = 8;
        [SerializeField] private float superKoHopHeight = 0.6f;

        [Header("Scared")]
        [Tooltip("Seconds the crowd shivers (scared faces) when the Super Man comes.")]
        [SerializeField] private float shiverSeconds = 2f;
        [Tooltip("Degrees they shiver.")]
        [SerializeField] private float shiverDegrees = 6f;
        [Tooltip("Degrees they lean back when the player is hit.")]
        [SerializeField] private float ouchDegrees = 12f;
        [Tooltip("Seconds the lean back (and the gasp face) takes.")]
        [SerializeField] private float ouchSeconds = 0.7f;
        [Tooltip("Share of the crowd that makes a gasp face when the player is hit.")]
        [Range(0f, 1f)] [SerializeField] private float gaspShare = 0.6f;

        [Header("Faces (cells of Crowd_Faces; each pumpkin keeps its own face otherwise)")]
        [SerializeField] private Mesh[] laughFaces;
        [SerializeField] private Mesh[] partyFaces;
        [SerializeField] private Mesh[] scaredFaces;
        [SerializeField] private Mesh[] gaspFaces;

        [Header("Voices")]
        [Tooltip("Laughs for the cheers (one picked per voice).")]
        [SerializeField] private AudioClip[] cheerVoices;
        [Tooltip("Eeks when the Super Man comes.")]
        [SerializeField] private AudioClip[] scaredVoices;
        [Tooltip("Ouches when the player is hit.")]
        [SerializeField] private AudioClip[] gaspVoices;
        [Range(0f, 1f)] [SerializeField] private float voiceVolume = 1f;
        [Tooltip("Each voice's pitch, picked between these (higher = smaller pumpkins).")]
        [SerializeField] private Vector2 voicePitch = new Vector2(1.05f, 1.45f);
        [Tooltip("How many voices: a new man, a down, a KO, the Super Man's KO, the Super Man comes, the player is hit.")]
        [SerializeField] private int newManVoices = 2;
        [SerializeField] private int downVoices = 6;
        [SerializeField] private int koVoices = 10;
        [SerializeField] private int superKoVoices = 18;
        [SerializeField] private int scaredVoiceCount = 5;
        [SerializeField] private int gaspVoiceCount = 3;
        [Tooltip("Least seconds between two gasps (the Super Man hits often).")]
        [SerializeField] private float gaspGap = 1.5f;
        [Tooltip("Voices at once at most (a new one stops the oldest).")]
        [SerializeField] private int voiceChannels = 14;
        [Tooltip("Metres from a voice it's heard at full volume (the crowd stands 4-7 m from the ring's middle).")]
        [SerializeField] private float voiceNear = 7f;

        [Header("Whole-crowd sounds (optional; Tools > 429 Game > Gates > Boxing Gate Crowd Sounds fills them from Audio files named Crowd_Cheer* or KO cheer*, Crowd_Party* or Super KO party*, Crowd_Gasp* or Gasp when*, Crowd_Scared* or Scared, when*)")]
        [Tooltip("A whole crowd cheering: one (at random) plays on every KO, under the voices.")]
        [SerializeField] private AudioClip[] roarClips;
        [Range(0f, 1f)] [SerializeField] private float roarVolume = 0.9f;
        [Tooltip("The Super Man's KO party (none: a KO cheer plays instead).")]
        [SerializeField] private AudioClip[] partyRoarClips;
        [Range(0f, 1f)] [SerializeField] private float partyRoarVolume = 1f;
        [Tooltip("The whole crowd gasps when the player is hit (at most once every Gasp Gap seconds).")]
        [SerializeField] private AudioClip[] gaspRoarClips;
        [Range(0f, 1f)] [SerializeField] private float gaspRoarVolume = 1f;
        [Tooltip("The whole crowd squeals when the Super Man comes.")]
        [SerializeField] private AudioClip[] scaredRoarClips;
        [Range(0f, 1f)] [SerializeField] private float scaredRoarVolume = 0.9f;

        private class Fan
        {
            public Transform t;
            public MeshFilter face;
            public Mesh ownFace, reaction;
            public float reactionUntil;
            public Vector3 home;
            public Quaternion facing;
            public float phase, speed;
            public float yaw;
            public float hopAt;
            public int hops;
            public float hopHeight;
            public bool spin;
        }

        private struct Voice
        {
            public float at;
            public AudioClip clip;
            public float pitch, volume;
            public Vector3 where;
        }

        private readonly List<Fan> fans = new List<Fan>();
        private readonly List<Voice> voices = new List<Voice>();
        private readonly List<AudioSource> channels = new List<AudioSource>();
        private int nextChannel;
        private BoxingGate gate;
        private PumpkinBoxer watched;
        private int seenDowns, seenHits;
        private float shiverUntil = -1f, ouchUntil = -1f, nextGasp = -1f;

        private AudioSource roarSource;

        /// <summary>How many pumpkins are watching.</summary>
        public int Count => fans.Count;

        /// <summary>The whole-crowd sound played last (none yet: null).</summary>
        public AudioClip LastRoar { get; private set; }

        private void Awake()
        {
            gate = GetComponentInParent<BoxingGate>();
            var random = new System.Random(429);
            foreach (Transform child in transform)
            {
                if (!child.name.StartsWith("Fan")) continue;
                MeshFilter face = null;
                foreach (var filter in child.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.name == "Face") face = filter;
                fans.Add(new Fan
                {
                    t = child,
                    face = face,
                    ownFace = face != null ? face.sharedMesh : null,
                    home = child.localPosition,
                    facing = child.localRotation,
                    phase = (float)random.NextDouble() * 2f,
                    speed = 0.85f + (float)random.NextDouble() * 0.3f,
                });
            }
        }

        private void Update()
        {
            Watch();
            PlayVoices();
            float now = Time.time;
            var man = gate != null ? gate.Man : null;
            bool fighting = man != null && man.Fighting;
            float bobH = fighting ? fightBobHeight : bobHeight;
            float bobS = fighting ? fightBobSpeed : bobSpeed;
            bool look = LookPoint(man, out Vector3 point);
            float shiver = now < shiverUntil ? shiverDegrees * Mathf.Clamp01((shiverUntil - now) / 0.4f) : 0f;
            float ouch = now < ouchUntil ? ouchDegrees * Mathf.Sin(Mathf.Clamp01(1f - (ouchUntil - now) / ouchSeconds) * Mathf.PI) : 0f;
            float turn = watchTurnSpeed * Time.deltaTime;
            var parent = transform;

            foreach (var fan in fans)
            {
                if (fan.t == null) continue;
                float beat = (now * bobS * fan.speed + fan.phase) * Mathf.PI;
                float y = bobH * Mathf.Abs(Mathf.Sin(beat));
                float spin = 0f;
                if (fan.hops > 0 && now >= fan.hopAt)
                {
                    float f = (now - fan.hopAt) / hopSeconds;
                    int done = (int)f;
                    if (done >= fan.hops) fan.hops = 0;
                    else
                    {
                        float k = f - done;
                        y = fan.hopHeight * 4f * k * (1f - k);
                        if (fan.spin && done == fan.hops - 1) spin = 360f * Mathf.SmoothStep(0f, 1f, k);
                    }
                }

                // Turn (a little) to watch the fight, then back to the ring's middle.
                float want = 0f;
                if (look)
                {
                    var from = parent.TransformPoint(fan.home);
                    var to = point - from;
                    to.y = 0f;
                    var forward = parent.rotation * fan.facing * Vector3.forward;
                    forward.y = 0f;
                    if (to.sqrMagnitude > 0.01f && forward.sqrMagnitude > 0.01f)
                        want = Mathf.Clamp(Vector3.SignedAngle(forward, to, Vector3.up), -watchDegrees, watchDegrees);
                }
                fan.yaw = Mathf.MoveTowardsAngle(fan.yaw, want, turn);

                float roll = swayDegrees * Mathf.Sin(beat * 0.5f);
                float shake = shiver > 0f ? shiver * Mathf.Sin(now * 45f + fan.phase * 10f) : 0f;
                fan.t.localPosition = fan.home + Vector3.up * y;
                fan.t.localRotation = fan.facing * Quaternion.Euler(0f, fan.yaw + spin + shake, 0f) * Quaternion.Euler(-ouch, 0f, roll);

                if (fan.face != null)
                {
                    var wantFace = now < fan.reactionUntil && fan.reaction != null ? fan.reaction : fan.ownFace;
                    if (fan.face.sharedMesh != wantFace) fan.face.sharedMesh = wantFace;
                }
            }
        }

        // What happened in the fight since the last frame.
        private void Watch()
        {
            if (gate == null) return;
            var man = gate.Man;
            if (man != watched)
            {
                watched = man;
                seenDowns = man != null ? man.Knockdowns : 0;
                if (man != null)
                {
                    if (gate.IsSuperMan) Scared();
                    else Cheer(newManHops, newManHopHeight, false, null, newManVoices, 0.3f);
                }
            }
            if (man != null && man.Knockdowns > seenDowns)
            {
                seenDowns = man.Knockdowns;
                bool isOut = man.Knockdowns >= man.KnockdownsToBeat;
                if (isOut && gate.IsSuperMan) Party();
                else if (isOut) Cheer(koHops, koHopHeight, false, laughFaces, koVoices, 0.7f, true);
                else Cheer(downHops, downHopHeight, false, laughFaces, downVoices, 0.5f);
            }
            if (gate.HitsTaken > seenHits)
            {
                seenHits = gate.HitsTaken;
                Gasp();
            }
        }

        /// <summary>Every pumpkin hops this many times, this high (a spin on the last hop for about half of them).</summary>
        public void Cheer(int hops, float height, bool spins) => Cheer(hops, height, spins, spins ? partyFaces : laughFaces, 0, 0f);

        private void Cheer(int hops, float height, bool spins, Mesh[] reaction, int voiceCount, float voiceSpread, bool roar = false)
        {
            if (hops <= 0 || height <= 0f) return;
            float now = Time.time;
            foreach (var fan in fans)
            {
                // In the air: this hop goes on (as high), then the new ones.
                if (fan.hops > 0 && now >= fan.hopAt && (now - fan.hopAt) / hopSeconds < fan.hops)
                {
                    fan.hopAt += Mathf.Floor((now - fan.hopAt) / hopSeconds) * hopSeconds;
                    fan.hops = 1 + hops;
                }
                else
                {
                    fan.hopAt = now + Random.Range(0f, reactSpread);
                    fan.hops = hops;
                    fan.hopHeight = height * Random.Range(0.8f, 1.2f);
                }
                fan.spin = spins && Random.value < 0.5f;
                var face = Pick(reaction);
                if (face != null)
                {
                    fan.reaction = face;
                    fan.reactionUntil = fan.hopAt + fan.hops * hopSeconds + 0.25f;
                }
            }
            Say(cheerVoices, voiceCount, voiceSpread);
            if (roar) Roar(roarClips, roarVolume);
        }

        // The Super Man is out: a long party, star eyes, spins, two waves of voices, the party sound (or a KO cheer).
        private void Party()
        {
            Cheer(superKoHops, superKoHopHeight, true, partyFaces, superKoVoices / 2, 1f);
            Say(cheerVoices, superKoVoices - superKoVoices / 2, 1.2f, 1.3f);
            if (!Roar(partyRoarClips, partyRoarVolume)) Roar(roarClips, roarVolume);
        }

        private void Scared()
        {
            float now = Time.time;
            shiverUntil = now + shiverSeconds;
            foreach (var fan in fans)
            {
                var face = Pick(scaredFaces);
                if (face == null) continue;
                fan.reaction = face;
                fan.reactionUntil = now + shiverSeconds + Random.Range(0f, 0.4f);
            }
            Say(scaredVoices, scaredVoiceCount, 0.5f, 0f, 1.25f);
            Roar(scaredRoarClips, scaredRoarVolume);
        }

        private void Gasp()
        {
            float now = Time.time;
            ouchUntil = now + ouchSeconds;
            if (now < nextGasp) return;
            nextGasp = now + gaspGap;
            foreach (var fan in fans)
            {
                if (Random.value > gaspShare || now < fan.reactionUntil) continue;
                var face = Pick(gaspFaces);
                if (face == null) continue;
                fan.reaction = face;
                fan.reactionUntil = now + ouchSeconds + Random.Range(0f, 0.2f);
            }
            Say(gaspVoices, gaspVoiceCount, 0.25f);
            Roar(gaspRoarClips, gaspRoarVolume);
        }

        // ---------------------------------------------------------------- voices

        // This many voices from these clips, each from a random pumpkin, spread over these seconds (after a wait).
        private void Say(AudioClip[] clips, int count, float spread, float after = 0f, float pitchUp = 1f)
        {
            if (clips == null || clips.Length == 0 || count <= 0 || voiceVolume <= 0f || fans.Count == 0) return;
            float now = Time.time;
            for (int i = 0; i < count; i++)
            {
                var clip = clips[Random.Range(0, clips.Length)];
                var fan = fans[Random.Range(0, fans.Count)];
                if (clip == null || fan.t == null) continue;
                voices.Add(new Voice
                {
                    at = now + after + Random.Range(0f, spread),
                    clip = clip,
                    pitch = Random.Range(voicePitch.x, voicePitch.y) * pitchUp,
                    volume = voiceVolume * Random.Range(0.8f, 1f),
                    where = fan.t.position + Vector3.up * 0.4f,
                });
            }
        }

        // A whole-crowd sound (one of these, at random): heard the same everywhere, on its own source, so roars overlap
        // instead of cutting each other or the voices. False when there's none.
        private bool Roar(AudioClip[] clips, float volume)
        {
            var clip = Pick(clips);
            if (clip == null || volume <= 0f) return false;
            if (roarSource == null)
            {
                var go = new GameObject("Crowd Roar");
                go.transform.SetParent(transform, false);
                roarSource = go.AddComponent<AudioSource>();
                roarSource.playOnAwake = false;
                roarSource.spatialBlend = 0f;
                roarSource.dopplerLevel = 0f;
            }
            roarSource.PlayOneShot(clip, volume);
            LastRoar = clip;
            return true;
        }

        private void PlayVoices()
        {
            if (voices.Count == 0) return;
            float now = Time.time;
            for (int i = voices.Count - 1; i >= 0; i--)
            {
                var voice = voices[i];
                if (voice.at > now) continue;
                voices.RemoveAt(i);
                var source = Channel();
                source.transform.position = voice.where;
                source.spatialBlend = 0.85f;
                source.clip = voice.clip;
                source.pitch = voice.pitch;
                source.volume = voice.volume;
                source.Play();
            }
        }

        // The next of the crowd's own sources (made the first time), the oldest when they're all busy.
        private AudioSource Channel()
        {
            foreach (var free in channels)
                if (free != null && !free.isPlaying) return free;
            if (channels.Count < Mathf.Max(1, voiceChannels))
            {
                var go = new GameObject("Crowd Voice " + (channels.Count + 1));
                go.transform.SetParent(transform, false);
                var made = go.AddComponent<AudioSource>();
                made.playOnAwake = false;
                made.rolloffMode = AudioRolloffMode.Logarithmic;
                made.minDistance = voiceNear;
                made.maxDistance = 60f;
                made.dopplerLevel = 0f;
                made.priority = 200; // the game's own sounds come first
                channels.Add(made);
                return made;
            }
            // All busy: the one started longest ago (they're taken in turn) stops.
            var oldest = channels[nextChannel % channels.Count];
            nextChannel = (nextChannel + 1) % channels.Count;
            oldest.Stop();
            return oldest;
        }

        private static T Pick<T>(T[] list) where T : Object
        {
            if (list == null || list.Length == 0) return null;
            return list[Random.Range(0, list.Length)];
        }

        // The fight's middle: between the player's eyes and the man (or the man alone, or the player alone).
        private static bool LookPoint(PumpkinBoxer man, out Vector3 point)
        {
            var eyes = Camera.main != null ? Camera.main.transform : null;
            if (man != null && eyes != null) point = (man.HeadPoint + eyes.position) * 0.5f;
            else if (man != null) point = man.HeadPoint;
            else if (eyes != null) point = eyes.position;
            else
            {
                point = default;
                return false;
            }
            return true;
        }

        [ContextMenu("Test: Cheer (KO)")]
        private void TestCheer() => Cheer(koHops, koHopHeight, false, laughFaces, koVoices, 0.7f, true);

        [ContextMenu("Test: Party (Super KO)")]
        private void TestParty() => Party();

        [ContextMenu("Test: Scared (Super Man comes)")]
        private void TestScared() => Scared();

        [ContextMenu("Test: Gasp (player hit)")]
        private void TestGasp() => Gasp();
    }
}
