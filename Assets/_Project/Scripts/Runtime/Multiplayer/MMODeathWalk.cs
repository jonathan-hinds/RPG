using System;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    public enum MMOLifePhase { Living, Fallen, Spirit }

    // A copy is included with each reliable character update, including for late joiners.
    [Serializable]
    public struct MMODeathWalk
    {
        public const float ReleaseDelay = 120f;
        public const float RecoveryRange = 35f;
        public const float TalkRange = 5f;
        public const float SpiritSpeed = 1.25f;
        public MMOLifePhase phase;
        public int revision;
        public Vector3 corpse;
        public float yaw;
        public float secondsLeft;

        public readonly struct Site
        {
            public readonly string Name;
            public readonly Vector3 Center;
            public readonly Quaternion Facing;
            public Vector3 Healer => Center - Facing * Vector3.forward * 1.6f;
            public Vector3 Arrival => Center + Facing * Vector3.forward * 2.1f + Vector3.up * .12f;
            public Site(string name, Vector3 position, float yaw)
            {
                Name = name;
                Center = position;
                Facing = Quaternion.Euler(0, yaw, 0);
            }
        }

        public static readonly Site Oathfire = new("Oathfire", new Vector3(2085,49.39f,498), -90);
        public static readonly Site Redwater = new("Redwater", new Vector3(1049,33.02f,1063), 0);

        public static MMODeathWalk Fallen(Vector3 point, float yaw) => new()
        {
            phase = MMOLifePhase.Fallen, corpse = point, yaw = yaw, secondsLeft = ReleaseDelay
        };

        public void Resume(long savedAt, long now)
        {
            if (phase == MMOLifePhase.Fallen)
                secondsLeft = Mathf.Clamp(secondsLeft - Mathf.Max(0, (now - savedAt) / 1000f), 0, ReleaseDelay);
        }

        public Site Graveyard => Vector2.Distance(new(corpse.x, corpse.z), new(Oathfire.Center.x, Oathfire.Center.z))
            <= Vector2.Distance(new(corpse.x, corpse.z), new(Redwater.Center.x, Redwater.Center.z)) ? Oathfire : Redwater;

        public bool CanRecover(Vector3 position) => phase == MMOLifePhase.Spirit &&
            (position - corpse).sqrMagnitude <= RecoveryRange * RecoveryRange;

        public bool CanTalk(Vector3 position) => phase == MMOLifePhase.Spirit &&
            ((position - Oathfire.Healer).sqrMagnitude <= TalkRange * TalkRange ||
             (position - Redwater.Healer).sqrMagnitude <= TalkRange * TalkRange);

        public bool TryChange(string action, int expectedRevision, Vector3 position, out Vector3 destination)
        {
            destination = position;
            if (revision != expectedRevision) return false;
            switch (action)
            {
                case "death.release" when phase == MMOLifePhase.Fallen:
                    destination = Graveyard.Arrival;
                    phase = MMOLifePhase.Spirit;
                    secondsLeft = 0;
                    return true;
                case "death.recover" when CanRecover(position):
                    break;
                case "death.healer" when CanTalk(position):
                    destination = Graveyard.Arrival;
                    break;
                default: return false;
            }
            this = default;
            return true;
        }
    }
}
