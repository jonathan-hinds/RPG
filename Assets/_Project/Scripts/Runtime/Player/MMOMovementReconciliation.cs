using UnityEngine;

namespace RPGClone.Player
{
    // Both sides sample just before applying a new input. No cross-machine clock comparison.
    public sealed class MMOMovementReconciliation
    {
        private struct Sample
        {
            public uint sequence;
            public Vector3 predicted;
            public Vector3 corrections;
        }

        private readonly Sample[] samples = new Sample[64];
        private uint lastAck;
        private Vector3 corrections;
        private Vector3 remaining;

        public void Record(uint sequence, Vector3 position)
        {
            if (sequence == 0) return;
            samples[sequence % samples.Length] = new Sample
            {
                sequence = sequence, predicted = position, corrections = corrections
            };
        }

        // True only when normal motor correction cannot reasonably recover the divergence.
        public bool Acknowledge(uint sequence, Vector3 authority, Vector3 current, out Vector3 warp)
        {
            warp = default;
            if (sequence <= lastAck) return false;
            Sample sample = samples[sequence % samples.Length];
            if (sample.sequence != sequence) return false;
            lastAck = sequence;
            // Don't reapply steps already taken while this reply was in flight.
            Vector3 applied = corrections - sample.corrections;
            Vector3 error = authority - sample.predicted - applied;
            if (error.sqrMagnitude > 8f * 8f)
            {
                remaining = corrections = default;
                System.Array.Clear(samples, 0, samples.Length);
                warp = authority;
                return true;
            }
            bool moving = (current - sample.predicted - applied).sqrMagnitude > .0004f;
            float tolerance = moving ? .18f : .025f;
            remaining = error.sqrMagnitude > tolerance * tolerance ? error : default;
            return false;
        }

        public Vector3 Step(float seconds)
        {
            Vector3 step = Vector3.ClampMagnitude(remaining * (1f - Mathf.Exp(-8f * seconds)), 2f * seconds);
            remaining -= step;
            corrections += step;
            return step;
        }
    }
}
