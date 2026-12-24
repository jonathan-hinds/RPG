using UnityEngine;

namespace RPGClone.Enemies
{
    // Keep the sender's sample timeline continuous across irregular packet arrivals.
    // All times are relative durations. No receiver clock is compared to a server clock.
    public struct MMOEnemyMotion
    {
        private const float StopSeconds = .05f;
        private const float MaxContinuousGap = .35f;
        private Vector3 start, end, velocity;
        private Quaternion from, to;
        private float elapsed, duration, turnDuration, predictionSeconds;
        private float gaitSpeed;
        private bool continuous;
        public bool Settled { get; private set; }

        public void Receive(Vector3 position, Quaternion facing, Vector3 target, Quaternion rotation,
            float speed, float sampleSeconds, float maxSeconds, bool snap, bool inCombat = true,
            float walkSpeed = 1.5f)
        {
            // A packet arriving 30 ms early has 30 ms of the previous leg left.
            // A packet arriving late may already have been predicted by that much.
            float remainder = continuous && !Settled ? duration - elapsed : 0f;
            float lastSpeed = Settled ? 0f : gaitSpeed;
            Vector3 travel = target - end;
            start = snap ? target : position;
            from = snap ? rotation : facing;
            end = target;
            to = rotation;
            elapsed = 0;
            velocity = Vector3.zero;
            predictionSeconds = 0f;
            Settled = snap || (start == end && from == to);
            bool sparse = sampleSeconds > MaxContinuousGap;
            float distance = Vector3.Distance(start, end);
            bool moving = speed > .05f && distance > .0001f;
            continuous = moving && !sparse && travel.sqrMagnitude > .000001f;

            if (sparse && !inCombat && !Settled)
            {
                // Distant enemies rotate through the background budget. Don't sprint
                // across multiple seconds of travel in a single nearby update.
                duration = Mathf.Clamp(distance / (moving ? speed : Mathf.Max(.1f, walkSpeed)), .1f, 2f);
            }
            else if (!moving)
            {
                // Never predict through a plant. Walking can finish its last stride.
                duration = inCombat ? StopSeconds : Mathf.Clamp(distance / Mathf.Max(.1f, walkSpeed), .05f, .12f);
            }
            else
            {
                duration = Mathf.Clamp(sampleSeconds + remainder, .05f, Mathf.Max(.1f, maxSeconds));
                if (continuous && sampleSeconds > .0001f)
                {
                    // Bridge a late update or a missed packet, then stop even if
                    // the stream never resumes. Never infer direction from a warp.
                    velocity = Vector3.ClampMagnitude(travel / sampleSeconds, speed);
                    predictionSeconds = Mathf.Min(.15f, 1.25f / speed);
                }
            }

            turnDuration = !moving || Quaternion.Angle(from, to) > 60f
                ? Mathf.Min(.07f, duration) : Mathf.Min(.18f, duration);
            // Network corrections are not changes of gait. Use the server's speed
            // until the end of the stride instead of the local catch-up velocity.
            gaitSpeed = moving ? speed : lastSpeed;
            if (sparse && !inCombat && !moving) gaitSpeed = walkSpeed;
            if (Settled || distance <= .0001f) gaitSpeed = 0f;
        }

        public float Advance(float delta, out Vector3 position, out Quaternion rotation)
        {
            float limit = duration + predictionSeconds;
            elapsed = Mathf.Min(limit, elapsed + Mathf.Max(0f, delta));
            position = elapsed >= duration
                ? end + velocity * (elapsed - duration)
                : Vector3.Lerp(start, end, elapsed / duration);
            rotation = elapsed >= turnDuration ? to : Quaternion.Slerp(from, to, elapsed / turnDuration);
            Settled = elapsed >= limit;
            return Settled ? 0f : gaitSpeed;
        }
    }

    // Terrain and walkable props can sit below the simplified navigation surface.
    // Only move the model. Changing the network root would change melee distance.
    internal struct MMOEnemyGrounding
    {
        private Vector3 sampledAt;
        private bool sampled;
        private float offset;
        private static int groundMask;

        internal float Sample(Transform root, bool swimming = false)
        {
            Vector3 position = root.position;
            if (swimming)
            {
                sampled = false;
                return 0;
            }
            if (sampled && sampledAt == position) return offset;
            sampled = true;
            sampledAt = position;
            offset = TryGround(position, out var hit) ? root.InverseTransformPoint(hit.point).y : 0f;
            return offset;
        }

        internal static bool TryGround(Vector3 position, out RaycastHit hit)
        {
            if (groundMask == 0)
                groundMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask(Characters.MMOCharacterCollisionPolicy.CharacterLayerName);
            return Physics.Raycast(position + Vector3.up * .45f, Vector3.down, out hit,
                1.25f, groundMask, QueryTriggerInteraction.Ignore) && hit.normal.y >= .55f;
        }
    }
}
