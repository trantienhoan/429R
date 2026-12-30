using Game.Bonus;
using Game.Combat;
using Game.Enemies;
using UnityEngine;

namespace Game.Adventure
{
    /// <summary>
    /// The Candy Thief (Candy Finds): one ordinary bug of a middle room carries a big magic candy on its back, is a little
    /// tougher and laughs. Beaten in time, it's a choice of three; after its ten seconds (a pause doesn't count) it's gone in a
    /// puff with the candy, and counts as gone for its wave. It never has a seed piece or anything the room needs.
    /// </summary>
    public class CandyThief : MonoBehaviour
    {
        private AdventureSettings.Finds set;
        private EnemyHitDamage hits;
        private ModelLook candy;
        private float left, nextSpark;
        private bool over;

        /// <summary>For tests: seconds until it's off.</summary>
        public float Left => left;

        public static CandyThief PutOn(SpiderBrain bug, AdventureSettings.Finds set)
        {
            var made = bug.gameObject.AddComponent<CandyThief>();
            made.set = set;
            made.left = set.thiefSeconds;
            made.hits = bug.GetComponentInChildren<EnemyHitDamage>();
            bug.MakeTougher(set.thiefHealth);
            var powers = AdventureSettings.I.powers;
            var look = powers.list[(int)(RoomPlan.Roll(AdventureRun.Seed, "find.thief.look") * powers.list.Length) % powers.list.Length].model;
            made.candy = ModelLook.Make(look, null, set.thiefCandy);
            if (made.candy != null) made.candy.Glow(0.5f);
            made.Laugh(1f);
            return made;
        }

        private void Laugh(float pitch)
        {
            var laughs = AdventureSettings.I.rooms.laughs;
            if (laughs.Length > 0) TrialSound.Play(laughs[Random.Range(0, laughs.Length)], transform.position, 0.8f, 1.35f * pitch);
        }

        private Vector3 Over => hits != null ? hits.BodyCenter + Vector3.up * (set.thiefCandy * 0.5f + 0.12f * Mathf.Max(1f, transform.lossyScale.y)) : transform.position + Vector3.up * 0.3f;

        private void Update()
        {
            if (over || Time.deltaTime <= 0f) return;
            if (hits == null || hits.IsDead) return;
            left -= Time.deltaTime;
            if (candy != null) candy.transform.position = Over;
            if (Time.time >= nextSpark)
            {
                nextSpark = Time.time + 1.4f;
                if (AdventureSettings.I.powers.taken != null) EffectPool.Play(AdventureSettings.I.powers.taken, Over, 0.15f);
            }
            if (left > 0f) return;
            // Off with it: nobody beat it, so nobody is paid, and its wave has one less.
            over = true;
            Laugh(1.1f);
            if (AdventureSettings.I.powers.freezePuff != null) EffectPool.Play(AdventureSettings.I.powers.freezePuff, Over, 1f);
            CandyFinds.Log.Add("the Candy Thief got away");
            hits.noReward = true;
            EnemyWave.Kill(gameObject);
        }

        /// <summary>Beaten in time? (Once.)</summary>
        public bool Caught()
        {
            if (over) return false;
            over = true;
            return true;
        }

        private void LateUpdate()
        {
            if (candy != null && (over || hits == null || hits.IsDead)) { Destroy(candy.gameObject); candy = null; }
        }

        private void OnDestroy()
        {
            if (candy != null) Destroy(candy.gameObject);
        }
    }
}
