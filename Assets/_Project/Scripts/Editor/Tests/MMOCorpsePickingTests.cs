using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Animation;
using RPGClone.Enemies;
using RPGClone.Loot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTests
{
    public sealed class MMOCorpsePickingTests
    {
        private const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void FallenCreatureSurfacesStayBodySizedAndReachableAboveTerrain()
        {
            const string path = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>()).First();
                var enemies = roots.SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true))
                    .Where(e => e.GetComponent<MMOCreatureAnimator>()).GroupBy(e => e.Definition).ToList();
                Assert.That(enemies.Any(g => g.Key.name.StartsWith("Wolf_")));
                Assert.That(enemies.Any(g => g.Key.name.StartsWith("Orjin_")));
                foreach (var family in enemies)
                    CheckFamily(family.ToArray(), terrain);
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        private static void CheckFamily(MMOEnemyController[] family, Terrain terrain)
        {
            var copy = Object.Instantiate(family[0].gameObject);
            var floor = terrain.GetComponent<TerrainCollider>();
            var name = family[0].Definition.name;
            try
            {
                var driver = copy.GetComponent<MMOCreatureAnimator>();
                var corpse = copy.GetComponent<MMOLootableCorpse>();
                var fields = new SerializedObject(driver);
                var set = (MMOCreatureAnimationSet)fields.FindProperty("animationSet").objectReferenceValue;
                var animator = (Animator)fields.FindProperty("animator").objectReferenceValue;
                var visual = (Transform)fields.FindProperty("visualRoot").objectReferenceValue;
                typeof(MMOCreatureAnimator).GetField("restHeight", Instance).SetValue(driver, visual.localPosition.y);
                typeof(MMOCreatureAnimator).GetField("dead", Instance).SetValue(driver, true);
                set.Death.SampleAnimation(animator.gameObject, set.Death.length);
                var standing = copy.GetComponentsInChildren<Collider>();
                typeof(MMOLootableCorpse).GetMethod("SetCorpsePicking", Instance)
                    .Invoke(corpse, new object[] { true, standing });
                Assert.That(standing.All(c => !c.enabled), name);
                var surface = copy.GetComponentsInChildren<MeshCollider>().Single(c => c.enabled);
                var bake = typeof(MMOLootableCorpse).GetMethod("LateUpdate", Instance);
                var next = typeof(MMOLootableCorpse).GetField("nextBake", Instance);
                int minimum = int.MaxValue;
                foreach (var enemy in family)
                {
                    Vector3 origin = enemy.transform.position;
                    origin.y = terrain.SampleHeight(origin) + terrain.transform.position.y;
                    copy.transform.SetPositionAndRotation(origin, enemy.transform.rotation);
                    Physics.SyncTransforms();
                    next.SetValue(corpse, 0f);
                    bake.Invoke(corpse, null);
                    Physics.SyncTransforms();
                    Bounds body = surface.bounds;
                    Assert.That(body.size.magnitude, Is.InRange(.4f, 9f), name);
                    Assert.That(Vector3.Distance(origin, body.center), Is.LessThan(3f), name);
                    Assert.That(copy.transform.position, Is.EqualTo(origin), name);
                    int hits = 0;
                    // Aim through the middle of the fallen model from four camera angles.
                    for (int angle = 0; angle < 360; angle += 90)
                    {
                        Vector3 direction = Quaternion.Euler(0, angle, 0) * new Vector3(0, -.6f, .8f);
                        Vector3 across = Vector3.Cross(Vector3.up, direction).normalized;
                        for (int i = -4; i <= 4; i++)
                        {
                            Ray ray = new(body.center + across * (.1f * i) - direction * 4, direction);
                            if (surface.Raycast(ray, out var hit, 8) && !floor.Raycast(ray, out _, hit.distance))
                                hits++;
                        }
                    }
                    minimum = Mathf.Min(hits, minimum);
                    Assert.That(hits, Is.Positive, $"{name} at {origin} - all clicks missed or hit terrain first");
                }
                TestContext.WriteLine($"{name} x{family.Length} minimum visible hits {minimum}/36");
            }
            finally
            {
                // Runtime cleanup defers destruction. Release test-owned meshes immediately in Edit Mode.
                foreach (var hit in copy.GetComponentsInChildren<MeshCollider>().Where(c => c.name == "Corpse surface"))
                {
                    if (hit.sharedMesh && hit.sharedMesh.name == "Fallen body") Object.DestroyImmediate(hit.sharedMesh);
                    Object.DestroyImmediate(hit.gameObject);
                }
                Object.DestroyImmediate(copy);
            }
        }
    }
}
