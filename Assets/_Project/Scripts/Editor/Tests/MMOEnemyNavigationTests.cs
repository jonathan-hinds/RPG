using System.Collections;
using NUnit.Framework;
using RPGClone.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace RPGClone.EditorTests
{
    public sealed class MMOEnemyNavigationTests
    {
        [TestCase(2.4f, true)]
        [TestCase(2.5f, true)]
        [TestCase(2.6f, false)]
        [TestCase(10f, false)]
        public void ContactHoldEndsWhenTargetEscapes(float distance, bool hold)
        {
            var margin = typeof(MMOEnemyController).GetMethod("WithinContactMargin",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(margin);
            Assert.AreEqual(hold, margin.Invoke(null, new object[] { distance * distance, 2.4f }));
        }

        // Engine navigation only. No clients, actor data or session substitutes.
        [UnityTest]
        public IEnumerator CombatRouteStartsAndRefreshesDuringBackgroundPathRequests()
        {
            yield return new EnterPlayMode();
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(
                "Assets/Experimental_ClassicInspiredWorld/Highland navigation.asset");
            Assert.NotNull(data);
            var surface = NavMesh.AddNavMeshData(data);
            var container = new GameObject("Enemy navigation test");
            int previousRate = Time.captureFramerate;
            try
            {
                Time.captureFramerate = 30;
                Assert.True(NavMesh.SamplePosition(new Vector3(1881, 50.5f, 645), out var origin, 3, NavMesh.AllAreas));
                Vector3 start = origin.position;
                Vector3 forward = Vector3.zero;
                for (int i = 0; i < 24; ++i)
                {
                    Vector3 direction = Quaternion.Euler(0, i * 15, 0) * Vector3.forward;
                    if (!NavMesh.SamplePosition(start + direction * 25, out var end, 8, NavMesh.AllAreas)
                        || NavMesh.Raycast(start, end.position, out _, NavMesh.AllAreas)) continue;
                    forward = end.position - start;
                    break;
                }
                Assert.That(forward.magnitude, Is.GreaterThan(16));
                NavMeshAgent MakeAgent()
                {
                    var go = new GameObject("Navigation agent");
                    go.transform.SetParent(container.transform);
                    go.transform.SetPositionAndRotation(start, Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, Vector3.up)));
                    var a = go.AddComponent<NavMeshAgent>();
                    a.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
                    a.speed = 8.2857f;
                    a.acceleration = 83;
                    a.autoBraking = false;
                    return a;
                }

                var chase = MakeAgent();
                yield return null;
                for (int i = 0; i < 128; ++i) Assert.True(MakeAgent().SetDestination(start + forward));
                var navigation = new MMOEnemyNavigation();
                for (int frame = 0; frame < 30; ++frame)
                {
                    if (frame % 3 == 0)
                    {
                        Vector3 point = start + forward * (.6f + frame * .012f);
                        Assert.True(NavMesh.SamplePosition(point, out var hit, 5, NavMesh.AllAreas));
                        Assert.True(navigation.Route(chase, hit.position));
                        Assert.False(chase.pathPending);
                    }
                    yield return null;
                    if (frame >= 2) Assert.Greater(chase.velocity.magnitude, .1f, $"Stopped at frame {frame}");
                }
                Assert.Greater(Vector3.Distance(start, chase.nextPosition), 6f);
                chase.isStopped = true;
                chase.ResetPath();
                yield return null;
                chase.isStopped = false;
                Assert.True(navigation.Route(chase, start + forward));
                Assert.False(chase.pathPending);
                yield return null;
                yield return null;
                Assert.Greater(chase.velocity.magnitude, .1f);
            }
            finally
            {
                foreach (var agent in container.GetComponentsInChildren<NavMeshAgent>()) agent.enabled = false;
                Object.Destroy(container);
                surface.Remove();
                Time.captureFramerate = previousRate;
            }
            yield return new ExitPlayMode();
        }

        [UnityTearDown]
        public IEnumerator RestoreEditMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
