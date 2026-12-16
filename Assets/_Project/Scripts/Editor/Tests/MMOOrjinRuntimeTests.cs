using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.EditorTools;
using RPGClone.Enemies;
using RPGClone.Multiplayer;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTests
{
    public sealed class MMOOrjinRuntimeTests
    {
        [UnityTest]
        public IEnumerator ReplicatedEnemyPresentationPlaysAllSevenClipsAndResetsAfterRespawn()
        {
            // The test runner's empty scene isolates this from player saves and the live realm.
            yield return new EnterPlayMode();
            foreach (string prefabPath in new[] { MMOOrjinAuthoringInstaller.PrefabPath, MMOOrjinAuthoringInstaller.SunPrefabPath })
            {
                var container = new GameObject("Orjin runtime test");
                container.SetActive(false);
                var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath),container.transform);
                instance.GetComponent<NavMeshAgent>().enabled = false;
                try
                {
                    container.SetActive(true);
                    yield return null;
                    var enemy = instance.GetComponent<MMOEnemyController>();
                    var animator = instance.GetComponentInChildren<Animator>();
                    var abilities = instance.GetComponent<MMOAbilitySystem>();
                    var combatant = instance.GetComponent<MMOCombatant>();
                    var identity = instance.GetComponent<MMOCharacterIdentity>();
                    Assert.That(enemy.IsAuthorityOwner, Is.False);
                    Assert.That(animator.runtimeAnimatorController, Is.TypeOf<AnimatorOverrideController>());
                    long ticks = DateTime.UtcNow.Ticks;
                    var snapshot = enemy.CreateSnapshot();
                    snapshot.worldSpeed = 0; snapshot.updatedUtcTicks = ++ticks; enemy.ApplySnapshot(snapshot);
                    yield return Wait(.35f);
                    AssertClip(animator,"Orjin_Idle");
                    snapshot.worldSpeed = enemy.Definition.WalkSpeed; snapshot.updatedUtcTicks = ++ticks; enemy.ApplySnapshot(snapshot);
                    Assert.That(enemy.CurrentWorldSpeed, Is.EqualTo(enemy.Definition.WalkSpeed));
                    yield return Wait(.5f);
                    AssertClip(animator,"Orjin_Walk");
                    snapshot.worldSpeed = enemy.Definition.ChaseSpeed; snapshot.updatedUtcTicks = ++ticks; enemy.ApplySnapshot(snapshot);
                    yield return Wait(.5f);
                    AssertClip(animator,"Orjin_Run");
                    snapshot.worldSpeed = 0; snapshot.updatedUtcTicks = ++ticks; enemy.ApplySnapshot(snapshot);
                    yield return Wait(.5f);
                    abilities.PlayReplicatedAbilityReleased(enemy.Definition.AutoAttackAbility,null,Vector3.forward,false);
                    yield return Wait(.2f);
                    AssertClip(animator,"Orjin_Attack1");
                    yield return Wait(1.9f);
                    abilities.PlayReplicatedAbilityReleased(enemy.Definition.AutoAttackAbility,null,Vector3.forward,false);
                    yield return Wait(.2f);
                    AssertClip(animator,"Orjin_Attack2");
                    yield return Wait(2.2f);
                    combatant.ApplyResolvedDamage(null,null,1,false,false);
                    yield return Wait(.2f);
                    AssertClip(animator,"Orjin_Damage");
                    yield return Wait(1.6f);
                    snapshot.currentHealth = 0; snapshot.runtimeState = EnemyRuntimeState.Corpse;
                    snapshot.updatedUtcTicks = ++ticks; enemy.ApplySnapshot(snapshot);
                    yield return Wait(.2f);
                    AssertClip(animator,"Orjin_Death");
                    yield return Wait(2.8f);
                    AssertClip(animator,"Orjin_Death");
                    snapshot.currentHealth = identity.Health.MaxValue; snapshot.runtimeState = EnemyRuntimeState.Alive;
                    snapshot.updatedUtcTicks = ++ticks; enemy.ApplySnapshot(snapshot);
                    yield return Wait(.35f);
                    AssertClip(animator,"Orjin_Idle");
                    Assert.That(animator.applyRootMotion, Is.False);
                    File.AppendAllText("Library/OrjinIntegration/runtime-smoke.txt",prefabPath + " Passed: Idle, Walk, Run, alternating Attack1/Attack2, Damage, Death hold, respawn reset through shared replication and animation components.\n");
                }
                finally { Object.Destroy(container); }
            }
            yield return new ExitPlayMode();
        }

        private static void AssertClip(Animator animator,string name)
        {
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            Assert.That(clips.Any(info => info.clip.name == name && info.weight > .5f),Is.True,
                name + ": " + string.Join(", ",clips.Select(info => info.clip.name + "=" + info.weight)));
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        [UnityTearDown]
        public IEnumerator RestoreEditMode()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
