using UnityEngine;

namespace Game.Dreamland
{
    /// <summary>
    /// The gramophone: let go of a record over the platter and it plays, crossfading from the last one; take it off and it goes
    /// quiet. A touch on the horn puts on the next record by itself (one-handed, seated). A record lying about goes back to the
    /// rack when another is put on. The ambience button mutes the island's wind and crickets, the other one makes effects quieter.
    /// </summary>
    [DisallowMultipleComponent]
    public class DreamGramophone : MonoBehaviour, IDreamRestore
    {
        public DreamRecord[] records = System.Array.Empty<DreamRecord>();
        [Tooltip("The middle of the platter; its up is the record's axis.")]
        public Transform platter;
        [Tooltip("A record let go this near the platter goes on it, in metres.")]
        [Min(0.05f)] public float reach = 0.3f;
        [Min(0f)] public float turnsASecond = 0.55f;
        [Min(0.05f)] public float crossfade = 2f;
        [Tooltip("The record that's on when the player comes (-1 = none).")]
        public int first;
        [Tooltip("The horn: the next record goes on by itself.")]
        public DreamTouch next;
        public AudioClip[] needleSounds = System.Array.Empty<AudioClip>();
        [Header("Voices")]
        public AudioSource voiceA;
        public AudioSource voiceB, voiceUnder, ambience;
        [Range(0f, 1f)] public float ambienceVolume = 0.35f;
        [Header("Options")]
        public DreamTouch ambienceButton;
        public DreamTouch quietButton;
        [Tooltip("Lit while the ambience / the full effects are on.")]
        public Renderer ambienceLamp, quietLamp;
        public Material lampOn, lampOff;

        private static bool ambienceOff;
        private DreamRecord on;
        private AudioSource playing, other;
        private float underWant, spin, gain;
        private int song;

        public DreamRecord On => on;
        public bool AmbienceOn => !ambienceOff;
        public AudioSource Voice => playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ambienceOff = false;

        private void Awake()
        {
            playing = voiceA;
            other = voiceB;
            foreach (var v in new[] { voiceA, voiceB, voiceUnder }) if (v != null) v.volume = 0f;
            if (next != null) next.Touched += OnNext;
            if (ambienceButton != null) ambienceButton.Touched += OnAmbience;
            if (quietButton != null) quietButton.Touched += OnQuiet;
        }

        private void Start()
        {
            foreach (var r in records)
            {
                if (r == null) continue;
                r.Toy.IsStill = true;
                r.Toy.Released += OnLetGo;
                r.Toy.Grabbed += OnTaken;
                r.Toy.Lost += OnLost;
            }
            if (ambience != null)
            {
                ambience.volume = ambienceOff ? 0f : ambienceVolume;
                ambience.Play();
            }
            Lamps();
            if (first >= 0 && first < records.Length) PutOn(records[first], false);
        }

        private void OnDestroy()
        {
            if (next != null) next.Touched -= OnNext;
            if (ambienceButton != null) ambienceButton.Touched -= OnAmbience;
            if (quietButton != null) quietButton.Touched -= OnQuiet;
        }

        private void OnAmbience(DreamTouch _)
        {
            ambienceOff = !ambienceOff;
            Lamps();
        }

        private void OnQuiet(DreamTouch _)
        {
            DreamSound.Quiet = !DreamSound.Quiet;
            Lamps();
        }

        private void Lamps()
        {
            if (ambienceLamp != null) ambienceLamp.sharedMaterial = ambienceOff ? lampOff : lampOn;
            if (quietLamp != null) quietLamp.sharedMaterial = DreamSound.Quiet ? lampOff : lampOn;
        }

        private static void OnLost(DreamToy toy)
        {
            if (toy.GoHome()) toy.IsStill = true;
        }

        private void OnTaken(DreamToy toy)
        {
            if (on != null && toy == on.Toy) TakeOff();
        }

        private void OnLetGo(DreamToy toy)
        {
            if ((toy.transform.position - platter.position).sqrMagnitude <= reach * reach) PutOn(toy.GetComponent<DreamRecord>(), true);
        }

        private void OnNext(DreamTouch _)
        {
            int at = on != null ? System.Array.IndexOf(records, on) : -1;
            for (int i = 1; i <= records.Length; i++)
            {
                var r = records[(at + i + records.Length) % records.Length];
                if (r == null || r.Toy.IsHeld || r == on) continue;
                PutOn(r, true);
                return;
            }
        }

        public void PutOn(DreamRecord record, bool sound)
        {
            if (record == null || record == on || record.Toy.IsHeld) return;
            on = record;
            foreach (var r in records)
                if (r != null && r != record && !r.Toy.IsHeld) ToRack(r);
            record.Toy.PutAt(platter.position, platter.rotation);
            record.Toy.IsStill = true;
            if (sound) DreamSound.Play(needleSounds, platter.position, 0.5f, new Vector2(0.95f, 1.05f));
            song = 0;
            Song();
        }

        private static void ToRack(DreamRecord r)
        {
            if (r.Toy.GoHome()) r.Toy.IsStill = true;
        }

        private void TakeOff()
        {
            on = null;
            underWant = 0f;
        }

        // The other voice comes in with it, this one goes out.
        private void Song()
        {
            (playing, other) = (other, playing);
            var clip = on != null && on.songs.Length > 0 ? on.songs[song % on.songs.Length] : null;
            playing.Stop();
            playing.clip = clip;
            playing.volume = 0f;
            playing.loop = on != null && on.songs.Length == 1;
            gain = on != null ? on.volume : 0f;
            if (clip != null) playing.Play();
            underWant = on != null && on.under != null ? on.underVolume : 0f;
            if (underWant <= 0f || voiceUnder == null) return;
            if (voiceUnder.clip != on.under)
            {
                voiceUnder.Stop();
                voiceUnder.clip = on.under;
                voiceUnder.volume = 0f;
            }
            if (!voiceUnder.isPlaying) voiceUnder.Play();
        }

        private void Update()
        {
            float dt = Time.deltaTime, step = dt / crossfade;
            if (dt <= 0f) return;
            if (on != null)
            {
                spin = (spin + turnsASecond * 360f * dt) % 360f;
                on.transform.rotation = platter.rotation * Quaternion.Euler(0f, spin, 0f);
                if (playing.clip != null)
                {
                    playing.volume = Mathf.MoveTowards(playing.volume, gain, step);
                    if (!playing.isPlaying && !playing.loop)
                    {
                        song++;
                        Song();
                    }
                }
            }
            else Fade(playing, step);
            Fade(other, step);
            if (voiceUnder != null)
            {
                voiceUnder.volume = Mathf.MoveTowards(voiceUnder.volume, underWant, step);
                if (underWant <= 0f && voiceUnder.volume <= 0f && voiceUnder.isPlaying) voiceUnder.Stop();
            }
            if (ambience != null) ambience.volume = Mathf.MoveTowards(ambience.volume, ambienceOff ? 0f : ambienceVolume, dt);
        }

        private static void Fade(AudioSource a, float step)
        {
            if (!a.isPlaying) return;
            a.volume = Mathf.MoveTowards(a.volume, 0f, step);
            if (a.volume <= 0f) a.Stop();
        }

        public void Restore()
        {
            foreach (var r in records)
                if (r != null && r != on && !r.Toy.IsHeld) ToRack(r);
        }
    }
}
