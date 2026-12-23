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

        public void ResetPrediction()
        {
            remaining = corrections = default;
            System.Array.Clear(samples, 0, samples.Length);
        }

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
                ResetPrediction();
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

    // Play server path samples a fraction behind arrival. The duration is relative to the
    // start of this Charge, so jitter doesn't change the playback speed or require clock sync.
    public sealed class MMOChargePlayback
    {
        private readonly System.Collections.Generic.Queue<Pose> pending = new();
        private struct Pose
        {
            public Vector3 position;
            public Quaternion rotation;
            public float time;
        }

        private Pose previous;
        private float cursor;
        private float latest;
        private bool ending;
        public bool Active { get; private set; }

        public void Receive(Vector3 origin, Quaternion facing, Vector3 position, Quaternion rotation, float elapsed)
        {
            if (ending || (!Active && elapsed < 0f)) return;
            if (!Active)
            {
                previous = new Pose { position = origin, rotation = facing, time = elapsed - .05f };
                cursor = previous.time - .05f;
                Active = true;
            }

            ending = elapsed < 0f;
            latest = ending ? latest + .05f : elapsed;
            pending.Enqueue(new Pose { position = position, rotation = rotation, time = latest });
        }

        public void Advance(float delta, out Vector3 position, out Quaternion rotation)
        {
            cursor += delta;
            while (pending.Count > 0 && pending.Peek().time <= cursor)
                previous = pending.Dequeue();

            if (pending.Count == 0)
            {
                position = previous.position;
                rotation = previous.rotation;
                if (ending || cursor > latest + .5f)
                    Active = ending = false;
                return;
            }

            var next = pending.Peek();
            float t = Mathf.InverseLerp(previous.time, next.time, cursor);
            position = Vector3.Lerp(previous.position, next.position, t);
            rotation = Quaternion.Slerp(previous.rotation, next.rotation, t);
        }
    }
}
