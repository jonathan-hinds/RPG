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
using RPGClone.UI;
using RPGClone.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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
        public void AcceptedReportAppearsAtRecipientBeforeSpeakingAndStillRequiresRewardSelection()
        {
            var quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Words_for_the_Warchief.asset");
            var log = Actor().gameObject.AddComponent<MMOQuestLog>();
            var giver = QuestNpc(quest.OfferedByNpcId, quest);
            var recipient = QuestNpc(quest.TurnedInToNpcId);
            bool Has(MMOQuestNpc npc, MMOMapMarkerType type) => MMOQuestMapMarkerProvider.BuildQuestMarkers(log)
                .Any(m => m.Label == npc.DisplayName && m.MarkerType == type && m.WorldPosition == npc.transform.position);

            Assert.False(Has(giver, MMOMapMarkerType.QuestAvailable));
            log.RestoreState(null, quest.PrerequisiteQuests, null);
            Assert.True(Has(giver, MMOMapMarkerType.QuestAvailable));
            Assert.True(log.TryAccept(quest));
            Assert.False(Has(giver, MMOMapMarkerType.QuestAvailable));
            Assert.AreEqual(MMOQuestState.ReadyToTurnIn, log.GetQuestState(quest));
            Assert.Contains(quest, log.GetTurnInQuestsForNpc(recipient.NpcId));
            Assert.True(Has(recipient, MMOMapMarkerType.QuestTurnIn));
            Assert.False(MMOQuestMapMarkerProvider.BuildQuestMarkers(log).Any(m => m.MarkerType == MMOMapMarkerType.QuestNpc));
            log.FindActiveState(quest).SetTracked(false);
            Assert.True(Has(recipient, MMOMapMarkerType.QuestTurnIn));
            Assert.False(log.TryComplete(quest));
            Assert.True(log.TryComplete(quest, quest.Rewards.ChoiceItems.First()));
            Assert.False(Has(recipient, MMOMapMarkerType.QuestTurnIn));
            Assert.False(Has(giver, MMOMapMarkerType.QuestAvailable));
        }

        [TestCase("Report_to_the_Warchief")]
        [TestCase("Find_the_Canyon_Scout")]
        [TestCase("Redwater/redwater_road")]
        [TestCase("Sailwatch/sailwatch_15")]
        [TestCase("Sailwatch/sailwatch_08")]
        [TestCase("Sailwatch/sailwatch_12")]
        [TestCase("Sailwatch/sailwatch_21")]
        public void RestoredReportsOnlyRequireTheOtherObjectives(string path)
        {
            var quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/" + path + ".asset");
            var log = Actor().gameObject.AddComponent<MMOQuestLog>();
            var state = new MMOQuestRuntimeState(quest);
            log.RestoreState(new[] { state }, null, null);
            if (quest.Objectives.Count > 1)
            {
                Assert.False(log.HasReadyTurnInForNpc(quest.TurnedInToNpcId));
                Assert.False(log.TryComplete(quest));
                // A report can follow several named pickups and a tool action.
                foreach (var o in quest.Objectives.Where(g => !quest.IsTurnInConversation(g)))
                {
                    Assert.False(log.HasReadyTurnInForNpc(quest.TurnedInToNpcId));
                    if (o.UsableItem) Assert.True(log.TryBeginUseQuestItem(o.UsableItem));
                    foreach (var t in o.Targets)
                    {
                        if (o.ObjectiveType == MMOQuestObjectiveType.CollectQuestItem)
                            Assert.True(log.TryLootWorldItem(o.RequiredWorldObjectId, o.RequiredItem, 1, t.instanceId));
                        else
                            Assert.True(log.TryUsePendingItemOnWorldObject(o.RequiredWorldObjectId, t.instanceId));
                    }
                }
                var restored = new MMOQuestRuntimeState(quest);
                restored.RestoreProgress(quest.Objectives.Select(o => o.ObjectiveId).ToList(),
                    state.ObjectiveProgress.ToList(), state.CreditedTargets.ToList(), state.LegacyCounters.ToList());
                log.RestoreState(new[] { restored }, null, null);
                state = restored;
            }
            Assert.True(log.HasReadyTurnInForNpc(quest.TurnedInToNpcId));
            Assert.Zero(state.GetProgress(quest.Objectives.Count - 1));
        }

        [Test]
        public void AcceptingReportAtTheSameNpcOpensRewardChoiceInPlace()
        {
            var quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Report_to_the_Warchief.asset");
            var actor = Actor();
            actor.Configure("Reporter", 3, null, Color.white, MMOEntityFaction.Player, true, null, 100, 100);
            var log = actor.gameObject.AddComponent<MMOQuestLog>();
            log.RestoreState(null, quest.PrerequisiteQuests, null);
            var npc = QuestNpc(quest.OfferedByNpcId, quest);
            var root = new GameObject("Quest dialog", typeof(RectTransform));
            owned.Add(root);
            var dialog = root.AddComponent<MMOQuestDialogPresenter>();
            typeof(MMOQuestDialogPresenter).GetMethod("BuildFrame", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(dialog, null);
            Button ActionButton(string name) => root.GetComponentsInChildren<Button>().Single(b => b.name == name);
            dialog.OpenNpc(npc, log);
            ActionButton("Quest " + quest.DisplayName).onClick.Invoke();
            ActionButton("Accept Button").onClick.Invoke();
            Assert.True(root.activeSelf);
            Assert.AreEqual(MMOQuestState.ReadyToTurnIn, log.GetQuestState(quest));
            Assert.False(ActionButton("Complete Button").interactable);
            ActionButton("Reward " + quest.Rewards.ChoiceItems[0].DisplayName).onClick.Invoke();
            Assert.True(ActionButton("Complete Button").interactable);
            ActionButton("Complete Button").onClick.Invoke();
            Assert.AreEqual(MMOQuestState.Completed, log.GetQuestState(quest));
        }

        [Test]
        public void DeliveryIndicatorRequiresTheItemAndTurnInConsumesIt()
        {
            var quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Sailwatch/sailwatch_02.asset");
            var log = Actor().gameObject.AddComponent<MMOQuestLog>();
            var bag = log.GetComponent<MMOInventoryContainer>();
            var item = quest.Objectives[0].RequiredItem;
            var recipient = QuestNpc(quest.TurnedInToNpcId);
            log.RestoreState(new[] { new MMOQuestRuntimeState(quest) }, null, null);
            bool Ready() => MMOQuestMapMarkerProvider.BuildQuestMarkers(log)
                .Any(m => m.Label == recipient.DisplayName && m.MarkerType == MMOMapMarkerType.QuestTurnIn);
            Assert.True(bag.TryAddItem(item, 1, out _));
            Assert.True(Ready());
            Assert.True(bag.TryRemoveItem(item, 1));
            Assert.False(Ready());
            Assert.False(log.TryComplete(quest));
            Assert.True(bag.TryAddItem(item, 1, out _));
            Assert.True(log.TryComplete(quest));
            Assert.Zero(bag.CountItem(item));
        }

        [Test]
        public void ConversationWithSomeoneElseStillRequiresAVisit()
        {
            var quest = ScriptableObject.CreateInstance<MMOQuestDefinition>();
            owned.Add(quest);
            var objective = new MMOQuestObjectiveDefinition();
            objective.Configure("ask", MMOQuestObjectiveType.SpeakToNpc, "Ask the scout", 1, newRequiredNpcId: "scout");
            quest.Configure("ask_scout", "Ask", 1, "chief", "chief", "", "", "", "", new[] { objective }, null);
            var log = Actor().gameObject.AddComponent<MMOQuestLog>();
            Assert.True(log.TryAccept(quest));
            log.RecordSpeakToNpc("chief");
            Assert.False(log.TryComplete(quest));
            log.RecordSpeakToNpc("scout");
            Assert.True(log.TryComplete(quest));
        }

        private MMOQuestNpc QuestNpc(string id, params MMOQuestDefinition[] offers)
        {
            var node = new GameObject("Test " + id, typeof(BoxCollider));
            owned.Add(node);
            var npc = node.AddComponent<MMOQuestNpc>();
            npc.Configure(id, node.name, offers);
            return npc;
        }

        [Test]
        public void PartyKillCountsForEveryActiveHuntOfTheSamePopulation()
        {
            MMOQuestDefinition Read(string id) => AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>(
                "Assets/_Project/Configs/Quests/Redwater/redwater_" + id + ".asset");
            var first = new MMOQuestRuntimeState(Read("b4"));
            var second = new MMOQuestRuntimeState(Read("f3"));
            var log = Actor().gameObject.AddComponent<MMOQuestLog>();
            log.RestoreState(new[] { first, second }, null, null);
            MMOEnemyDefinition Enemy(string name) => AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(
                "Assets/_Project/Configs/Enemies/" + name + "_Aggressive.asset");
            Assert.False(log.RecordCreatureKilled(Enemy("SunscaleOrjin_Dawnscale_Level7"), true));
            Assert.True(log.RecordCreatureKilled(Enemy("SunscaleOrjin_Level9"), true));
            Assert.True(log.RecordCreatureKilled(Enemy("SunscaleOrjin"), false));
            foreach (var state in new[] { first, second })
            {
                Assert.AreEqual(2, state.GetProgress(0));
                Assert.Zero(state.GetProgress(1));
            }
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
        public void GuardedSiteInterruptsTheServerOpeningWhenCombatStarts()
        {
            var actor = Actor().gameObject.AddComponent<MMORealmActor>();
            var fighter = actor.gameObject.AddComponent<MMOCombatant>();
            actor.BeginWorldInteraction("rack", 2, true);
            Assert.True(actor.IsInteracting);
            fighter.RegisterCombatActivity();
            Assert.False(actor.IsInteracting);
            actor.BeginWorldInteraction("ordinary", 2);
            fighter.RegisterCombatActivity();
            Assert.True(actor.IsInteracting);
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
