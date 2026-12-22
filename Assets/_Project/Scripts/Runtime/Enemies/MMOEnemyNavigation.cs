using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.Enemies
{
    // Land movement during combat and evade. Roaming still uses Unity's normal
    // destination queue, which can be several seconds deep in a populated zone.
    public struct MMOEnemyNavigation
    {
        private const int MaxImmediateRoutesPerFrame = 6;
        private const float MaxImmediateDistance = 60f;
        private static int pathFrame, routesThisFrame;
        private NavMeshPath path;

        public bool Route(NavMeshAgent agent, Vector3 destination, Vector3? fallback = null)
        {
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return false;
            if (pathFrame != Time.frameCount)
            {
                pathFrame = Time.frameCount;
                routesThisFrame = 0;
            }

            // Long routes and overflow must not monopolize the simulation tick.
            // Never requeue a pending request. A subsequent chase refresh can
            // replace it immediately when capacity becomes available.
            if (routesThisFrame >= MaxImmediateRoutesPerFrame ||
                (agent.nextPosition - destination).sqrMagnitude > MaxImmediateDistance * MaxImmediateDistance)
                return agent.pathPending || agent.SetDestination(destination);

            ++routesThisFrame;
            path ??= new NavMeshPath();
            // Calculate separately so a refresh doesn't clear the route in use.
            bool found = agent.CalculatePath(destination, path);
            if ((!found || path.status != NavMeshPathStatus.PathComplete) && fallback.HasValue
                && NavMesh.SamplePosition(fallback.Value, out var hit, 3f, agent.areaMask)
                && hit.position != destination)
                found = agent.CalculatePath(hit.position, path);

            return found && path.status != NavMeshPathStatus.PathInvalid && agent.SetPath(path);
        }
    }
}
