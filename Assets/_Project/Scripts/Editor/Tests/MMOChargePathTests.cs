using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RPGClone.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using UnityEngine;
using UnityEngine.AI;

namespace RPGClone.EditorTests
{
    public sealed class MMOChargePathTests
    {
        private readonly Vector3 origin = new(513.275f, 600, 812.562f);
        private GameObject root;
        private CharacterController body;
        private NavMeshData mesh;
        private NavMeshDataInstance instance;
        private MMOChargePath route;
        private Vector3 target;

        private BoxCollider Box(Vector3 position, Vector3 size)
        {
            var obj = new GameObject("Charge geometry");
            obj.transform.SetParent(root.transform);
            obj.transform.position = position;
            var box = obj.AddComponent<BoxCollider>();
            box.size = size;
            Physics.SyncTransforms();
            return box;
        }

        private void Prepare(float height = 0, float slope = 0)
        {
            root = new GameObject("Charge fixture");
            Quaternion tilt = Quaternion.Euler(0, 0, slope);
            Vector3 center = origin + tilt * new Vector3(9, -.5f, 0);
            var floor = Box(center, new Vector3(36, 1, 12));
            floor.transform.rotation = tilt;
            var sources = new List<NavMeshBuildSource> {
                new() { shape = NavMeshBuildSourceShape.Box, size = floor.size,
                    transform = floor.transform.localToWorldMatrix }
            };
            mesh = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources,
                new Bounds(center, new Vector3(42, 28, 18)), Vector3.zero, Quaternion.identity);
            instance = NavMesh.AddNavMeshData(mesh);
            Assert.True(instance.valid);

            PlaceCharger(origin + Vector3.up * height);
            target = origin + tilt * new Vector3(17.731f, 0, .719f);
        }

        private void PlaceCharger(Vector3 position)
        {
            var actor = new GameObject("Charger");
            actor.transform.SetParent(root.transform);
            actor.transform.position = position;
            body = actor.AddComponent<CharacterController>();
            body.center = Vector3.up;
            body.radius = .36f;
            body.stepOffset = .42f;
            body.minMoveDistance = .001f;
            body.slopeLimit = 50;
            actor.layer = LayerMask.NameToLayer(MMOCharacterCollisionPolicy.CharacterLayerName);
            Physics.SyncTransforms();
            route = new MMOChargePath(body, 2.5f, 25);
        }

        [TearDown]
        public void TearDown()
        {
            if (instance.valid) instance.Remove();
            if (mesh) Object.DestroyImmediate(mesh);
            if (root) Object.DestroyImmediate(root);
        }

        [TestCase(0, 0, 30)]
        [TestCase(1.55f, 0, 60)]
        [TestCase(.97f, 0, 144)]
        [TestCase(1.55f, 18, 30)]
        [TestCase(0, -22, 60)]
        public void StationaryTargetNeedsNoAggroOrMovement(float jump, float slope, int fps)
        {
            Prepare(jump, slope);
            Assert.True(route.TryPlan(target));
            var result = MMOChargePath.Result.Moving;
            for (int i = 0; i < fps * 1.3f && result == MMOChargePath.Result.Moving; i++)
                result = route.Advance(target, 18, 1f / fps);
            Assert.AreEqual(MMOChargePath.Result.Arrived, result, body.transform.position.ToString("F4"));
            Assert.That(Vector3.Distance(body.transform.position, target), Is.InRange(2.2f, 2.561f));
        }

        [Test]
        public void TinyResidualAtStopIsContact()
        {
            Prepare();
            target = origin + Vector3.right * 2.5005f;
            Assert.True(route.TryPlan(target));
            Assert.AreEqual(MMOChargePath.Result.Arrived, route.Advance(target, 18, .05f));
        }

        [Test]
        public void MovingTargetLeavesOriginalRoute()
        {
            Prepare();
            Assert.True(route.TryPlan(target));
            for (int i = 0; i < 30; i++)
            {
                target += new Vector3(-.18f, 0, .08f);
                var result = route.Advance(target, 18, .05f);
                if (result == MMOChargePath.Result.Arrived) return;
                Assert.AreEqual(MMOChargePath.Result.Moving, result);
            }
            Assert.Fail("Charge never arrived.");
        }

        [TestCase(4f)]
        [TestCase(.8f)]
        public void UnbakedWallOrLowBarrierRejectsBeforeMoving(float height)
        {
            Prepare();
            Box(origin + new Vector3(6, height / 2, 0), new Vector3(.2f, height, 3));
            Assert.False(route.TryPlan(target));
            Assert.AreEqual(origin, body.transform.position);
        }

