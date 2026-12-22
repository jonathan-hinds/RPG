using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Water;
using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.Enemies
{
    // Water is excluded from the land bake. Walk to its edge, then cross the
    // shallow margin and swim in 3D. Keep a route back to the last safe nav point.
    public sealed class MMOShorePursuit
    {
        private readonly List<Vector3> route = new();
        private readonly Collider[] overlaps = new Collider[16];
        private MMOWaterBody body;
        private MMOEnemyNavigation navigation;
        private float nextPath;
        private float blocked;
        public float Speed { get; private set; }
        public bool Crossing => route.Count > 0;

        public void Reset()
        {
            route.Clear();
            body = null;
            nextPath = blocked = Speed = 0;
        }

        public bool Chase(NavMeshAgent agent, MMOWaterBody water, Vector3 target, float speed, bool inRange)
        {
            Speed = 0;
            if (speed <= 0) return true;
            var p = agent.transform.position;
            if (!Crossing)
            {
                if (!agent.isOnNavMesh) return false;
                if (inRange)
                {
                    agent.isStopped = true;
                    return true;
                }
                var shore = water.Shore(p, target);
                var approach = shore - p;
                approach.y = 0;
                if (approach.sqrMagnitude > 16f && !NearEdge(agent, target))
                {
                    if (Time.time >= nextPath)
                    {
                        nextPath = Time.time + .3f;
                        if (agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathPartial &&
                            agent.remainingDistance < .5f) return false;
                        agent.speed = speed;
                        agent.stoppingDistance = .2f;
                        agent.isStopped = false;
                        if (!NavMesh.SamplePosition(shore, out var bank, 8f, agent.areaMask) ||
                            !navigation.Route(agent, bank.position)) return false;
                    }
                    return true;
                }
                body = water;
                route.Add(p);
                agent.ResetPath();
                agent.enabled = false;
            }
            if (!water && TryLand(agent, p)) return true;
            if (inRange) return true;

            bool swimming = MMOWaterBody.At(p, MMOWaterBody.FloatDepth - .04f);
            float step = speed * Time.deltaTime;
            var next = WaterStep(p, target, body.Level, swimming, water, step);
            // Walk the exposed shelf instead of cutting through the terrain.
            var terrain = Terrain.activeTerrain;
            if (terrain)
            {
                float floor = terrain.SampleHeight(next) + terrain.transform.position.y;
                if (floor - p.y > step + .25f) return false;
                next.y = Mathf.Max(next.y, floor);
            }
            if (Obstructed(agent, next) || (next - p).sqrMagnitude < .0000001f)
            {
                blocked += Time.deltaTime;
                return blocked < 1.5f;
            }
            blocked = 0;
            if ((p - route[^1]).sqrMagnitude >= 1f)
            {
                if (route.Count >= 512) return false;
                route.Add(p);
            }
            Move(agent, next);
            if (!water) TryLand(agent, next);
            return true;
        }

        public static Vector3 WaterStep(Vector3 position, Vector3 target, float level,
            bool swimming, bool targetInWater, float runStep)
        {
            // Surface first on the way out. Follow a dive only after reaching float depth.
            float surface = level - MMOWaterBody.FloatDepth;
            target.y = swimming && targetInWater ? Mathf.Min(target.y, surface) : surface;
            return Vector3.MoveTowards(position, target, runStep * (swimming ? .6746f : 1f));
        }

        private static bool NearEdge(NavMeshAgent agent, Vector3 target)
        {
            return (target - agent.transform.position).sqrMagnitude < 100f &&
                agent.Raycast(target, out var edge) && edge.distance < 1.3f;
        }

        private bool Obstructed(NavMeshAgent agent, Vector3 next)
        {
            int count = Physics.OverlapCapsuleNonAlloc(next + Vector3.up * .5f,
                next + Vector3.up * 1.55f, .29f, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = overlaps[i];
                if (!(c is TerrainCollider) && !c.transform.IsChildOf(agent.transform) &&
                    !c.GetComponentInParent<MMOCharacterIdentity>()) return true;
            }
            return false;
        }

        private void Move(NavMeshAgent agent, Vector3 next)
        {
            var delta = next - agent.transform.position;
            Speed = delta.magnitude / Mathf.Max(Time.deltaTime, .0001f);
            delta.y = 0;
            if (delta.sqrMagnitude > .000001f) agent.transform.forward = delta;
            agent.transform.position = next;
        }

        private bool TryLand(NavMeshAgent agent, Vector3 p)
        {
            if (MMOWaterBody.At(p, .05f) || !NavMesh.SamplePosition(p, out var hit, .65f, agent.areaMask)) return false;
            agent.transform.position = hit.position;
            agent.enabled = true;
            Reset();
            return true;
        }

        public void Return(NavMeshAgent agent, float speed)
        {
            Speed = 0;
            if (speed <= 0) return;
            var next = Vector3.MoveTowards(agent.transform.position, route[^1], speed * Time.deltaTime);
            Move(agent, next);
            if (next != route[^1]) return;
            if (route.Count > 1)
            {
                route.RemoveAt(route.Count - 1);
                return;
            }
            // The first point came from a bound land agent, before disabling navigation.
            agent.enabled = true;
            Reset();
        }
    }
}
