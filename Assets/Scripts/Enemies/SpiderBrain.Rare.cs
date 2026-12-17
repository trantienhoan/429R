using System.Collections.Generic;
using System.Reflection;
using Game.Combat;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Enemies
{
    // Rare bugs (Resources/Rare Bugs, user 2026-12-17): a normal bug that molts into a scarier, faster, more unpredictable
    // one. See RareBugs for what changes.
    public partial class SpiderBrain
    {
        /// <summary>For testing: the next bug that can turn rare is picked to (whatever the chance, level and limits).</summary>
        public static bool ForceNextRare;

        private static float lastRarePicked = -999f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRareStatics()
        {
            ForceNextRare = false;
            lastRarePicked = -999f;
        }

        private bool rare, rarePending, molting;
        private RareBugs.Kind rareKind;
        private float moltAt = -1f, moltUntil, nextMoltPuff, nextJink;
        private Vector3 shakeNow, shakeWritten;
        private bool shakeApplied;
        private readonly List<Material> rareMaterials = new();
        private GameObject rareAura;
        private bool rareGlowOn;
        private float rareGlowPhase;

        /// <summary>A rare one (it has molted).</summary>
        public bool IsRare => rare;

        /// <summary>Picked to turn rare: it molts once it has seen the player for a few seconds.</summary>
        public bool IsRarePending => rarePending && !rare;

        /// <summary>Molting now (shaking, about to burst out as a rare one).</summary>
        public bool IsMolting => molting;

        /// <summary>How many bugs are rare or about to be.</summary>
        public static int RareCount
        {
            get
            {
                int count = 0;
                foreach (var bug in spiders)
                {
                    if (bug != null && bug.state != State.Dead && (bug.rare || bug.rarePending)) count++;
                }
                return count;
            }
        }

        /// <summary>For testing: makes it molt now (if it can be a rare one at all). True if it will.</summary>
        public bool MoltNow()
        {
            if (rare || state == State.Dead || !CanBeRare(RareBugs.Settings)) return false;
            rarePending = true;
            rareKind = RareBugs.Settings.For(kindTag);
            moltAt = Time.time;
            if (!noticed) Notice(true);
            return true;
        }

        // Whether this bug may be a rare one: a small or normal spider, cockroach or bee after the player, of a kind with
        // numbers in Rare Bugs. Not a mini boss, the white bug, a fat bug, a boss's minion, a tree spider, a slime.
        private bool CanBeRare(RareBugs settings)
        {
            return settings != null && settings.For(kindTag) != null && kindName != SizeClass.Boss && !anomaly && !chaos &&
                   !merged && !calledMinion && !bossMinion && !GoesForObject && !slides && !peaceful && !kamikaze;
        }

        // In Start: picked to turn rare now and then (Chance), within the limits.
        private void RollRare()
        {
            var settings = RareBugs.Settings;
            if (!CanBeRare(settings)) return;
            bool forced = ForceNextRare;
            if (!forced)
            {
                if (settings.chance <= 0f || Game.Leveling.PlayerLevel.InSpecialStage) return;
                if (settings.fromLevel > 0)
                {
                    var level = Game.Leveling.PlayerLevel.Instance;
                    if (level == null || level.Level < settings.fromLevel) return;
                }
                if (Time.time - lastRarePicked < settings.minGap || RareCount >= settings.maxAtOnce) return;
                if (Random.value >= settings.chance) return;
            }
            ForceNextRare = false;
            lastRarePicked = Time.time;
            rarePending = true;
            rareKind = settings.For(kindTag);
        }

        // Every frame before its state runs. True while it molts (nothing else runs then).
        private bool UpdateRare()
        {
            if (rare)
            {
                TryJink();
                return false;
            }
            if (!rarePending) return false;
            // A kamikaze bee on its dive is past turning.
            if (kamikaze)
            {
                rarePending = false;
                return false;
            }
            if (molting)
            {
                DoMolt();
                return molting;
            }
            if (noticed && moltAt < 0f)
            {
                var settings = RareBugs.Settings;
                var delay = settings != null ? settings.moltDelay : new Vector2(3f, 5f);
                moltAt = Time.time + Random.Range(delay.x, Mathf.Max(delay.x, delay.y));
            }
            if (moltAt >= 0f && Time.time >= moltAt && CanStartMolt()) StartMolt();
            return molting;
        }

        // Free to molt: walking about or after the player, not mid attack, not on its dive.
        private bool CanStartMolt()
        {
            if (Holding || !agent.isOnNavMesh) return false;
            if (IsFlying && hasTurn) return false;
            return state == State.Idle || state == State.Wander || state == State.Chase || state == State.Circle ||
                   state == State.Retreat;
        }

        private void StartMolt()
        {
            var settings = RareBugs.Settings;
            molting = true;
            moltUntil = Time.time + (settings != null ? settings.moltSeconds : 1.2f);
            nextMoltPuff = Time.time;
            GiveUpTurn();
            StopShooting();
            Stop();
            Play(AlertLook, true);
            PlayOne(noticeSounds, true);
            // (Send To Own Fsms tells Signalled too.)
            SendToOwnFsms("RareMolt");
        }

        private void DoMolt()
        {
            var settings = RareBugs.Settings;
            Stop();
            if (player != null && player.Camera != null) Face(PlayerFloor());
            if (settings != null && settings.moltPuff != null && Time.time >= nextMoltPuff)
            {
                nextMoltPuff = Time.time + 0.3f;
                EffectPool.Play(settings.moltPuff, BodyMiddle() + Random.insideUnitSphere * (0.12f * Size()), settings.moltPuffSize * Size());
            }
            if (Time.time >= moltUntil) BecomeRare();
        }

        // Out of its shell: the rare one.
        private void BecomeRare()
        {
            molting = false;
            rarePending = false;
            StopShake();
            var settings = RareBugs.Settings;
            var k = rareKind ?? settings?.For(kindTag);
            if (settings == null || k == null) return;
            rare = true;
            rareKind = k;

            // Its own copies of its size and attacks, so nothing shared changes.
            kind = CopyOf(kind);
            var own = new List<AttackMove>();
            foreach (var attack in attacks)
            {
                if (attack == null) continue;
                var copy = CopyOf(attack);
                float times = copy.leapToFace ? k.leapTimes : k.lungeTimes;
                copy.lunge *= times;
                copy.maxDistance *= times;
                // A leap from further off (a run-up): right under the face it bites instead.
                if (copy.leapToFace)
                {
                    copy.weight *= k.leapWeightTimes;
                    copy.minDistance *= times;
                }
                if (copy.clingToFace) copy.clingBiteSeconds = Mathf.Max(0.2f, copy.clingBiteSeconds * k.clingBiteTimes);
                own.Add(copy);
            }
            if (k.extraAttack != null && k.extraAttack.weight > 0f && !string.IsNullOrEmpty(k.extraAttack.animation))
            {
                var extra = CopyOf(k.extraAttack);
                extra.usedBy = Sizes.Small | Sizes.Normal | Sizes.Boss;
                own.Add(extra);
            }
            attacks = own;

            // Tougher, faster, restless.
            if (health != null)
            {
                health.Value = Mathf.Max(1f, Mathf.Round(health.Value * k.healthTimes));
                startHealth = Mathf.Max(startHealth * k.healthTimes, health.Value, 0.01f);
            }
            moveSpeedScale *= k.speedTimes;
            attackCooldown *= k.restTimes;
            pauseSeconds *= 0.5f;
            attackRange *= k.attackRangeTimes;
            kind.dodgeChance = Mathf.Max(kind.dodgeChance, k.dodgeChance);
            dodgeCooldown *= k.dodgeCooldownTimes;
            fleeBelowHealth = 0f;
            hideChance = 0f;
            nextJink = Time.time + Random.Range(0.5f, 1.2f);

            // Holds on to the face harder and longer.
            clingSlapSpeed *= k.clingSlapTimes;
            clingGooEvery /= k.clingGooTimes;
            clingGooBlobs *= k.clingGooTimes;

            // More web.
            if (webBall != null)
            {
                kind.webs = kind.webs || k.webs;
                webCooldown *= k.webCooldownTimes;
                webSpeed *= k.webSpeedTimes;
                webRange.y *= k.webRangeTimes;
                maxWebShooters += k.extraWebShooters;
                nextWeb = Mathf.Min(nextWeb, Time.time + 1f);
            }

            // Fliers: faster dives, shorter waits, more feints.
            if (flies)
            {
                diveSpeed *= k.diveSpeedTimes;
                climbSpeed *= k.diveSpeedTimes;
                highWait *= k.highWaitTimes;
                feintChance = Mathf.Max(feintChance, k.feintChance);
                homingReach *= k.homingTimes;
                if (!k.kamikaze) kamikazeChance = 0f;
            }

            if (TryGetComponent(out EnemyHitDamage hits)) hits.Exp = Mathf.FloorToInt(hits.Exp * settings.expTimes + 0.5f);

            // Bigger, darker, glowing, in its aura, with a deeper voice.
            fullScale *= settings.sizeTimes;
            transform.localScale *= settings.sizeTimes;
            if (speaker != null) speaker.pitch = kind.pitch * settings.pitchTimes;
            TintRare(settings);
            MakeRareAura(settings);

            if (settings.moltBurst != null) EffectPool.Play(settings.moltBurst, BodyMiddle(), settings.moltBurstSize * Size());
            if (rotBurstSound != null) PlayOne(rotBurstSound, true);
            else PlayOne(hitSounds, true);
            Debug.Log($"[Rare Bugs] {name} molted: health {(health != null ? health.Value : 0f):0}, speed x{k.speedTimes:0.##}, " +
                      $"{attacks.Count} attacks, webs {(webBall != null && kind.webs ? "yes" : "no")}.", this);
            SendToOwnFsms("Rare");

            // Straight at the player.
            nextAttack = Mathf.Min(nextAttack, Time.time + 0.3f);
            if (!noticed) Notice(true);
            else if (state != State.Dead)
            {
                Enter(State.Chase, 0f);
                Play(RunLook);
            }
        }

        // A quick hop to one side as it comes (never in flight): it doesn't come in a straight line.
        private void TryJink()
        {
            if (rareKind == null || rareKind.jinkEvery.y <= 0f || flies || Time.time < nextJink) return;
            nextJink = Time.time + Random.Range(rareKind.jinkEvery.x, Mathf.Max(rareKind.jinkEvery.x, rareKind.jinkEvery.y));
            if (!noticed || GoesForObject || Holding || !agent.isOnNavMesh) return;
            if (state != State.Chase && state != State.Circle && state != State.Retreat) return;
            float distance = PlayerDistance();
            if (distance < 1.2f || distance > 7f) return;
            var toPlayer = PlayerFloor() - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.0001f) return;
            toPlayer.Normalize();
            var across = Vector3.Cross(Vector3.up, toPlayer);
            float sign = Random.value < 0.5f ? -1f : 1f;
            float far = dodgeDistance * rareKind.jinkDistance;
            // Mostly sideways, now a little in, now a little back.
            var direction = (across * sign + toPlayer * Random.Range(-0.35f, 0.6f)).normalized;
            if (!HasRoom(direction, far))
            {
                direction = (-across * sign + toPlayer * Random.Range(-0.35f, 0.6f)).normalized;
                if (!HasRoom(direction, far)) return;
            }
            dodgeVelocity = direction * (far / Mathf.Max(0.1f, dodgeSeconds));
            Enter(State.Dodge, dodgeSeconds);
            Stop();
            Play(DodgeAnimationFor(direction) ?? RunLook, true);
            SendToOwnFsms("Dodge");
            Signalled?.Invoke(this, "Jink");
        }

        // A rare one's wind-up lasts a random share of the usual: sometimes it hardly warns.
        private float RareWindUp()
        {
            if (!rare || rareKind == null) return 1f;
            return Random.Range(rareKind.windUpTimes.x, Mathf.Max(rareKind.windUpTimes.x, rareKind.windUpTimes.y));
        }

        private float RareDamageTimes => rare && rareKind != null ? rareKind.damageTimes : 1f;

        // A rare one doesn't wait for its turn.
        private bool RareSkipsQueue => rare;

        // A rare one isn't knocked off the face by a light tap (only a slap or a real hit).
        private bool RareHoldsOn => rare;

        // Its web ball (or sting) shot: a rare one spits a fan, the main ball in the middle.
        private void RareExtraWebs(Vector3 mouth, Vector3 chest, float speed, float gravity)
        {
            if (!rare || rareKind == null || rareKind.webFan <= 1 || webBall == null) return;
            var flat = chest - mouth;
            int extras = rareKind.webFan - 1;
            float side = Random.value < 0.5f ? -1f : 1f;
            for (int i = 1; i <= extras; i++)
            {
                // Two balls: one to a random side; three: both sides; and so on, further out.
                float angle = rareKind.webFanAngle * ((i + 1) / 2) * (i % 2 == 1 ? side : -side);
                var to = mouth + Quaternion.AngleAxis(angle, Vector3.up) * flat;
                var ball = Instantiate(webBall, mouth, Quaternion.identity);
                ball.transform.localScale = webBall.transform.localScale * Mathf.Clamp(Size(), 0.6f, 1.6f);
                var velocity = WebBall.Aim(mouth, to, speed, gravity);
                if (ball.TryGetComponent(out WebBall web)) web.Launch(velocity, transform);
                else if (ball.TryGetComponent(out Rigidbody body)) body.linearVelocity = velocity;
            }
        }

        // After the Animator: the molt's shake, the glow's pulse.
        private void RareLateUpdate()
        {
            if (molting && models != null)
            {
                var settings = RareBugs.Settings;
                float shake = settings != null ? settings.moltShake : 0.03f;
                float seconds = settings != null ? settings.moltSeconds : 1.2f;
                float k = Mathf.Clamp01(1f - (moltUntil - Time.time) / Mathf.Max(0.1f, seconds));
                if (shakeApplied && models.localPosition == shakeWritten) models.localPosition -= shakeNow;
                shakeNow = Random.insideUnitSphere * (shake * Mathf.Lerp(0.35f, 1f, k));
                shakeNow.y = Mathf.Abs(shakeNow.y) * 0.5f;
                models.localPosition += shakeNow;
                shakeWritten = models.localPosition;
                shakeApplied = true;
            }
            if (rareGlowOn) PulseGlow();
        }

        private void StopShake()
        {
            if (shakeApplied && models != null && models.localPosition == shakeWritten) models.localPosition -= shakeNow;
            shakeApplied = false;
            shakeNow = Vector3.zero;
        }

        // Its own copies of its materials, darker and redder, with a glow that pulses.
        private void TintRare(RareBugs settings)
        {
            var holder = models != null ? models : transform;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) continue;
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, m.GetColor(BaseColorId) * settings.bodyTint);
                    else if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_Color") * settings.bodyTint);
                    if (m.HasProperty(EmissionColorId))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                    rareMaterials.Add(m);
                }
                r.materials = mats;
            }
            rareGlowOn = rareMaterials.Count > 0;
            rareGlowPhase = Random.value * 6f;
            PulseGlow();
        }

        private void PulseGlow()
        {
            var settings = RareBugs.Settings;
            if (settings == null) return;
            float wave = 0.5f + 0.5f * Mathf.Sin((Time.time + rareGlowPhase) * settings.glowPulses * Mathf.PI * 2f);
            var colour = settings.glow * Mathf.Lerp(settings.glowStrength.x, settings.glowStrength.y, wave * wave);
            foreach (var m in rareMaterials)
            {
                if (m != null && m.HasProperty(EmissionColorId)) m.SetColor(EmissionColorId, colour);
            }
        }

        // The aura round its body (like the chaos one's, tinted), on its model so it rises with a flier.
        private void MakeRareAura(RareBugs settings)
        {
            if (settings.aura == null) return;
            var holder = models != null ? models : transform;
            var body = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) continue;
                if (any) body.Encapsulate(r.bounds);
                else body = r.bounds;
                any = true;
            }
            float across = any ? Mathf.Max(body.size.x, body.size.z) : 1f;
            rareAura = Instantiate(settings.aura, holder);
            rareAura.name = "Rare_Aura";
            var t = rareAura.transform;
            t.position = any ? body.center : holder.position;
            t.rotation = Quaternion.identity;
            t.localScale = Vector3.one * (across * settings.auraWidth / Mathf.Max(0.0001f, Mathf.Abs(holder.lossyScale.x)));
            foreach (var system in rareAura.GetComponentsInChildren<ParticleSystem>())
            {
                var main = system.main;
                var colour = main.startColor;
                switch (colour.mode)
                {
                    case ParticleSystemGradientMode.Color:
                        colour.color *= settings.auraTint;
                        break;
                    case ParticleSystemGradientMode.TwoColors:
                        colour.colorMin *= settings.auraTint;
                        colour.colorMax *= settings.auraTint;
                        break;
                }
                main.startColor = colour;
            }
        }

        // Where its body is, about.
        private Vector3 BodyMiddle()
        {
            return transform.position + Vector3.up * (0.2f * Size() + flyLift + leapLift);
        }

        // It died (any way): the molt stops, the aura fades, the glow goes out.
        private void RareGone()
        {
            if (molting)
            {
                molting = false;
                StopShake();
            }
            rarePending = false;
            if (rareAura != null)
            {
                foreach (var system in rareAura.GetComponentsInChildren<ParticleSystem>())
                    system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (rareGlowOn)
            {
                rareGlowOn = false;
                foreach (var m in rareMaterials)
                {
                    if (m != null && m.HasProperty(EmissionColorId)) m.SetColor(EmissionColorId, Color.black);
                }
            }
        }

        // Killed by the player: its candies and a dark puff.
        private void RareDied(EnemyHitDamage enemy)
        {
            if (!rare) return;
            var settings = RareBugs.Settings;
            if (settings == null) return;
            if (settings.moltBurst != null) EffectPool.Play(settings.moltBurst, BodyMiddle(), settings.moltBurstSize * 0.7f * Size());
            if (enemy == null || !enemy.KilledByPlayer || enemy.noReward) return;
            if (settings.candyCount <= 0 || settings.candies == null || settings.candies.Length == 0) return;
            // A flier's come out just above the floor under it: dropped from up there they'd break as they land.
            var at = IsFlying || flyLift > 0.3f ? transform.position + Vector3.up * 0.5f : Game.Bonus.CandyFountain.TopOf(gameObject);
            Game.Bonus.CandyFountain.Play(at, settings.candyCount, settings.candies, 0.5f, new Vector2(2.5f, 4f), new Vector2(0.8f, 2f));
        }

        private void RareCleanUp()
        {
            foreach (var m in rareMaterials)
            {
                if (m != null) Destroy(m);
            }
            rareMaterials.Clear();
        }

        private static readonly MethodInfo CloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        private static T CopyOf<T>(T thing) where T : class => thing == null ? null : (T)CloneMethod.Invoke(thing, null);

        /// <summary>
        /// For Set Up Rare Bugs: a copy of one of this bug's attacks, by name (e.g. the spider mini boss's "Pounce"), or
        /// null.
        /// </summary>
        public AttackMove CopyAttack(string attackName)
        {
            foreach (var attack in attacks)
            {
                if (attack != null && attack.name == attackName) return CopyOf(attack);
            }
            return null;
        }
    }
}
