using UnityEngine;

namespace RPGClone.Water
{
    public sealed class MMOBreath
    {
        public const float Capacity = 60f;
        public float Seconds { get; private set; } = Capacity;
        private float drowningTime;

        // Consume the partial frame that crosses zero exactly once.
        public int Advance(bool submerged, float delta, int maxHealth)
        {
            if (!submerged)
            {
                Seconds = Mathf.Min(Capacity, Seconds + delta * 10f);
                drowningTime = 0;
                return 0;
            }

            drowningTime += Mathf.Max(0, delta - Seconds);
            Seconds = Mathf.Max(0, Seconds - delta);
            int ticks = Mathf.FloorToInt(drowningTime);
            drowningTime -= ticks;
            return ticks * Mathf.CeilToInt(maxHealth * .2f);
        }
    }
}
