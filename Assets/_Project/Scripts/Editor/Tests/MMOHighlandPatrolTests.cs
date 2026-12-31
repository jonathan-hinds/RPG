using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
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
        public void WalkerTriggerIsSelectableThroughUnrelatedTriggerButNotWall()
        {
            var walker = Object.Instantiate(Resources.Load<GameObject>("RPGClone/HighlandWalker"), Vector3.up * 500, Quaternion.identity);
            var wall = new GameObject("Occluder");
            try
            {
                var ray = new Ray(walker.transform.position + Vector3.up - Vector3.forward * 4, Vector3.forward);
                wall.transform.position = ray.GetPoint(2);
                var box = wall.AddComponent<BoxCollider>();
                box.isTrigger = true;
                Physics.SyncTransforms();
                Assert.IsTrue(Targeting.MMOTargetSelectionController.RaycastUnit(ray, out var hit, 10, ~0));
                Assert.AreEqual(walker, hit.collider.gameObject);
                Assert.IsTrue(walker.GetComponent<MMOCharacterIdentity>().Selectable);
                box.isTrigger = false;
                Physics.SyncTransforms();
                Assert.IsTrue(Targeting.MMOTargetSelectionController.RaycastUnit(ray, out hit, 10, ~0));
                Assert.AreEqual(box, hit.collider);
            }
            finally { Object.DestroyImmediate(walker); Object.DestroyImmediate(wall); }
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
        public void TradeBootsAndCapsulesMeetTerrainOrShopFloorThroughoutIdle()
        {
            var scene = SceneManager.GetSceneByPath(MMORealmConfiguration.WorldScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(MMORealmConfiguration.WorldScenePath, OpenSceneMode.Additive);
            var mesh = new Mesh();
            try
            {
                var roots = scene.GetRootGameObjects();
                var terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>()).First();
                var vendors = roots.SelectMany(r => r.GetComponentsInChildren<Vendors.MMOVendorNpc>(true)).ToArray();
                int count = 0;
                foreach (var vendor in vendors)
                {
                    var site = MMOPatrolWorld.VendorSite(vendor.VendorId);
                    if (site == default) continue;
                    Assert.That(Vector3.Distance(vendor.transform.position, MMOPatrolWorld.TradePosition(terrain, site)),
                        Is.LessThan(.01f), vendor.name + " scene and live positions differ");
                    Check(vendor.gameObject, site);
                    count++;
                }
                Assert.AreEqual(4, count);
                var walker = Resources.Load<GameObject>("RPGClone/HighlandWalker");
                Check(walker, MMOPatrolWorld.OathfireSkinnerLocation, "duskhide_treads");
                Check(walker, MMOPatrolWorld.OathfireCookLocation, "reedbank_treads");
                Check(walker, MMOPatrolWorld.OathfireEnchanterLocation, "reedbank_treads");
                Check(walker, MMOPatrolWorld.OathfireHerbalistLocation, "reedbank_treads");
                Check(walker, MMOPatrolWorld.OathfireAlchemistLocation, "reedbank_treads");
                Check(walker, MMOPatrolWorld.OathfireTailorLocation, "hearthstep_shoes");
                Check(walker, MMOPatrolWorld.OathfireLeatherworkerLocation, "cloudstep_boots");
                Check(walker, MMOPatrolWorld.VendorSite("oathfire_weapon_merchant"), "duskhide_treads");

                void Check(GameObject source, Vector3 site, string boots = null)
                {
                    var actor = Object.Instantiate(source);
                    try
                    {
                        if (boots != null)
                        {
                            var visual = actor.GetComponent<MMONpcVisualAuthoring>();
                            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
                            visual.Configure(visual.AppearanceCatalog, "hair_1", "hair_black", "face_1",
                                null, null, null, content.FindItem(boots).EquipmentVisual);
                        }
                        // Move from the authored height without synchronizing physics in between.
                        Physics.SyncTransforms();
                        MMOPatrolWorld.PlaceTradeNpc(actor.transform, terrain, site);
                        MMOPatrolWorld.PlaceTradeNpc(actor.transform, terrain, site);
                        Physics.SyncTransforms();
                        float floor = terrain.SampleHeight(site) + terrain.transform.position.y;
                        if (site.y != 0)
                        {
                            var surface = Physics.RaycastAll(site + Vector3.up * .35f, Vector3.down, .6f, ~0,
                                    QueryTriggerInteraction.Ignore)
                                .Where(h => h.normal.y > .95f && !h.collider.GetComponentInParent<Vendors.MMOVendorNpc>())
                                .OrderBy(h => h.distance).First();
                            floor = surface.point.y;
                        }
                        Assert.AreEqual(floor, actor.GetComponent<Collider>().bounds.min.y, .001f, source.name);
                        var model = actor.GetComponentInChildren<Animator>(true).gameObject;
                        var animator = new SerializedObject(actor.GetComponent<MMOPlayerLocomotionAnimator>());
                        var idle = ((MMOPlayerLocomotionAnimationSet)animator.FindProperty("animationSet").objectReferenceValue).Idle;
                        var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled && s.sharedMesh).ToArray();
                        float lowest = float.MaxValue, highest = float.MinValue;
                        var vertices = new List<Vector3>();
                        for (int i = 0; i < 16; i++)
                        {
                            idle.SampleAnimation(model, idle.length * i / 16);
                            float gap = float.MaxValue;
                            foreach (var skin in skins)
                            {
                                skin.BakeMesh(mesh);
                                mesh.GetVertices(vertices);
                                var matrix = skin.localToWorldMatrix;
                                foreach (var vertex in vertices)
                                {
                                    Vector3 p = matrix.MultiplyPoint3x4(vertex);
                                    if (p.y > floor + .2f) continue;
                                    float support = site.y == 0 ? terrain.SampleHeight(p) + terrain.transform.position.y : floor;
                                    gap = Mathf.Min(gap, p.y - support);
                                }
                            }
                            lowest = Mathf.Min(lowest, gap);
                            highest = Mathf.Max(highest, gap);
                        }
                        Debug.Log($"Trade court soles {source.name} {site} clearance {lowest:F4} to {highest:F4} m");
                        Assert.GreaterOrEqual(lowest, -.001f, source.name);
                        Assert.Less(highest, .012f, source.name);
                    }
                    finally { Object.DestroyImmediate(actor); }
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                if (opened) EditorSceneManager.CloseScene(scene, true);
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
            Assert.AreEqual(37, ids.Count);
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
