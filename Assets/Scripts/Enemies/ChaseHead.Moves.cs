using Game.Themes;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// How a chase head hops and looks (see Chase Head; its Reactions switch).
    /// - The player comes close: its Damage FSM's own long hop, as ever; every other time a short one to the side or
    ///   backwards, if there is clear floor for it.
    /// - A hit: it's thrown back a little, looks surprised, squeaks, and hops to cover (somewhere the player can't see, if
    ///   the room has such a place near by). In the air it waits until it's down. No clear floor anywhere: a little hop on
    ///   the spot, never a blind one.
    /// - It knows it has been found: it looks at the player sideways and something sweet sparkles on it. Not before its
    ///   first hop or hit, so nothing gives its bad twin away.
    /// - One health left: cracks in its shell, and it shakes.
    /// The looks turn the child with its mesh: Jiggle (above it) and Face Player After Jump (the body) keep their own.
    /// </summary>
    public partial class ChaseHead
    {
        private enum Plan { None, Side, Cover }

        // A spot is tried by rays: so many a physics step, while it reels.
        private const int TriesPerStep = 4;
        private const float LandedSlide = 0.2f;
        private static readonly float[] coverTurns = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f };
        private static readonly float[] sideTurns = { 85f, -85f, 110f, -110f, 150f, -150f, 180f };
        private static readonly float[] reaches = { 0.6f, 0.3f, 1f, 0f };
        private static readonly RaycastHit[] inTheWay = new RaycastHit[16];

        private Plan plan;
        private float hopWhen;
        private int tries, sideFirst;
        private bool found;
        private float foundScore;
        private Vector3 foundLand, nativeVelocity;
        private bool hopping, ownHop, hopWhenDown, takeNative;
        private float hoppedAt = -100f, groundedUntil;
        private int seenReturns;

        private Transform look;
        private Quaternion lookRest;
        private RandomFace face;
        private MeshFilter faceMesh;
        private GameObject cracks;
        private Renderer shellLook, faceLook, crackedFace;
        private MeshFilter shellMesh;
        private bool worried, cracked, carvedMood;
        private float faceUntil, cheekyAt, cheekyUntil, glintAt;
        private float cheekySide = 1f;
        private Vector2 lean, leanSpeed;

        /// <summary>In the air from a hop of its own (not put back, not falling out of the ceiling).</summary>
        public bool Airborne => hopping && !Grounded && Time.fixedTime - hoppedAt > 0.05f;

        /// <summary>How many hops of its own it has made (Play tests).</summary>
        public int OwnHops { get; private set; }

        private bool Grounded => Time.fixedTime <= groundedUntil;

        // Hopping or about to.
        private bool Busy => hopping || plan != Plan.None || hopWhenDown;

        private bool Reacts => Set != null && Set.reactions;

        private void OnCollisionStay(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y <= 0.6f) continue;
                groundedUntil = Time.fixedTime + Time.fixedDeltaTime * 1.5f;
                return;
            }
        }

        // ------------------------------------------------------------------------------------------------ hops

        // The Damage FSM has just set its long hop off.
        private void NativeHop()
        {
            hopping = true;
            ownHop = false;
            hoppedAt = Time.fixedTime;
            takeNative = true;
        }

        private void Moves()
        {
            // Put back in the room: that was no hop.
            if (rescue != null && rescue.Returns != seenReturns)
            {
                seenReturns = rescue.Returns;
                plan = Plan.None;
                hopping = hopWhenDown = takeNative = false;
                landedAt = Time.fixedTime;
            }
            if (takeNative)
            {
                takeNative = false;
                nativeVelocity = body.linearVelocity;
                // Every other time a short one instead: it ducks, looks for a spot, and goes.
                if (Reacts && approaches % 2 == 0)
                {
                    hopping = false;
                    body.linearVelocity = Vector3.zero;
                    Think(Plan.Side);
                }
            }
            if (hopping && Grounded && Time.fixedTime - hoppedAt > 0.12f)
            {
                hopping = false;
                landedAt = Time.fixedTime;
                // Its own hops land where they were meant to.
                if (ownHop) body.linearVelocity = Flat(body.linearVelocity) * LandedSlide;
            }
            if (hopWhenDown && !hopping)
            {
                hopWhenDown = false;
                Think(Plan.Cover);
            }
            if (plan == Plan.None) return;
            for (int i = 0; i < TriesPerStep; i++) Try();
            if (Time.fixedTime >= hopWhen) Go();
        }

        private void Think(Plan what)
        {
            plan = what;
            hopWhen = Time.fixedTime + Set.recoilSeconds;
            tries = 0;
            found = false;
            foundScore = float.MinValue;
            sideFirst = Random.value < 0.5f ? 1 : -1;
        }

        // One more spot: clear floor in the room, a free way through the air, not over the player.
        private void Try()
        {
            var turns = plan == Plan.Cover ? coverTurns : sideTurns;
            int most = turns.Length * reaches.Length;
            if (tries >= most || rescue == null || !Eyes(out var eyes)) return;
            int one = tries++;
            var from = Middle;
            var away = Flat(from - eyes.position);
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            float turn = turns[one % turns.Length] * sideFirst;
            var range = plan == Plan.Cover ? Set.coverHop : Set.sideHop;
            float reach = Mathf.Lerp(range.x, range.y, reaches[one / turns.Length]);
            var guess = from + Quaternion.Euler(0f, turn, 0f) * away.normalized * reach;
            if (!rescue.SafeLanding(guess, Set.clearOfPlayer, out var land)) return;
            if (PassesPlayer(from, land, eyes.position) || !FreeWay(from, land)) return;
            var toPlayer = Flat(land - eyes.position).magnitude;
            float score = toPlayer * 0.2f - Mathf.Abs(turn) / 360f + Random.value * 0.3f;
            if (plan == Plan.Cover && Hidden(land, eyes.position)) score += 3f;
            if (score <= foundScore) return;
            foundScore = score;
            foundLand = land;
            found = true;
        }

        private void Go()
        {
            var what = plan;
            plan = Plan.None;
            float rise = Set.hopRise;
            Vector3 v;
            if (found)
            {
                float down = Mathf.Min(foundLand.y - Bottom, rise * rise / (2f * Gravity) - 0.02f);
                float time = (rise + Mathf.Sqrt(Mathf.Max(0f, rise * rise - 2f * Gravity * down))) / Gravity;
                v = Flat(foundLand - Middle) / Mathf.Max(0.2f, time) + Vector3.up * rise;
            }
            // Nowhere to go: off a player who came close as it always did, after a hit a hop on the spot.
            else v = what == Plan.Side ? nativeVelocity : Vector3.up * rise * 0.6f;
            body.linearVelocity = v;
            hopping = true;
            ownHop = found || what == Plan.Cover;
            hoppedAt = Time.fixedTime;
            if (ownHop) OwnHops++;
            Trace(found ? $"hops {(what == Plan.Cover ? "to cover" : "aside")}, {Flat(foundLand - Middle).magnitude:0.0} m, {tries} spots tried"
                        : what == Plan.Side ? "no clear floor beside it: its old hop" : "no clear floor: a hop on the spot");
        }

        private static float Gravity => Mathf.Max(0.1f, -Physics.gravity.y);

        private float Bottom => shell != null ? shell.bounds.min.y : transform.position.y;

        // The way there goes past the player's body.
        private static bool PassesPlayer(Vector3 from, Vector3 to, Vector3 player)
        {
            var way = Flat(to - from);
            var off = Flat(player - from);
            float along = way.sqrMagnitude > 0.001f ? Mathf.Clamp01(Vector3.Dot(off, way) / way.sqrMagnitude) : 0f;
            return along > 0.02f && (off - way * along).magnitude < 0.9f;
        }

        // Nothing solid in the arc: up to its top, and down from it.
        private bool FreeWay(Vector3 from, Vector3 land)
        {
            float up = Set.hopRise * Set.hopRise / (2f * Gravity);
            float radius = shell != null ? Mathf.Max(shell.bounds.extents.x, shell.bounds.extents.z) * 0.85f : 0.25f;
            var top = Vector3.Lerp(from, land, 0.5f);
            top.y = from.y + up;
            var end = land + Vector3.up * (radius + 0.12f);
            return Clear(from + Vector3.up * 0.05f, top, radius) && Clear(top, end, radius);
        }

        private bool Clear(Vector3 a, Vector3 b, float radius)
        {
            var way = b - a;
            int count = Physics.SphereCastNonAlloc(a, radius, way.normalized, inTheWay, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Stands(inTheWay[i].collider) && inTheWay[i].distance > 0f) return false;
            return true;
        }

        private bool Hidden(Vector3 land, Vector3 eyes)
        {
            var to = land + Vector3.up * 0.3f - eyes;
            int count = Physics.RaycastNonAlloc(eyes, to.normalized, inTheWay, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Stands(inTheWay[i].collider)) return true;
            return false;
        }

        // A wall or furniture that stands: not it, the player or a loose thing.
        private bool Stands(Collider other)
        {
            var its = other.attachedRigidbody;
            return its != body && (its == null || its.isKinematic) && !other.CompareTag(PlayerTag) && !Game.Weapons.Blast.IsPlayer(other);
        }

        // ------------------------------------------------------------------------------------------------ hit

        // A hit it survived: back from it, surprised, a squeak, then to cover.
        private void Answer(Vector3 at, Rigidbody by)
        {
            if (!Reacts) return;
            Wear(false, 0.55f);
            Squeak();
            var away = Flat(Middle - (Eyes(out var eyes) ? eyes.position : at));
            away = away.sqrMagnitude > 0.001f ? away.normalized : -transform.forward;
            if (hopping)
            {
                // In the air: it's thrown off its way, and hides when it's down.
                var v = body.linearVelocity;
                body.linearVelocity = Flat(v) * 0.4f + away * Set.recoilSpeed + Vector3.up * v.y;
                ownHop = true;
                hopWhenDown = true;
                return;
            }
            body.linearVelocity = away * Set.recoilSpeed + Vector3.up * Mathf.Min(0f, body.linearVelocity.y);
            Think(Plan.Cover);
        }

        // Too weak to hurt (a bug would flinch): it only wobbles.
        private void TooSoft(Rigidbody by)
        {
            var jiggle = GetComponentInChildren<Game.VFX.Jiggle>();
            if (Reacts && jiggle != null) jiggle.Hit(0.3f, by.gameObject);
        }

        private void StopMoves(ChaseHit kind)
        {
            plan = Plan.None;
            hopWhenDown = takeNative = false;
            // The player walking up to it took the last one: the FSM's long hop would carry it off as it breaks.
            if (Set.damage && kind == ChaseHit.Approach) body.linearVelocity = Vector3.up * 2f;
            if (!Reacts) return;
            if (kind is ChaseHit.None or ChaseHit.Approach) return;
            Squeak();
            Wear(true, 10f);
        }

        private void Squeak()
        {
            if (voice == null || Set.squeaks.Length == 0) return;
            var clip = Set.squeaks[Random.Range(0, Set.squeaks.Length)];
            // (Its laugh stops: it's in the same mouth.)
            voice.Stop();
            if (clip != null) voice.PlayOneShot(clip, Set.squeakVolume);
        }

        // ------------------------------------------------------------------------------------------------ looks

        private void FindLooks()
        {
            foreach (Transform part in GetComponentsInChildren<Transform>(true))
            {
                if (part == transform || !part.TryGetComponent<MeshRenderer>(out var shown)) continue;
                if (look == null && part.name.StartsWith("pumpkin_"))
                {
                    look = part;
                    lookRest = part.localRotation;
                    shellLook = shown;
                    shellMesh = part.GetComponent<MeshFilter>();
                }
                if (part.TryGetComponent<RandomFace>(out var its))
                {
                    face = its;
                    faceMesh = part.GetComponent<MeshFilter>();
                    faceLook = shown;
                }
            }
            foreach (Transform part in GetComponentsInChildren<Transform>(true))
                if (part.name.EndsWith("_crack_pos")) cracks = part.gameObject;
        }

        /// <summary>The face it wears for a hit now, or null: its own (Play tests).</summary>
        public Mesh MoodNow => faceUntil <= 0f ? null : carvedMood ? shellMesh.sharedMesh : faceMesh.sharedMesh;

        // Its face for a moment: shocked, or dizzy. (One of the player's own drawings stays.)
        private void Wear(bool dizzy, float seconds)
        {
            if (face == null || !face.isActiveAndEnabled)
            {
                WearCarved(dizzy ? Set.carvedDizzy : Set.carvedSurprised, seconds);
                return;
            }
            var mood = dizzy ? Set.dizzy : Set.surprised;
            if (mood == null || face.WearsDrawing) return;
            faceMesh.sharedMesh = mood;
            faceUntil = Time.time + seconds;
            if (cracked) FaceOver(true);
        }

        // Halloween's pumpkin has its face carved into its shell: the same shell with other eyes and another mouth, only
        // drawn (its collider, its hops and its FSMs know nothing of it).
        private void WearCarved(Mesh mood, float seconds)
        {
            if (mood == null || shellMesh == null || (!carvedMood && shellMesh.sharedMesh != Set.carved)) return;
            carvedMood = true;
            shellMesh.sharedMesh = mood;
            faceUntil = Time.time + seconds;
            if (cracked) ShellOver(true);
        }

        // The cracked shell stands aside while the carved mood shows.
        private void ShellOver(bool mine)
        {
            if (shellLook == null) return;
            foreach (var part in GetComponentsInChildren<MeshRenderer>())
                if (part.name.StartsWith("pumpkin_evil_")) part.enabled = !mine;
            shellLook.enabled = mine;
        }

        // The cracked shell has a face of its own: under this one while it shows.
        private void FaceOver(bool mine)
        {
            if (crackedFace == null)
                foreach (var other in GetComponentsInChildren<RandomFace>())
                    if (other != face) other.TryGetComponent(out crackedFace);
            if (crackedFace == null || faceLook == null) return;
            crackedFace.enabled = !mine;
            faceLook.enabled = mine;
        }

        private void Looks()
        {
            if (faceUntil > 0f && Time.time >= faceUntil)
            {
                faceUntil = 0f;
                if (carvedMood)
                {
                    carvedMood = false;
                    shellMesh.sharedMesh = Set.carved;
                    if (cracked) ShellOver(false);
                }
                else if (face != null && !face.WearsDrawing && face.Picked != null)
                {
                    faceMesh.sharedMesh = face.Picked;
                    if (cracked) FaceOver(false);
                }
            }
            if (!Reacts || look == null) return;
            bool last = !defeated && health.Value <= 1f && Hits > 0;
            if (last && Set.cracksAtLast && !cracked && faceUntil <= 0f) Crack();

            var to = Vector2.zero;
            if (Hits > 0 && !defeated && !Busy && Eyes(out var eyes) && Flat(eyes.position - Middle).magnitude < Set.cheekyFrom)
            {
                // Sideways at them, out of the corner of its eye, every few seconds.
                if (Time.time >= cheekyAt)
                {
                    cheekyAt = Time.time + Random.Range(2.4f, 4.2f);
                    cheekyUntil = Time.time + 0.9f;
                    cheekySide = -cheekySide;
                }
                if (Time.time < cheekyUntil) to = new Vector2(30f * cheekySide, -10f * cheekySide);
                if (Set.glint != null && Time.time >= glintAt)
                {
                    glintAt = Time.time + Set.glintEvery * Random.Range(0.8f, 1.2f);
                    var side = Vector3.Cross(Vector3.up, eyes.position - Middle).normalized * cheekySide;
                    var half = shell != null ? shell.bounds.extents : Vector3.one * 0.25f;
                    var spot = Middle + side * half.x * 0.7f + Vector3.up * half.y * 0.45f + (eyes.position - Middle).normalized * half.z * 0.9f;
                    EffectPool.Play(Set.glint, spot, Set.glintSize, 1f);
                }
            }
            lean = Vector2.SmoothDamp(lean, to, ref leanSpeed, 0.09f);
            float shake = 0f;
            worried = last && !Busy && Mathf.Repeat(Time.time, 1.3f) < 0.55f;
            if (worried) shake = Mathf.Sin(Time.time * 48f) * 5f;
            if (lean.sqrMagnitude > 0.01f || worried) look.localRotation = lookRest * Quaternion.Euler(0f, lean.x + shake, lean.y + shake * 0.5f);
            else if (look.localRotation != lookRest) look.localRotation = lookRest;
        }

        // The cracked shell the game has had since its first year (its own "crack" spot makes it) instead of the whole one.
        private void Crack()
        {
            cracked = true;
            if (cracks == null) return;
            cracks.SetActive(true);
            if (shellLook != null) shellLook.enabled = false;
            if (faceLook != null) faceLook.enabled = false;
        }
    }
}
