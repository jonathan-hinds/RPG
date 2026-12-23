using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOAutoAttackTests
    {
        private MMOAutoAttackController player;
        private MMOAbilitySystem abilities;
        private MMOCharacterIdentity enemy;
        private MMOAbilityDefinition attack;

        [SetUp]
        public void SetUp()
        {
            attack = ScriptableObject.CreateInstance<MMOAbilityDefinition>();
            attack.Configure("auto_attack", "Attack", "", MMOAbilityTargetType.Hostile,
                true, true, 3f, 0f, 0, System.Array.Empty<MMOAbilityEffectDefinition>());
            var source = Actor(MMOEntityFaction.Player);
            source.gameObject.AddComponent<CharacterController>().radius = .36f;
            player = source.gameObject.AddComponent<MMOAutoAttackController>();
            player.SetAutoAttackAbility(attack);
            abilities = source.GetComponent<MMOAbilitySystem>();
            enemy = Actor(MMOEntityFaction.Hostile);
            enemy.gameObject.AddComponent<CapsuleCollider>().radius = .43f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player.gameObject);
            Object.DestroyImmediate(enemy.gameObject);
            Object.DestroyImmediate(attack);
        }

        private static MMOCharacterIdentity Actor(MMOEntityFaction faction)
        {
            var actor = new GameObject(faction.ToString()).AddComponent<MMOCharacterIdentity>();
            actor.Configure(actor.name, 1, null, Color.white, faction, true, null, 100, 100);
            actor.gameObject.AddComponent<MMOCombatant>();
            return actor;
        }

        [TestCase(0f, 0f, true)]
        [TestCase(3.78f, 0f, true)]
        [TestCase(3.80f, 0f, false)]
        [TestCase(3.5f, 1f, true)]
        [TestCase(0f, 3.1f, false)]
        public void ReachIncludesBodyWidthsButKeepsVerticalLimit(float distance, float height, bool expected)
        {
            enemy.transform.position = new Vector3(distance, height, 0f);
            Assert.That(abilities.IsInAbilityRange(attack, enemy), Is.EqualTo(expected));
        }

        [Test]
        public void OnlyPlayerAutoAttacksGainReach()
        {
            enemy.transform.position = Vector3.forward * 3.6f;
            Assert.That(abilities.IsInAbilityRange(attack, enemy), Is.True);
            var enemyAbilities = enemy.gameObject.AddComponent<MMOAbilitySystem>();
            Assert.That(enemyAbilities.IsInAbilityRange(attack, abilities.Identity), Is.False);
            attack.Configure("strike", "Strike", "", MMOAbilityTargetType.Hostile,
                false, false, 3f, 0f, 0, System.Array.Empty<MMOAbilityEffectDefinition>());
            Assert.That(abilities.IsInAbilityRange(attack, enemy), Is.False);
        }

        [Test]
        public void OversizedOrTriggerCapsulesCannotGrantLongRangeAttacks()
        {
            var capsule = enemy.GetComponent<CapsuleCollider>();
            capsule.radius = 20f;
            enemy.transform.position = Vector3.forward * 5f;
            Assert.That(abilities.IsInAbilityRange(attack, enemy), Is.False);
            capsule.isTrigger = true;
            enemy.transform.position = Vector3.forward * 3.6f;
            Assert.That(abilities.IsInAbilityRange(attack, enemy), Is.False);
        }

        [Test]
        public void PassingThroughEnemyDoesNotRedirectPlayerMovement()
        {
            Assert.True(player.StartAutoAttack(enemy));
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(MMOAutoAttackController).GetMethod("ShowReplicatedSwing", flags).Invoke(player, new object[] { 3f });
            enemy.transform.position = Vector3.back;
            typeof(MMOAutoAttackController).GetMethod("UpdateAutoAttack", flags).Invoke(player, null);
            Assert.AreEqual(Vector3.forward, player.transform.forward);
            Assert.True(player.IsAutoAttacking);
        }

        [Test]
        public void MovingIntoReachKeepsTheOpeningSwingReady()
        {
            enemy.transform.position = Vector3.forward * 6f;
            Assert.That(player.StartAutoAttack(enemy), Is.True);
            typeof(MMOAutoAttackController).GetMethod("UpdateAutoAttack", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(player, null);
            enemy.transform.position = Vector3.forward * 3.5f;
            Assert.That(abilities.IsInAbilityRange(attack, enemy), Is.True);
            Assert.That(player.HasActiveSwingTimer, Is.True);
            Assert.That(player.GetAutoAttackCooldownRemaining(), Is.Zero);
            Assert.That(player.StartAutoAttack(enemy), Is.True);
            Assert.That(player.GetAutoAttackCooldownRemaining(), Is.Zero);
        }

        [Test]
        public void ReleaseDrivesCooldownAndRetargetingOrTogglingCannotSkipRecovery()
        {
            var second = Actor(MMOEntityFaction.Hostile);
            try
            {
                Assert.That(player.StartAutoAttack(enemy), Is.True);
                Assert.That(player.GetAutoAttackCooldownRemaining(), Is.Zero);
                typeof(MMOAutoAttackController).GetMethod("ShowReplicatedSwing", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(player, new object[] { 3.3f });
                float readyAt = player.NextSwingTime;
                Assert.That(player.GetAutoAttackCooldownRemaining(), Is.EqualTo(3.3f).Within(.01f));
                Assert.That(player.GetAutoAttackCooldownNormalized(), Is.EqualTo(1f).Within(.01f));
                Assert.That(player.StartAutoAttack(second), Is.True);
                Assert.That(player.NextSwingTime, Is.EqualTo(readyAt));
                player.StopAutoAttack();
                Assert.That(player.HasActiveSwingTimer, Is.False);
                Assert.That(player.StartAutoAttack(enemy), Is.True);
                Assert.That(player.NextSwingTime, Is.EqualTo(readyAt));
            }
            finally { Object.DestroyImmediate(second.gameObject); }
        }

        [Test]
        public void ReleaseCarriesTheWeaponIntervalToTheOwningClient()
        {
            string session = System.Guid.NewGuid().ToString("N");
            MMOSharedSessionState.PublishAbilityReleasedEvent(session, "owner", "", "auto_attack",
                Vector3.zero, false, "", "enemy", 3.3f);
            var events = MMOSharedSessionState.GetPendingEvents(session, "owner");
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].eventType, Is.EqualTo(MMOSharedAbilityEventTypes.AbilityReleased));
            Assert.That(events[0].castDurationSeconds, Is.EqualTo(3.3f));
            MMOSharedSessionState.MarkEventApplied(events[0].eventId, "owner");
            Assert.That(MMOSharedSessionState.GetPendingEvents(session, "owner"), Is.Empty);
        }
    }
}
