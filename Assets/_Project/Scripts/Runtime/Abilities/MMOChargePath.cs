using RPGClone.Characters;
using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.Abilities
{
    // A complete navigation path can still intersect scenery that wasn't baked into the mesh.
    // Probe the same ground and body clearance before committing and while following the route.
    public sealed class MMOChargePath
    {
        public enum Result { Moving, Arrived, Blocked }

        private const float Stride = .3f;
        private const float ArrivalTolerance = .06f;
        private static readonly int World = Physics.DefaultRaycastLayers &
            ~LayerMask.GetMask(MMOCharacterCollisionPolicy.CharacterLayerName);

        private readonly CharacterController body;
        private readonly float stop;
        private readonly float range;
        private readonly NavMeshPath path = new();
        private Vector3[] corners;
        private int next;
        private Vector3 goal;
        private float floor;
        private float lift;
        private float stalled;

        public MMOChargePath(CharacterController body, float stop, float range)
        {
            this.body = body;
            this.stop = stop;
            this.range = range;
        }

        public static bool Visible(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from + Vector3.up, to + Vector3.up, World, QueryTriggerInteraction.Ignore);

        public bool TryPlan(Vector3 target)
        {
            if (!body || !body.enabled) return false;
            Vector3 start = body.transform.position;
            if (!Visible(start, target)) return false;

            // Project a normal jump onto its support, without extending the drop allowed per stride.
            if (!Physics.Raycast(start + Vector3.up * .4f, Vector3.down, out var support, 2.8f,
                    World, QueryTriggerInteraction.Ignore) || support.normal.y < .5f ||
                !NavMesh.SamplePosition(support.point, out var from, 1.25f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(target, out var to, 1.25f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete) return false;

            corners = path.corners;
            goal = target;
            next = 0;
            floor = support.point.y;
            lift = Mathf.Max(0, start.y - floor);
            Vector3 probe = support.point;
            float budget = range * 1.5f;
            foreach (var corner in corners)
            {
                Vector3 delta = Horizontal(corner - probe);
                float distance = delta.magnitude;
                budget -= distance;
                if (budget < 0) return false;
                Vector3 direction = delta.normalized;
                while (distance > .001f)
                {
                    if (InReach(probe, target)) return Visible(probe, target);
                    float step = Mathf.Min(distance, Stride);
                    if (!TryStep(probe + direction * step, out probe)) return false;
                    distance -= step;
                }
            }
            return InReach(probe, target) && Visible(probe, target);
        }

        private bool TryStep(Vector3 point, out Vector3 ground)
        {
            ground = default;
            if (!Physics.Raycast(point + Vector3.up * .55f, Vector3.down, out var hit, 1.25f,
                    World, QueryTriggerInteraction.Ignore) || hit.normal.y < .5f ||
                hit.point.y - point.y > body.stepOffset + .02f) return false;

            ground = hit.point;
            // Leave room for walkable steps and the controller's contact skin.
            float radius = Mathf.Max(.05f, body.radius - body.skinWidth);
            Vector3 bottom = ground + Vector3.up * (body.stepOffset + radius);
            Vector3 top = ground + Vector3.up * (body.height - radius);
            return !Physics.CheckCapsule(bottom, top, radius, World, QueryTriggerInteraction.Ignore);
        }

        private bool InReach(Vector3 position, Vector3 target) =>
            (target - position).sqrMagnitude <= (stop + ArrivalTolerance) * (stop + ArrivalTolerance);

        private static Vector3 Horizontal(Vector3 offset) => new(offset.x, 0, offset.z);

        public Result Advance(Vector3 target, float speed, float seconds)
        {
            if (!body || !body.enabled) return Result.Blocked;
            Transform actor = body.transform;
            if (!InReach(actor.position, target) && (goal - target).sqrMagnitude > .75f * .75f &&
                !TryPlan(target)) return Result.Blocked;

            float remaining = speed * seconds;
            while (!InReach(actor.position, target))
            {
                if (remaining <= .001f) return Result.Moving;
                if (next >= corners.Length) return Result.Blocked;
                Vector3 origin = actor.position;
                Vector3 offset = Horizontal(corners[next] - origin);
                if (offset.sqrMagnitude <= .01f)
                {
                    next++;
                    continue;
                }

                Vector3 direction = offset.normalized;
                float step = Mathf.Min(Stride, remaining, offset.magnitude);
                step = Mathf.Min(step, Vector3.Distance(origin, target) - stop);
                Vector3 probe = origin + direction * step;
                probe.y = floor;
                if (!TryStep(probe, out var ground)) return Result.Blocked;

                actor.rotation = Quaternion.LookRotation(direction);
                // Blend out the jump over the opening strides, keeping the ground probe on terrain.
                lift = Mathf.Max(0, lift - step * .65f);
                body.Move(ground + Vector3.up * (lift - .05f) - origin);
                float progress = Vector3.Dot(actor.position - origin, direction);
                if (progress < step * .2f)
                {
                    stalled += seconds;
                    return stalled >= .12f ? Result.Blocked : Result.Moving;
                }
                stalled = 0;
                floor = ground.y;
                remaining -= step;
            }

            if (!Visible(actor.position, target)) return Result.Blocked;
            Vector3 facing = Horizontal(target - actor.position);
            if (facing.sqrMagnitude > .001f) actor.rotation = Quaternion.LookRotation(facing);
            return Result.Arrived;
        }
    }
}
