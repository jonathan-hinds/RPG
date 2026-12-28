using System;
using System.Linq;
using NUnit.Framework;
using RPGClone.Animation;
using RPGClone.Characters;
using RPGClone.EditorTools;
using RPGClone.Enemies;
using RPGClone.Loot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTests
{
    public sealed class MMOBoarContentTests
    {
        [Test]
        public void SevenClipsBindToTheGenericArpSkeletonWithCorrectLoopFlags()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MMOBoarAuthoringInstaller.ModelPath);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(MMOBoarAuthoringInstaller.ModelPath).OfType<Avatar>().Single();
            Assert.That(avatar.isValid && !avatar.isHuman, Is.True);
            var importer = (ModelImporter)AssetImporter.GetAtPath(MMOBoarAuthoringInstaller.ModelPath);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Generic));
            Assert.That(importer.avatarSetup, Is.EqualTo(ModelImporterAvatarSetup.CreateFromThisModel));
            Assert.That(importer.optimizeGameObjects, Is.False);
            Assert.That(importer.clipAnimations.Length, Is.EqualTo(7));
            string[] roles = {"Idle", "Walk", "Run", "Attack1", "Attack2", "Damage", "Death"};
            foreach (string role in roles)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{MMOBoarAuthoringInstaller.ClipFolder}/Boar_{role}.anim");
                Assert.That(clip, Is.Not.Null, role);
                Assert.That(clip.length, Is.GreaterThan(.1f), role);
                Assert.That(AnimationUtility.GetAnimationClipSettings(clip).loopTime, Is.EqualTo(role is "Idle" or "Walk" or "Run"), role);
                var bindings = AnimationUtility.GetCurveBindings(clip);
                Assert.That(bindings.Length, Is.GreaterThan(50), role);
                foreach (string path in bindings.Select(b => b.path).Where(p => !string.IsNullOrEmpty(p)).Distinct())
                    Assert.That(model.transform.Find(path), Is.Not.Null, role + ": " + path);
            }
        }

        [Test]
        public void PrefabUsesSharedEnemyAndQuadrupedAuthoring()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MMOBoarAuthoringInstaller.PrefabPath);
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(MMOBoarAuthoringInstaller.VisualPath);
            Assert.That(prefab.GetComponent<MMOEnemyController>().Definition, Is.EqualTo(visual.DefaultEnemyDefinition));
            Assert.That(prefab.GetComponent<MMOCreatureAnimator>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<MMOLootableCorpse>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<NavMeshAgent>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<CapsuleCollider>().direction, Is.EqualTo(2));
            Assert.That(prefab.GetComponent<CapsuleCollider>().height, Is.EqualTo(visual.ColliderLength));
            var animator = prefab.GetComponentInChildren<Animator>(true);
            Assert.That(animator.avatar, Is.Not.Null);
            Assert.That(animator.avatar.isValid && !animator.avatar.isHuman, Is.True);
            Assert.That(visual.AnimationSet.ApplyRootMotion, Is.False);
            Assert.That(visual.AnimationSet.BaseController, Is.EqualTo(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MMOLayeredAnimationInstaller.BoarControllerPath)));
            Assert.That(visual.DefaultEnemyDefinition.CharacterProfile.DisplayName, Is.EqualTo("Thistle Boar"));
            Assert.That(visual.DefaultEnemyDefinition.AutoAttackAbility, Is.EqualTo(AssetDatabase.LoadAssetAtPath<RPGClone.Abilities.MMOAbilityDefinition>("Assets/_Project/Configs/Abilities/Auto_Attack.asset")));
            Assert.That(visual.DefaultEnemyDefinition.LootTable.Entries.Count, Is.GreaterThan(0));
        }

        [Test]
        public void AuthoredAttacksProduceDifferentPosesAfterExport()
        {
            var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MMOBoarAuthoringInstaller.ModelPath));
            try
            {
                var head = model.GetComponentsInChildren<Transform>().Single(t => t.name == "head.x");
                var first = AssetDatabase.LoadAssetAtPath<AnimationClip>(MMOBoarAuthoringInstaller.ClipFolder + "/Boar_Attack1.anim");
                var second = AssetDatabase.LoadAssetAtPath<AnimationClip>(MMOBoarAuthoringInstaller.ClipFolder + "/Boar_Attack2.anim");
                first.SampleAnimation(model, .55f); Quaternion a = head.rotation;
                second.SampleAnimation(model, .70f); Quaternion b = head.rotation;
                Assert.That(Quaternion.Angle(a,b), Is.GreaterThan(20f));
            }
            finally { Object.DestroyImmediate(model); }
        }

        [Test]
        public void WorldBoarPlacementsUseTheSharedEnemyPrefab()
        {
            const string path = "Assets/Scenes/OrcishStarterValley.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedForTest = !scene.IsValid() || !scene.isLoaded;
            if (openedForTest) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var enemies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
                var definition = AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(MMOBoarAuthoringInstaller.EnemyPath);
                var boars = enemies.Where(e => e.Definition == definition).ToArray();
                Assert.That(boars.Length, Is.GreaterThanOrEqualTo(1));
                foreach (var boar in boars)
                {
                    Assert.That(boar.name, Does.StartWith("Boar"));
                    Assert.That(boar.transform.parent.name, Is.EqualTo("Placeholder Creature Spawns"));
                    Assert.That(Guid.TryParseExact(boar.SpawnId,"N",out _), Is.True);
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(boar.gameObject), Is.EqualTo(MMOBoarAuthoringInstaller.PrefabPath));
                }
            }
            finally { if (openedForTest) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
