using UnityEngine;

namespace RPGClone.Characters
{
    // Lives on the character for one realm session. Gear, level and save refreshes
    // must neither refill it nor round away fractions from small incoming hits.
    public sealed class MMOWarriorRage
    {
        public const int Maximum = 100;
        public MMOCharacterResource Meter { get; } = new(Maximum);
        private float points;
        public float Points => points;

        public MMOWarriorRage() => Reset();

        public void Reset() => Set(0);

        internal void Project(byte current) => Set(current);

        private void Set(float value)
        {
            points = Mathf.Clamp(value, 0, Maximum);
            Meter.SetCurrent(Mathf.FloorToInt(points));
        }

        public void Decay(float elapsed)
        {
            if (points > 0 && elapsed > 0) Set(points - elapsed);
        }

        public void Gain(float amount)
        {
            if (amount > 0) Set(points + amount);
        }

        public bool TrySpend(int cost)
        {
            if (cost < 0 || points < cost) return false;
            Set(points - cost);
            return true;
        }

        public static float SwingGain(float baseSeconds, bool twoHanded, bool critical) =>
            baseSeconds * (twoHanded ? 4.5f : 3.46f) * (critical ? 2f : 1f);

        // A fixed armor assumption for physical contact keeps better mitigation
        // from reducing income. Spells and periodic damage bypass physical armor.
        public static float IncomingGain(int level, float physical, float unarmored)
        {
            float conversion = .0091107836f * level * level + 3.225598133f * level + 4.2652911f;
            return (physical * .5f + unarmored) * 2.5f / conversion;
        }
    }
}
