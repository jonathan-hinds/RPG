using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.CharacterSelection;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Enemies;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Services;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTests
{
    public sealed class MMORealmQuestInteractionTests
    {
        private readonly List<Object> owned = new();
        private MMOItemDefinition Shard => AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/Valley_Rune_Shard.asset");

        [SetUp] public void SetUp() { MMOCharacterSession.Clear(); MMOGameplaySessionService.EndSession(); }
        [TearDown] public void TearDown()
        {
            for (int i = owned.Count - 1; i >= 0; i--)
            {
                if (owned[i] is GameObject node && node.TryGetComponent(out MMOQuestWorldInteractable world)) MMOSharedWorldObjectStateService.Unregister(world);
                Object.DestroyImmediate(owned[i]);
            }
            owned.Clear();
            MMOGameplaySessionService.EndSession();
        }

        [Test]
        public void PartyKillCountsForLegacyAndScopedObjectivesWithoutBypassingSpawnRules()
        {
            var legacy = new MMOQuestObjectiveDefinition();
            legacy.Configure("kill", MMOQuestObjectiveType.KillCreature, "Kill", 2, newRequiredCreatureId: "boar");
            var scoped = new MMOQuestObjectiveDefinition();
            scoped.Configure("near", MMOQuestObjectiveType.KillCreature, "Near", 1, newRequiredCreatureId: "boar");
            scoped.ConfigureSpawnPool(new[] { "near" });
            var quest = ScriptableObject.CreateInstance<MMOQuestDefinition>();
            owned.Add(quest);
            quest.Configure("party", "Party", 1, 1, "", "", "", "", "", "", new[] { legacy, scoped }, null);
            var log = Actor(MMOEntityFaction.Player).gameObject.AddComponent<MMOQuestLog>();
            var state = new MMOQuestRuntimeState(quest);
            log.RestoreState(new[] {state}, null, null);
            Assert.True(log.RecordCreatureKilled(null, "boar", true, "far"));
            Assert.AreEqual(1, state.GetProgress(0));
            Assert.Zero(state.GetProgress(1));
            Assert.True(log.RecordCreatureKilled(null, "boar", false, "near"));
            Assert.AreEqual(2, state.GetProgress(0));
            Assert.AreEqual(1, state.GetProgress(1));
            Assert.False(log.RecordCreatureKilled(null, "boar", true, "near"));
        }

        [Test]
        public void AuthoredWorld_HasUniqueSavedIdentities_AndFourDistinctRuneNodes()
        {
            const string path = "Assets/Scenes/OrcishStarterValley.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                MMOQuestWorldInteractable[] nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MMOQuestWorldInteractable>(true)).ToArray();
                Assert.That(nodes.Length, Is.GreaterThan(4));
                Assert.That(nodes.All(node => Guid.TryParseExact(node.InstanceId, "N", out _)), Is.True);
                Assert.That(nodes.Select(node => node.InstanceId).Distinct().Count(), Is.EqualTo(nodes.Length));
                Assert.That(nodes.Count(node => node.WorldObjectId == "valley_rune_shard"), Is.EqualTo(4));
                MMOEnemyController[] enemies = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MMOEnemyController>(true)).ToArray();
                Assert.That(enemies.Length, Is.GreaterThan(0));
                Assert.That(enemies.All(enemy => Guid.TryParseExact(enemy.SpawnId, "N", out _)), Is.True);
                Assert.That(enemies.Select(enemy => enemy.SpawnId).Distinct().Count(), Is.EqualTo(enemies.Length));
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void RepeatedQuestCategory_DoesNotOverwriteRegistryOrShareDepletion()
        {
            MMOQuestWorldInteractable first = Node("First"), second = Node("Second");
            MMOSharedWorldObjectStateService.Register(first);
            MMOSharedWorldObjectStateService.Register(second);
            Assert.That(first.WorldObjectId, Is.EqualTo(second.WorldObjectId));
            Assert.That(MMOSharedWorldObjectStateService.TryGetInteractable(first.InstanceId, out var resolvedFirst), Is.True);
            Assert.That(MMOSharedWorldObjectStateService.TryGetInteractable(second.InstanceId, out var resolvedSecond), Is.True);
            Assert.That(resolvedFirst, Is.SameAs(first));
            Assert.That(resolvedSecond, Is.SameAs(second));
            var snapshot = first.CreateSharedSnapshot();
            snapshot.available = false;
            second.ApplySharedSnapshot(snapshot);
            first.ApplySharedSnapshot(snapshot);
            Assert.That(first.IsSharedAvailable, Is.False);
            Assert.That(second.IsSharedAvailable, Is.True);
        }

        [Test]
        public void DuplicateInstanceIdentity_IsRejectedRatherThanReplacingAnotherNode()
        {
            MMOQuestWorldInteractable first = Node("First"), second = Node("Second");
            MMOSharedWorldObjectStateService.Register(first);
            second.ConfigureInstanceId(first.InstanceId);
            Assert.Throws<InvalidOperationException>(() => MMOSharedWorldObjectStateService.Register(second));
            MMOSharedWorldObjectStateService.TryGetInteractable(first.InstanceId, out var resolved);
            Assert.That(resolved, Is.SameAs(first));
        }

        [Test]
        public void UnchangedAvailabilitySnapshot_DoesNotEraseAnOpenLootOffer()
        {
            MMOQuestWorldInteractable node = Node("Open Node");
            var offer = (List<MMOItemStack>)typeof(MMOQuestWorldInteractable).GetField("availableLoot", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(node);
            offer.Add(new MMOItemStack(Shard, 1));
            node.ApplySharedSnapshot(node.CreateSharedSnapshot());
            Assert.That(node.HasLoot, Is.True);
            var consumed = node.CreateSharedSnapshot();
            consumed.available = false;
            node.ApplySharedSnapshot(consumed);
            Assert.That(node.HasLoot, Is.False);
        }

        [Test]
        public void FourRuneItems_ReachTurnInWithoutChangingQuestCategory()
        {
            MMOQuestDefinition quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Stones_That_Remember.asset");
            MMOQuestLog log = Actor().gameObject.AddComponent<MMOQuestLog>();
            Assert.That(log.TryAccept(quest), Is.True);
            for (int i = 1; i <= 4; i++)
            {
                MMOQuestWorldInteractable node = Node("Rune " + i);
                Assert.That(log.TryLootWorldItem(node.WorldObjectId, node.LootItem, 1), Is.True);
                Assert.That(log.GetComponent<MMOInventoryContainer>().CountItem(Shard), Is.EqualTo(i));
            }
            Assert.That(log.GetQuestState(quest), Is.EqualTo(MMOQuestState.ReadyToTurnIn));
            Assert.That(log.TryLootWorldItem("valley_rune_shard", Shard, 1), Is.False);
        }

        [Test]
        public void DuplicateAccept_DoesNotDuplicateQuestOrStartingItems()
        {
            MMOQuestDefinition quest = ScriptableObject.CreateInstance<MMOQuestDefinition>();
            owned.Add(quest);
            quest.Configure("duplicate-accept", "Test", 1, 1, "npc", "npc", "", "", "", "", null,
                new MMOQuestRewardDefinition(), null, new[] { new MMOItemStack(Shard, 1) });
            MMOQuestLog log = Actor().gameObject.AddComponent<MMOQuestLog>();
            Assert.That(log.TryAccept(quest), Is.True);
            Assert.That(log.TryAccept(quest), Is.False);
            Assert.That(log.ActiveQuests.Count, Is.EqualTo(1));
            Assert.That(log.GetComponent<MMOInventoryContainer>().CountItem(Shard), Is.EqualTo(1));
        }

        [Test]
        public void FriendlyNpc_IsNotAnAttackRequestTarget_ButLivingHostileIs()
        {
            MMOCharacterIdentity player = Actor(MMOEntityFaction.Player), npc = Actor(MMOEntityFaction.Friendly), enemy = Actor(MMOEntityFaction.Hostile);
            npc.gameObject.AddComponent<MMOCombatant>();
            enemy.gameObject.AddComponent<MMOCombatant>();
            Assert.That(MMOAutoAttackController.IsValidAttackTarget(player, npc), Is.False);
            Assert.That(MMOAutoAttackController.IsValidAttackTarget(player, enemy), Is.True);
            enemy.Health.SetCurrent(0);
            Assert.That(MMOAutoAttackController.IsValidAttackTarget(player, enemy), Is.False);
        }

        [Test]
        public void WorldInteractionLease_RequiresTheOpenedInstanceAndStationaryCompletion()
        {
            MMORealmActor actor = Actor().gameObject.AddComponent<MMORealmActor>();
            actor.BeginWorldInteraction("first", 1000);
            Assert.That(actor.CanCompleteWorldInteraction("first"), Is.False);
            actor.BeginWorldInteraction("first", 0);
            Assert.That(actor.CanCompleteWorldInteraction("first"), Is.True);
            Assert.That(actor.CanCompleteWorldInteraction("second"), Is.False);
            actor.transform.position = Vector3.right;
            Assert.That(actor.CanCompleteWorldInteraction("first"), Is.False);
            actor.BeginWorldInteraction("second", 0);
            actor.CompleteWorldInteraction();
            Assert.That(actor.CanCompleteWorldInteraction("second"), Is.False);
        }

        private MMOCharacterIdentity Actor(MMOEntityFaction faction = MMOEntityFaction.Player)
        {
            GameObject actor = new("Quest Regression Actor");
            owned.Add(actor);
            MMOCharacterIdentity identity = actor.AddComponent<MMOCharacterIdentity>();
            identity.Configure("Actor", 1, null, Color.white, faction, true, null, 100, 100);
            return identity;
        }
        private MMOQuestWorldInteractable Node(string name)
        {
            GameObject node = new(name, typeof(BoxCollider));
            owned.Add(node);
            MMOQuestWorldInteractable world = node.AddComponent<MMOQuestWorldInteractable>();
            world.Configure("valley_rune_shard", name, Shard, 1);
            return world;
        }
    }
}
