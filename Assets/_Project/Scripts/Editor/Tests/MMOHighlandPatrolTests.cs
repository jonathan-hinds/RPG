using System.Collections.Generic;
using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTests
{
    public class MMOHighlandPatrolTests
    {
        [Test]
        public void ClockSurvivesSpeakerChangeJoinAndResume()
        {
            var state = new MMOPatrolSchedule { id = 8 };
            const double start = 1234567.5;
            state.Face("first", Vector3.left, start);
            state.Face("second", Vector3.right, start + 10);
            var joined = JsonUtility.FromJson<MMOPatrolSchedule>(JsonUtility.ToJson(state));
            Assert.AreEqual("second", joined.speaker);
            Assert.AreEqual(Vector3.right, joined.speakerPosition);
            Assert.AreEqual(start, joined.Elapsed(start + 40));
            joined.Resume(start + 41);
            joined.Resume(start + 42);
            Assert.AreEqual(start + 2, joined.Elapsed(start + 43));
            joined.Face("first", Vector3.left, start + 44);
            Assert.AreEqual(start + 3, joined.Elapsed(start + 75));
        }

        [Test]
        public void RouteStopsFacesAndLoops()
        {
            MMOPatrolRoute route = new(1.4f, new(0, 0, 30, 0, -1), new(14, 0));
            Assert.AreEqual(Vector2.zero, route.Sample(18, out var facing));
            Assert.AreEqual(Vector2.down, facing);
            Assert.AreEqual(Vector2.zero, route.Sample(29.9, out facing));
            Assert.AreEqual(Vector2.right, facing.normalized);
            Assert.Less(Vector2.Distance(new Vector2(7, 0), route.Sample(35, out _)), .0001f);
            Assert.Less(Vector2.Distance(new Vector2(7, 0), route.Sample(45, out _)), .0001f);
            Assert.Less(route.Sample(1000000, out _).magnitude, .01f);
        }

        [Test]
        public void WalkerPreviewPreservesImportedBodyMaterials()
        {
            const string path = "Assets/Resources/RPGClone/HighlandWalker.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<MMONpcVisualAuthoring>().ApplySelections();
                var body = root.transform.Find("Character Visual").GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.AreEqual(5, body.Length);
                foreach (var part in body)
                {
                    var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(part);
                    Assert.IsNotNull(source, part.name);
                    Assert.AreEqual(part.sharedMesh.subMeshCount, part.sharedMaterials.Length, part.name);
                    CollectionAssert.AreEqual(source.sharedMaterials, part.sharedMaterials, part.name);
                    foreach (Material material in part.sharedMaterials)
                    {
                        Assert.IsTrue(material && EditorUtility.IsPersistent(material), part.name);
                        Assert.IsTrue(material.shader && material.shader.isSupported, part.name);
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void BuildContentHasNonCombatWalkersAndOutfits()
        {
            var prefab = Resources.Load<GameObject>("RPGClone/HighlandWalker");
            Assert.IsTrue(prefab.GetComponent<CapsuleCollider>().isTrigger);
            Assert.IsNull(prefab.GetComponentInChildren<MMOCombatant>(true));
            Assert.IsNotNull(prefab.GetComponent<MMONpcVisualAuthoring>().AppearanceCatalog);
            var animator = new SerializedObject(prefab.GetComponent<MMOPlayerLocomotionAnimator>());
            var clips = (MMOPlayerLocomotionAnimationSet)animator.FindProperty("animationSet").objectReferenceValue;
            Assert.IsNotNull(clips.NpcWalk);
            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var ids = new HashSet<byte>();
            foreach (var walker in MMOHighlandPatrols.Create())
            {
                Assert.IsTrue(ids.Add(walker.Id) && walker.Id != 0);
                // The base rig has no clothing textures. Every slot needs its own textured mesh.
                CheckArmor(walker.Chest, MMOEquipmentSlotType.Chest);
                CheckArmor(walker.Hands, MMOEquipmentSlotType.Hands);
                CheckArmor(walker.Legs, MMOEquipmentSlotType.Legs);
                CheckArmor(walker.Feet, MMOEquipmentSlotType.Feet);
                Assert.AreEqual(walker.Route.Sample(0, out _), walker.Route.Sample(walker.Route.Duration, out _));

                void CheckArmor(string id, MMOEquipmentSlotType slot)
                {
                    var visual = content.FindItem(id)?.EquipmentVisual;
                    Assert.IsNotNull(visual, $"{walker.Name} {slot}");
                    Assert.AreEqual(slot, visual.EquipmentSlot, id);
                    Assert.IsNotNull(visual.ModelPrefab, id);
                    Assert.IsNotNull(visual.DiffuseTexture, id);
                    Assert.IsTrue(visual.HideBaseBodyPart, id);
                }
            }
            Assert.AreEqual(15, ids.Count);
        }

        [MenuItem("Tools/RPG Clone/NPCs/Check Highland patrols")]
        public static void CheckRoutes()
        {
            var scene = SceneManager.GetActiveScene();
            Assert.AreEqual("Experimental_ClassicInspiredWorld", scene.name);
            Physics.SyncTransforms();
            var terrain = Terrain.activeTerrain;
            var hits = new Collider[32];
            int samples = 0;
            HashSet<string> blocked = new();
            foreach (var walker in MMOHighlandPatrols.Create())
            {
                Vector2 previous = Vector2.zero;
                for (double t = 0; t < walker.Route.Duration; t += .2)
                {
                    var point = walker.Route.Sample(t, out _);
                    if (point == previous) continue;
                    previous = point;
                    Vector3 p = new(point.x, 0, point.y);
                    p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
                    samples++;
                    int count = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * .55f, p + Vector3.up * 1.62f,
                        .37f, hits, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < count; i++)
                    {
                        if (hits[i] is TerrainCollider || hits[i].GetComponentInParent<Enemies.MMOEnemyController>()) continue;
                        string key = walker.Name + " / " + hits[i].name;
                        if (blocked.Add(key)) Debug.LogWarning($"Patrol obstruction {key} near {p}");
                    }
                }
            }
            Debug.Log($"Highland patrol checks: {scene.rootCount} roots, {samples} samples, {blocked.Count} obstructions.");
            var tests = new MMOHighlandPatrolTests();
            tests.ClockSurvivesSpeakerChangeJoinAndResume();
            tests.RouteStopsFacesAndLoops();
            tests.BuildContentHasNonCombatWalkersAndOutfits();
            tests.WalkerPreviewPreservesImportedBodyMaterials();
            Assert.IsEmpty(blocked);
            Debug.Log("Highland patrol checks: 4 tests passed and all routes clear.");
        }
    }
}