        [Test]
        public void NewObstacleStopsTravelShortOfImpact()
        {
            Prepare();
            Assert.True(route.TryPlan(target));
            Box(origin + new Vector3(4, 1, 0), new Vector3(.5f, 2, 3));
            var result = MMOChargePath.Result.Moving;
            for (int i = 0; i < 9 && result == MMOChargePath.Result.Moving; i++)
                result = route.Advance(target, 18, .05f);
            Assert.AreEqual(MMOChargePath.Result.Blocked, result);
            Assert.Less(body.transform.position.x, origin.x + 4);
        }

        [Test]
        public void CollisionThatProbesMissCannotHoldTheMotor()
        {
            Prepare();
            Assert.True(route.TryPlan(target));
            var wall = Box(origin + new Vector3(3, 1, 0), new Vector3(.5f, 2, 3));
            wall.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            Physics.SyncTransforms();
            var result = MMOChargePath.Result.Moving;
            for (int i = 0; i < 12 && result == MMOChargePath.Result.Moving; i++)
                result = route.Advance(target, 18, 1f / 30);
            Assert.AreEqual(MMOChargePath.Result.Blocked, result);
            Assert.Less(body.transform.position.x, origin.x + 3);
        }

        [TestCase(MMOEnemyDisposition.Docile)]
        [TestCase(MMOEnemyDisposition.Aggressive)]
        public void JumpIntoChargeOnHighlandsTerrain(MMOEnemyDisposition disposition)
        {
            const string path = "Assets/Experimental_ClassicInspiredWorld/Experimental_ClassicInspiredWorld.unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            var layers = new Dictionary<GameObject, int>();
            try
            {
                // EditMode skips MMOCharacterIdentity.Awake. Use the same collision layers as the realm.
                foreach (var character in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOCharacterIdentity>(true)))
                foreach (var collider in character.GetComponentsInChildren<Collider>(true))
                {
                    if (collider.isTrigger) continue;
                    layers.TryAdd(collider.gameObject, collider.gameObject.layer);
                    collider.gameObject.layer = LayerMask.NameToLayer(MMOCharacterCollisionPolicy.CharacterLayerName);
                }
                root = new GameObject("Highlands Charge test");
                var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(
                    "Assets/Experimental_ClassicInspiredWorld/Highland navigation.asset");
                instance = NavMesh.AddNavMeshData(data);
                var enemies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true))
                    .Where(e => e.Definition && e.Definition.Disposition == disposition).Take(24);
                PlaceCharger(origin);
                int sampled = 0, visible = 0, accepted = 0, landed = 0;
                foreach (var enemy in enemies)
                {
                    var end = enemy.transform.position;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 start = end + Quaternion.Euler(0, i * 90, 0) * Vector3.right * 15;
                        if (!NavMesh.SamplePosition(start, out var hit, 6, NavMesh.AllAreas)) continue;
                        body.transform.position = hit.position + Vector3.up * 1.55f;
                        Physics.SyncTransforms();
                        sampled++;
                        if (MMOChargePath.Visible(body.transform.position, end)) visible++;
                        if (!route.TryPlan(end)) continue;
                        accepted++;
                        var result = MMOChargePath.Result.Moving;
                        for (int frame = 0; frame < 60 && result == MMOChargePath.Result.Moving; frame++)
                            result = route.Advance(end, 18, 1f / 30);
                        Assert.AreNotEqual(MMOChargePath.Result.Moving, result, enemy.name);
                        if (result == MMOChargePath.Result.Arrived) landed++;
                    }
                }
                Debug.Log($"{disposition} terrain routes reached {landed} of {accepted} accepted destinations ({visible} visible, {sampled} sampled).");
                Assert.Greater(accepted, 10);
                Assert.AreEqual(accepted, landed);
            }
            finally
            {
                foreach (var pair in layers) pair.Key.layer = pair.Value;
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void CancelDoesNotPlayAHitOrRequireALiveTarget()
        {
            root = new GameObject("Charge observer");
            var system = root.AddComponent<MMOAbilitySystem>();
            var ability = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("warrior_charge");
            int impacts = 0, cancelled = 0;
            system.ChargeCompleted += (_, _, _) => impacts++;
            system.ChargeImpactStarted += (_, _, _, _) => impacts++;
            system.ChargeCancelled += (_, _) => cancelled++;
            system.PlayReplicatedChargeCancelled(ability);
            Assert.AreEqual(1, cancelled);
            Assert.Zero(impacts);
        }

        [Test]
        public void ClientCannotDeclareItsOwnImpact()
        {
            root = new GameObject("Charge request");
            var system = root.AddComponent<MMOAbilitySystem>();
            system.Identity.Configure("Tank", 10, null, Color.white, MMOEntityFaction.Player, true, null, 250, 0);
            system.LearnAbility(Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("warrior_charge"));
            var request = CombatActionRequest.Create("session", "caster", "caster", "target", "",
                "warrior_charge", Vector3.zero, false, CombatActionRequestKind.ChargeImpact);
            Assert.False(system.TryResolveAuthorityRequest(request, null, out var reason));
            StringAssert.Contains("realm ability command", reason);
        }
    }
}
