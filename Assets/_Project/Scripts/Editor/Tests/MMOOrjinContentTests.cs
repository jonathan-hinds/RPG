using System;
using System.Linq;
using NUnit.Framework;
using RPGClone.Animation;
using RPGClone.Characters;
using RPGClone.EditorTools;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTests
{
    public sealed class MMOOrjinContentTests
    {
        [Test]
        public void SevenExportedClipsBindToTheGenericArpSkeleton()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MMOOrjinAuthoringInstaller.ModelPath);
            var importer = (ModelImporter)AssetImporter.GetAtPath(MMOOrjinAuthoringInstaller.ModelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(MMOOrjinAuthoringInstaller.ModelPath).OfType<Avatar>().Single();
            Assert.That(avatar.isValid && !avatar.isHuman, Is.True);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
            Assert.That(importer.optimizeGameObjects, Is.False);
            Assert.That(importer.clipAnimations.Length, Is.EqualTo(7));
            foreach (string role in new[] { "Idle", "Walk", "Run", "Attack1", "Attack2", "Damage", "Death" })
            {
                var clip = Clip(role); Assert.That(clip, Is.Not.Null, role);
                Assert.That(clip.length, Is.GreaterThan(.2f), role);
                Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime, Is.EqualTo(role is "Idle" or "Walk" or "Run"), role);
                var bindings = AnimationUtility.GetCurveBindings(clip); Assert.That(bindings.Length, Is.GreaterThan(50), role);
                foreach (string path in bindings.Select(b => b.path).Where(p => !string.IsNullOrEmpty(p)).Distinct()) Assert.That(model.transform.Find(path), Is.Not.Null, role + ": " + path);
            }
        }

        [Test]
        public void BothSkinsUseSharedEnemyComponentsAndAnimationSet()
        {
            var green = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(MMOOrjinAuthoringInstaller.VisualPath);
            var sun = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(MMOOrjinAuthoringInstaller.SunVisualPath);
            Assert.That(sun.ModelPrefab, Is.SameAs(green.ModelPrefab)); Assert.That(sun.AnimationSet, Is.SameAs(green.AnimationSet));
            Assert.That(sun.NormalTexture, Is.SameAs(green.NormalTexture)); Assert.That(sun.DiffuseTexture, Is.Not.SameAs(green.DiffuseTexture));
            Assert.That(green.AnimationSet.BaseController, Is.SameAs(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MMOLayeredAnimationInstaller.OrjinControllerPath)));
            Assert.That(green.AnimationSet.ApplyRootMotion, Is.False); Assert.That(green.AnimationSet.AlternateAttacks, Is.True);
            Shader wolfShader = AssetDatabase.LoadAssetAtPath<Material>("Assets/Characters/Wolf/Materials/Wolf_Body.mat").shader;
            foreach (string path in new[] { MMOOrjinAuthoringInstaller.PrefabPath, MMOOrjinAuthoringInstaller.SunPrefabPath })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab.GetComponent<MMOEnemyController>(), Is.Not.Null); Assert.That(prefab.GetComponent<MMOCreatureAnimator>(), Is.Not.Null);
                Assert.That(prefab.GetComponent<MMOLootableCorpse>(), Is.Not.Null); Assert.That(prefab.GetComponent<NavMeshAgent>(), Is.Not.Null);
                Assert.That(prefab.GetComponent<CapsuleCollider>().direction, Is.EqualTo(2)); Assert.That(prefab.GetComponent<NavMeshAgent>().height, Is.EqualTo(1.65f));
                var animator = prefab.GetComponentInChildren<Animator>(true); Assert.That(animator.avatar.isValid, Is.True);
                Assert.That(prefab.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial.shader, Is.SameAs(wolfShader));
            }
        }

        [Test]
        public void AllFourLevelProfilesAndLootUseNormalRuntimeContent()
        {
            int[] levels = { 4, 5, 7, 8 }; int[] hp = { 140, 165, 220, 255 }; int[] xp = { 75, 90, 125, 145 };
            string[] ids = { "Orjin", "Orjin_Level5", "SunscaleOrjin", "SunscaleOrjin_Level8" };
            for (int i = 0; i < ids.Length; i++)
            {
                var definition = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>($"Assets/_Project/Configs/Enemies/{ids[i]}_Aggressive.asset");
                Assert.That(definition.Level, Is.EqualTo(levels[i])); Assert.That(definition.CharacterProfile.MaxHealth, Is.EqualTo(hp[i]));
                Assert.That(definition.ExperienceReward, Is.EqualTo(xp[i])); Assert.That(definition.CharacterProfile.BaseStats.MeleeAttackSpeed, Is.EqualTo(2.3f));
                Assert.That(definition.AutoAttackAbility, Is.SameAs(AssetDatabase.LoadAssetAtPath<RPGClone.Abilities.MMOAbilityDefinition>("Assets/_Project/Configs/Abilities/Auto_Attack.asset")));
                Assert.That(definition.LootTable.Entries.Count, Is.GreaterThan(0));
            }
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            Assert.That(catalog.FindById("orjin_scale"), Is.Not.Null); Assert.That(catalog.FindById("sunscale_orjin_scale"), Is.Not.Null);
            var runtimeContent = Resources.Load<RPGClone.Multiplayer.MMORealmContent>("RPGClone/Realm/Content");
            Assert.That(runtimeContent.FindItem("orjin_scale"), Is.SameAs(catalog.FindById("orjin_scale")));
            Assert.That(runtimeContent.FindItem("sunscale_orjin_scale"), Is.SameAs(catalog.FindById("sunscale_orjin_scale")));
            foreach (var row in new[] { (MMOOrjinAuthoringInstaller.Folder + "/Prefabs/Orjin_Level5Enemy.prefab", 5), (MMOOrjinAuthoringInstaller.SunFolder + "/Prefabs/SunscaleOrjin_Level8Enemy.prefab", 8) })
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(row.Item1).GetComponent<MMOCharacterIdentity>().Level, Is.EqualTo(row.Item2));
        }

        [Test]
        public void AttacksRemainDistinctAndTheImportedSkinStaysGrounded()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MMOOrjinAuthoringInstaller.PrefabPath);
            var root = Object.Instantiate(prefab);
            try
            {
                var visual = root.GetComponentInChildren<Animator>(true).gameObject;
                var head = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "head.x");
                Clip("Attack1").SampleAnimation(visual, .66f); Quaternion q = head.rotation;
                Clip("Attack2").SampleAnimation(visual, .83f); Assert.That(Quaternion.Angle(q, head.rotation), Is.GreaterThan(20));
                foreach (string role in new[] { "Idle", "Walk", "Run", "Attack1", "Attack2", "Damage", "Death" })
                {
                    var clip = Clip(role);
                    for (int i = 0; i <= 12; i++)
                    {
                        clip.SampleAnimation(visual, clip.length * i / 12);
                        Assert.That(MMOOrjinAuthoringInstaller.MeshFloor(root), Is.GreaterThan(-.04f), role + " floor sample " + i);
                    }
                }
                Clip("Idle").SampleAnimation(visual, 0); Assert.That(Mathf.Abs(MMOOrjinAuthoringInstaller.MeshFloor(root)), Is.LessThan(.04f));
                var hips = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "root.x");
                Assert.That(head.position.z, Is.GreaterThan(hips.position.z + .2f), "Model must face the same +Z direction as the shared enemy root.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void HighlandsWildlifeSharesOpenGroundAndKeepsOrjinsAwayFromSpawn()
        {
            Scene scene = SceneManager.GetSceneByPath(MMOOrjinAuthoringInstaller.WorldPath); bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(MMOOrjinAuthoringInstaller.WorldPath, OpenSceneMode.Additive);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
                var orjins = all.Where(e => e.Definition != null && (e.Definition.name.StartsWith("Orjin_") || e.Definition.name.StartsWith("SunscaleOrjin_"))).ToArray();
                Assert.That(all.Select(e => e.SpawnId).Distinct().Count(), Is.EqualTo(all.Length));
                CollectionAssert.AreEquivalent(new[] { 4, 5, 7, 8 }, orjins.Select(e => e.Definition.Level).Distinct());
                var spawn = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<WorldRegionMarker>(true)).Single(m => m.MarkerType == WorldRegionMarkerType.PlayerSpawn);
                var wolves = all.Where(e => e.Definition.name.StartsWith("Wolf_")).ToArray();
                var boars = all.Where(e => e.Definition.name.StartsWith("Boar_")).ToArray();
                var mixed = 0;
                foreach (var enemy in orjins)
                {
                    var position = enemy.transform.position;
                    Assert.That(enemy.transform.root.name, Is.EqualTo("06 Territories"));
                    Assert.That(Guid.TryParseExact(enemy.SpawnId, "N", out _), Is.True, enemy.name);
                    Assert.That(enemy.GetComponent<MMOCharacterIdentity>().Level, Is.EqualTo(enemy.Definition.Level), enemy.name);
                    var distance = Vector3.ProjectOnPlane(position - spawn.transform.position, Vector3.up).magnitude;
                    Assert.That(distance, Is.GreaterThan(enemy.Definition.Level >= 7 ? 650f : 100f), enemy.name);
                    Assert.That(NavMesh.SamplePosition(position, out _, 1, NavMesh.AllAreas), Is.True, enemy.name);
                    bool Nearby(MMOEnemyController other) => (other.transform.position - position).sqrMagnitude <= 80f * 80f;
                    if (wolves.Any(Nearby) && boars.Any(Nearby)) mixed++;
                }
                Assert.That(mixed, Is.GreaterThan(orjins.Length / 5), "Expected shared ranges with boars and wolves.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        private static AnimationClip Clip(string role) => AssetDatabase.LoadAssetAtPath<AnimationClip>(MMOOrjinAuthoringInstaller.ClipFolder + "/Orjin_" + role + ".anim");
    }
}
