using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Animation;
using RPGClone.Characters;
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

        [TestCase("Outrunner")]
        [TestCase("Roadman")]
        [TestCase("Mystic")]
        public void CinderhookFallsAndCanBePickedBeyondTheStandingCapsule(string role)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Characters/Cinderhook/Cinderhook_{role}.prefab");
            var copy = Object.Instantiate(prefab, new Vector3(0, 500, 0), Quaternion.identity);
            var floor = new GameObject("Test ground").AddComponent<BoxCollider>();
            floor.size = new Vector3(8f, 1f, 8f);
            floor.transform.position = copy.transform.position - Vector3.up * .5f;
            try
            {
                MMOCharacterCollisionPolicy.ApplyTo(copy);
                var bandit = copy.GetComponent<MMOHumanBandit>();
                var corpse = copy.GetComponent<MMOLootableCorpse>() ?? copy.AddComponent<MMOLootableCorpse>();
                var animator = copy.transform.Find("Character Visual").GetComponent<Animator>();
                animator.Rebind();
                animator.Update(0f);
                typeof(MMOHumanBandit).GetMethod("OnEnable", Instance).Invoke(bandit, null);
                var dead = typeof(MMOHumanBandit).GetMethod("SetDead", Instance);
                dead.Invoke(bandit, new object[]{ true, false });
                var standing = copy.GetComponentsInChildren<Collider>();
                var capsule = copy.GetComponent<CapsuleCollider>();
                var spark = new GameObject("Test glints").AddComponent<ParticleSystem>();
                spark.transform.SetParent(copy.transform, false);
                typeof(MMOLootableCorpse).GetField("sparkle", Instance).SetValue(corpse, spark);
                typeof(MMOLootableCorpse).GetMethod("SetCorpsePicking", Instance)
                    .Invoke(corpse, new object[] { true, standing });
                Assert.IsFalse(capsule.enabled);
                void Bake()
                {
                    Physics.SyncTransforms();
                    typeof(MMOLootableCorpse).GetField("nextBake", Instance).SetValue(corpse, 0f);
                    typeof(MMOLootableCorpse).GetMethod("LateUpdate", Instance).Invoke(corpse, null);
                    Physics.SyncTransforms();
                }
                var falling = copy.transform.Find("Falling body").GetComponent<CapsuleCollider>();
                var start = animator.transform.localPosition;
                for(int i=0;i<151;i++)
                {
                    animator.Update(.02f);
                    if (i % 10 != 0) continue;
                    Bake();
                    Assert.IsTrue(falling.enabled);
                    Assert.AreEqual(start, animator.transform.localPosition);
                    Assert.IsFalse(copy.GetComponentsInChildren<MeshCollider>().Any(c => c.name == "Corpse surface"));
                    Assert.Less(Vector3.Distance(falling.bounds.center, spark.transform.position), .25f);
                }
                Bake();
                Assert.IsFalse(float.IsInfinity((float)typeof(MMOLootableCorpse).GetField("nextBake", Instance).GetValue(corpse)));
                for(int i=0;i<20;i++) animator.Update(.02f);
                Bake();
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.CinderhookDeath"));
                Assert.IsTrue(float.IsInfinity((float)typeof(MMOLootableCorpse).GetField("nextBake", Instance).GetValue(corpse)));
                Assert.IsFalse(falling.enabled);
                var hits = copy.GetComponentsInChildren<MeshCollider>().Where(c => c.enabled && c.name == "Corpse surface").ToArray();
                Assert.Greater(hits.Length, 1);
                var body = hits[0].bounds;
                foreach (var hit in hits) body.Encapsulate(hit.bounds);
                Assert.That(body.size.z, Is.InRange(1.45f, 2.6f), body.ToString());
                Assert.Less(body.size.y,.85f, body.ToString());
                string placement = $"{role} body {body}, sparkle {spark.transform.position}, rig {animator.transform.position}";
                Assert.That(Vector3.Distance(spark.transform.position, body.center), Is.LessThan(.22f), placement);
                Assert.That(body.min.y - copy.transform.position.y, Is.InRange(-.05f, .15f), placement);
                var head = animator.transform.Find("root/root.x/spine_01.x/spine_02.x/neck.x/head.x");
                Assert.Greater(Vector3.Distance(copy.transform.position, head.position), capsule.radius+.3f);
                Assert.IsTrue(hits.Any(c => c.Raycast(new Ray(head.position+Vector3.up,Vector3.down),out _,2f)),body.ToString());
                Assert.IsFalse(hits.Any(c => c.Raycast(new Ray(copy.transform.position+Vector3.up+Vector3.left*2,Vector3.right),out _,4f)));
                dead.Invoke(bandit, new object[]{ false, false });
                animator.Update(.02f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"));
                // The first snapshot of an already dead enemy should skip the fall.
                dead.Invoke(bandit, new object[] { true, true });
                animator.Update(0f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.CinderhookDeath"));
                Assert.GreaterOrEqual(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                typeof(MMOHumanBandit).GetMethod("OnDisable", Instance).Invoke(bandit, null);
            }
            finally
            {
                Object.DestroyImmediate(floor.gameObject);
                foreach (var hit in copy.GetComponentsInChildren<MeshCollider>().Where(c => c.name == "Corpse surface"))
                {
                    if (hit.sharedMesh) Object.DestroyImmediate(hit.sharedMesh);
                    Object.DestroyImmediate(hit.gameObject);
                }
                Object.DestroyImmediate(copy);
            }
        }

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
