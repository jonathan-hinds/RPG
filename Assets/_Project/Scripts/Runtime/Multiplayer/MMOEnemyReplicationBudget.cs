using System.Collections.Generic;

namespace RPGClone.Multiplayer
{
    public sealed class MMOEnemyReplicationBudget
    {
        public const int NearbyCount = 40;
        public const int BackgroundCount = 16;
        private const float NearbyRadius = 120f;
        private readonly List<(float distance, int index)> nearby = new();
        private readonly List<int> selected = new(NearbyCount + BackgroundCount);

        public void Begin() => nearby.Clear();

        public void Consider(int index, float distanceSquared, bool attackingViewer)
        {
            if (attackingViewer || distanceSquared <= NearbyRadius * NearbyRadius)
                nearby.Add((attackingViewer ? -1f : distanceSquared, index));
        }

        public List<int> Select(int count, int start)
        {
            selected.Clear();
            nearby.Sort();
            for (int i = 0; i < nearby.Count && i < NearbyCount; i++)
                selected.Add(nearby[i].index);
            // Rotate through stable spawn order, so dense areas cannot starve distant spawns.
            for (int i = 0; i < BackgroundCount && i < count; i++)
            {
                int index = (start + i) % count;
                if (!selected.Contains(index)) selected.Add(index);
            }
            return selected;
        }
    }
}
