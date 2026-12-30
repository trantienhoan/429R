using UnityEngine;

namespace Game.Enemies
{
    // The Candy Thief (Candy Finds): an ordinary bug, a little tougher.
    public partial class SpiderBrain
    {
        /// <summary>This many times the health it has, now and as its full health (as a rare bug's).</summary>
        public void MakeTougher(float times)
        {
            if (health == null || times <= 0f) return;
            health.Value = Mathf.Max(1f, Mathf.Round(health.Value * times));
            startHealth = Mathf.Max(startHealth * times, health.Value, 0.01f);
        }
    }
}
