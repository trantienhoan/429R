using UnityEngine;

namespace Game.Enemies
{
    // The Fairy's light throws it back where it stands (her last chance, owner 2026-12-29).
    public partial class PumpkinBossBrain
    {
        /// <summary>
        /// The Fairy's light: the blow under way is called off and it reels where it stands for Seconds. Not a dizzy spell:
        /// no stars, no Stun Guard. Its health, form, spot, bugs and its usual rest before the next move stay as they were.
        /// False if there's nothing to throw back (still a head, coming up, changing, dizzy already, dying).
        /// </summary>
        public bool RecoilFromLight(float seconds)
        {
            if ((phase != Phase.Upper && phase != Phase.True) || act == Act.Dizzy) return false;
            // As when its pumpkin breaks under it (Break Butt): a bounce drops, a charge stops dead, a combo is off.
            if (act == Act.Vomit) EndVomit(true);
            throwsLeft = 0;
            waitingForPumpkins = false;
            rageLeft = 0;
            HardStop();
            agent.speed = FormSpeed;
            Begin(Act.Stagger, BeingHit, Mathf.Max(0.1f, seconds), SinkDown(PumpkinBossFx.Blast.Small));
            Say(HurtClip());
            Recoils++;
            return true;
        }

        /// <summary>How often her light threw it back (for tests).</summary>
        public int Recoils { get; private set; }
    }
}
