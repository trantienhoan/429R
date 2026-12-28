using System.Collections;
using Game.Combat;
using Game.Story;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The little shoot's small answers between the rooms (plan/game/429-Knight-Protects-the-Green.md, 5). Only to see: nothing to
    /// press, wait for or win.
    /// - The seed piece of a room the Knight protected is taken: a shoot comes up beside them and opens its leaves once.
    /// - After a real game over, at the start: a flattened leaf stands up as they raise a hand or walk on.
    /// - After the win: the Fairy's light runs from the saved shoot to the laugh, once a room; and at the start, free, she looks
    ///   over to the way they come from now and then.
    /// </summary>
    public class GreenSigns : MonoBehaviour
    {
        private const string Start_ = "Walk Tuttorial";

        // (The first of them lasts a second only; the player stands at the start through all three.)
        private static bool AtStart => GameStages.ActiveState() is Start_ or "Move to Fairy" or "Stage 1 - The Start";

        private static bool fell;
        private static string saved = "";

        /// <summary>For tests: the last sign shown.</summary>
        public static string Last { get; private set; } = "";
        public GreenShoot Shoot { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            fell = false;
            saved = Last = "";
        }

        /// <summary>This room's shoot was saved (its goal done, not given up).</summary>
        public static void Saved(string room) => saved = room;

        /// <summary>GAMESTAGES went from this state to that one.</summary>
        public static void Passed(string before, string now)
        {
            if (now == "Game Over") fell = true;
            if (!ProtectSettings.SignsOn)
            {
                if (now == Start_) fell = false;
                return;
            }
            if (now == Start_ && fell)
            {
                fell = false;
                var sign = Make("fallen leaf");
                sign.StartCoroutine(sign.Fallen());
            }
            if (now.StartsWith("Green Path - ") && saved != "")
            {
                // (Only by its fight's end: the piece was taken.)
                bool own = (before is "Mini Enemy" && saved == RoomPlan.Storage) || (before is "Enemy1 - Wait" && saved == RoomPlan.Bedroom) ||
                           (before is "Enemy2 - Wait" && saved == RoomPlan.Living) || (before is "Enemy 3 Stuffs" && saved == RoomPlan.Playroom);
                saved = "";
                if (!own) return;
                var sign = Make("seed taken");
                sign.StartCoroutine(sign.Echo());
            }
        }

        private static GreenSigns Make(string what)
        {
            Last = what;
            return new GameObject("Green Sign " + what).AddComponent<GreenSigns>();
        }

        // On the floor, this way from the player and this far, where nothing stands.
        private bool Put(float side, float far, float tall)
        {
            var cam = Camera.main;
            var p = ProtectSettings.I;
            if (cam == null || p == null || p.leaf == null) return false;
            var look = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
            look = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.forward;
            foreach (float turn in new[] { side, side + 25f, -side, -side - 25f, side + 60f })
            {
                var over = cam.transform.position + Quaternion.Euler(0f, turn, 0f) * look * far;
                if (!Physics.Raycast(over, Vector3.down, out var floor, 3f, Physics.AllLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < 0.8f) continue;
                if (Physics.CheckSphere(floor.point + Vector3.up * 0.3f, 0.2f, Physics.AllLayers, QueryTriggerInteraction.Ignore)) continue;
                Shoot = GreenShoot.Make(transform, floor.point, tall, p.leaf);
                Shoot.FaceTo(cam.transform.position);
                return true;
            }
            return false;
        }

        private IEnumerator Echo()
        {
            yield return new WaitForSeconds(0.6f);
            var p = ProtectSettings.I;
            if (Put(28f, 1.3f, 0.34f))
            {
                Shoot.Shine = 0.5f;
                Shoot.Grow(0.5f);
                yield return new WaitForSeconds(0.7f);
                while (Shoot != null && Shoot.OpenOne())
                {
                    Play(p.openSound, Shoot.Tip, 0.3f, 1f + 0.1f * Shoot.OpenLeaves);
                    yield return new WaitForSeconds(0.28f);
                }
                yield return new WaitForSeconds(3f);
                if (Shoot != null) Shoot.Sink();
                yield return new WaitForSeconds(1f);
            }
            Destroy(gameObject);
        }

        // It lies there till they move: a hand up at the chest, or a step.
        private IEnumerator Fallen()
        {
            // (The view fades in first.)
            yield return new WaitForSeconds(2.5f);
            var p = ProtectSettings.I;
            if (!Put(24f, 1.2f, 0.42f)) { Destroy(gameObject); yield break; }
            var cam = Camera.main.transform;
            Shoot.Grow(0.3f);
            Shoot.Shine = 0.9f;
            // (Across their way, so its shape shows.)
            Shoot.Flatten(Vector3.Cross(Vector3.up, Shoot.transform.position - cam.position));
            var was = cam.position;
            float until = Time.time + 90f;
            float stir = Time.time + 1.5f;
            bool up = false;
            while (!up && Time.time < until && AtStart)
            {
                foreach (var fist in Fist.All) up |= fist != null && fist.isActiveAndEnabled && fist.Knuckles.y > cam.position.y - 0.38f;
                up |= Vector3.ProjectOnPlane(cam.position - was, Vector3.up).magnitude > 0.5f;
                if (Time.time > stir)
                {
                    stir = Time.time + 2.4f;
                    Shoot.Tap();
                }
                yield return null;
            }
            if (up)
            {
                Shoot.Raise();
                Shoot.FaceTo(cam.position);
                Play(p.openSound, Shoot.Tip, 0.4f, 0.95f);
                if (p.greenPuff != null) EffectPool.Play(p.greenPuff, Shoot.Heart, 0.4f);
                Shoot.OpenOne();
                Last = "fallen leaf stood up";
            }
            while (Shoot != null && AtStart) yield return new WaitForSeconds(0.5f);
            if (Shoot != null) Shoot.Sink();
            yield return new WaitForSeconds(1f);
            Destroy(gameObject);
        }

        /// <summary>The free Fairy answers a saved shoot: her light runs from it to where he laughs.</summary>
        public static IEnumerator Flicker(Vector3 from, Vector3 to)
        {
            if (!ProtectSettings.SignsOn || StoryStart.Current != StoryStart.Mode.FairyFree) yield break;
            var p = ProtectSettings.I;
            Last = "her light";
            for (int i = 0; i <= 5; i++)
            {
                float t = i / 5f;
                var at = Vector3.Lerp(from, to + Vector3.up * 0.4f, t) + Vector3.up * (0.35f * Mathf.Sin(t * Mathf.PI));
                if (p.greenPuff != null) EffectPool.Play(p.greenPuff, at, 0.2f + 0.05f * i);
                yield return new WaitForSeconds(0.07f);
            }
        }

        // The Fairy's glance: this long, this often (seconds).
        private const float GlanceFor = 1.8f, GlanceEvery = 7f;
        private static Transform glance;

        /// <summary>The free Fairy keeps an eye on the way they come from: what she looks at now, or null for the player.</summary>
        public static Transform Glance()
        {
            if (!ProtectSettings.SignsOn || StoryStart.Current != StoryStart.Mode.FairyFree || Mathf.Repeat(Time.time, GlanceEvery) > GlanceFor) return null;
            if (glance == null)
            {
                var exits = RooftopStartExits.Current() ?? (GreenPathSettings.Instance != null ? GreenPathSettings.Instance.StartExits : null);
                if (exits == null || exits.Length == 0) return null;
                var middle = Vector3.zero;
                int n = 0;
                foreach (var e in exits)
                    if (e != null) { middle += e.spot; n++; }
                if (n == 0) return null;
                glance = new GameObject("Green Sign glance").transform;
                glance.position = middle / n + Vector3.up;
            }
            Last = "her glance";
            return glance;
        }

        private static void Play(AudioClip clip, Vector3 at, float volume, float pitch)
        {
            if (clip != null) Game.Bonus.TrialSound.Play(clip, at, volume, pitch);
        }
    }
}
