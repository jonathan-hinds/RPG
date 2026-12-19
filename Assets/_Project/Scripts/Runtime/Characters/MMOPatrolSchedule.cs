using System;
using UnityEngine;

namespace RPGClone.Characters
{
    // Only the realm changes this clock. Server time is NGO synchronized time in seconds.
    [Serializable]
    public struct MMOPatrolSchedule
    {
        public byte id;
        public double pausedSeconds;
        public double stoppedAt;
        public string speaker;
        public Vector3 speakerPosition;

        public readonly bool Stopped => !string.IsNullOrEmpty(speaker);
        public readonly double Elapsed(double now) => (Stopped ? stoppedAt : now) - pausedSeconds;

        public void Face(string characterId, Vector3 position, double now)
        {
            if (!Stopped) stoppedAt = now;
            speaker = characterId;
            speakerPosition = position;
        }

        public void Resume(double now)
        {
            if (!Stopped) return;
            pausedSeconds += Math.Max(0, now - stoppedAt);
            speaker = null;
        }
    }
}
