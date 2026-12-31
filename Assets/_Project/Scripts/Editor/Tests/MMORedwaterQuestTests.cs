using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMORedwaterQuestTests
    {
        private static MMOQuestDefinition Read(string name) =>
            AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/" + name + ".asset");

        [TestCase("A_Turn_of_the_Blades", 4)]
        [TestCase("Cool_the_Vents", 3)]
        [TestCase("Plans_Behind_the_Tusks", 5)]
        [TestCase("Redwater/redwater_d3", 3)]
        public void RepeatedAndRestoredSitesCannotDoubleCount(string name, int required)
        {
            var q = Read(name);
            var objective = q.Objectives.Single();
            var actor = new GameObject("Quest rules");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var state = new MMOQuestRuntimeState(q);
                log.RestoreState(new[] {state}, null, null);
                if (objective.UsableItem)
                    Assert.IsTrue(actor.GetComponent<MMOInventoryContainer>().TryAddItem(objective.UsableItem, 1, out _));
                bool Visit(string id)
                {
                    if (objective.UsableItem) log.TryBeginUseQuestItem(objective.UsableItem);
                    return log.TryUsePendingItemOnWorldObject(objective.RequiredWorldObjectId, id);
                }
                Assert.IsFalse(Visit("unknown"));
                Assert.IsTrue(Visit(objective.Targets[0].instanceId));
                Assert.IsFalse(Visit(objective.Targets[0].instanceId));
                var restored = new MMOQuestRuntimeState(q);
                restored.RestoreProgress(new() {objective.ObjectiveId}, new() {required},
                    state.CreditedTargets.ToList(), state.LegacyCounters.ToList());
                log.RestoreState(new[] {restored}, null, null);
                Assert.AreEqual(1, restored.GetProgress(0));
                Assert.IsFalse(Visit(objective.Targets[0].instanceId));
                foreach (var target in objective.Targets.Skip(1).Reverse().Take(required - 1))
                    Assert.IsTrue(Visit(target.instanceId));
                Assert.AreEqual(required, restored.GetProgress(0));
                Assert.IsTrue(log.IsReadyToTurnIn(restored));
                Assert.IsFalse(Visit(objective.Targets[1].instanceId));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void SaveReorderAndLegacyProgress()
        {
            var q = Read("Redwater/redwater_d1");
            var state = new MMOQuestRuntimeState(q);
            state.RestoreProgress(q.Objectives.Reverse().Select(o => o.ObjectiveId).ToList(), new() {1,2}, null, null);
            Assert.AreEqual(2, state.GetProgress(0));
            Assert.AreEqual(1, state.GetProgress(1));
            q = Read("A_Turn_of_the_Blades");
            state = new MMOQuestRuntimeState(q);
            state.RestoreProgress(null, new() {3}, null, null);
            Assert.AreEqual(3, state.GetProgress(0));
            Assert.IsFalse(state.UsesChecklist(q.Objectives[0]));
            Assert.IsTrue(new MMOQuestRuntimeState(q).UsesChecklist(q.Objectives[0]));
            Assert.AreEqual(MMOQuestTargetRule.Any, Read("Hammer_the_Line").Objectives[0].TargetRule);
        }

        [Test]
        public void BothCatalogsUseTheSameQuestRewardsAndKillMinimum()
        {
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var catalog = AssetDatabase.LoadAssetAtPath<MMOQuestCatalog>(
                "Assets/_Project/Configs/Quests/Starter_Quest_Catalog.asset");
            CollectionAssert.AreEquivalent(catalog.Quests, realm.quests);
            var original = catalog.Quests.Where(q => !q.QuestId.StartsWith("sailwatch_")).ToArray();
            Assert.AreEqual(44, original.Length);
            Assert.AreEqual(23792, original.Sum(q => q.Rewards.Experience));
            foreach (var quest in catalog.Quests)
                foreach (var objective in quest.Objectives.Where(o => o.ObjectiveType == MMOQuestObjectiveType.KillCreature))
                    Assert.That(objective.RequiredCount, Is.AtLeast(5), quest.QuestId + "/" + objective.ObjectiveId);
        }

        [TestCase(5, 0)]
        [TestCase(6, 3)]
        [TestCase(7, 9)]
        public void RedwaterEntryOffersRespectPlayerLevel(int level, int expected)
        {
            var actor = new GameObject("Redwater arrival");
            try
            {
                actor.AddComponent<MMOCharacterIdentity>().Configure("Visitor", level, null, Color.white,
                    MMOEntityFaction.Player, true, null, 100, 100);
                var log = actor.AddComponent<MMOQuestLog>();
                var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
                var offers = realm.quests.Where(q => q.QuestId.StartsWith("redwater_") && log.CanAccept(q)).ToList();
                Assert.AreEqual(expected, offers.Count);
                if (level == 6)
                {
                    CollectionAssert.AreEquivalent(new[] { "redwater_road", "redwater_a1", "redwater_a2" },
                        offers.Select(q => q.QuestId));
                    Assert.AreEqual(899, offers.Sum(log.GetExperienceReward));
                }
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void DiscoveryRequiresEnteringEachVolumeAtGroundHeight()
        {
            var quest = Read("Redwater/redwater_b1");
            var actor = new GameObject("Discovery");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var state = new MMOQuestRuntimeState(quest);
                log.RestoreState(new[] { state }, null, null);
                var sites = quest.Objectives[0].Targets;
                var check = typeof(MMOQuestLog).GetMethod("CheckDiscoveries",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                void Visit(Vector3 point) => check.Invoke(log, new object[] { point });
                Visit(sites[0].position + Vector3.up * (sites[0].heightTolerance + 1));
                Visit(sites[0].position + Vector3.right * (sites[0].radius + 1));
                Assert.AreEqual(0, state.GetProgress(0));
                Visit(sites[0].position);
                Visit(sites[0].position);
                Assert.AreEqual(1, state.GetProgress(0));
                Visit(sites[1].position);
                Assert.IsTrue(log.IsReadyToTurnIn(state));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [TestCase("Redwater/redwater_e2", true)]
        [TestCase("Plans_Behind_the_Tusks", false)]
        public void PartySabotageChecksMissingSitesAndLeavesDocumentsPersonal(string asset, bool expected)
        {
            var quest = Read(asset);
            var actor = new GameObject("Party credit rules");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var state = new MMOQuestRuntimeState(quest);
                log.RestoreState(new[] { state }, null, null);
                var objective = quest.Objectives[0];
                var record = typeof(MMOQuestLog).GetMethod("TryRecordAction",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                bool Share() => (bool)record.Invoke(log, new object[]
                    { objective.RequiredWorldObjectId, objective.Targets[0].instanceId, true, false });
                Assert.AreEqual(expected, Share());
                Assert.IsFalse(Share());
                Assert.AreEqual(expected ? 1 : 0, state.GetProgress(0));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void RewardRequiresValidChoiceAndSpaceAndOnlyPaysOnce()
        {
            var quest = Read("Redwater/redwater_e2");
            var actor = new GameObject("Reward");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var bag = actor.GetComponent<MMOInventoryContainer>();
                var state = new MMOQuestRuntimeState(quest);
                log.RestoreState(new[] { state }, null, null);
                var objective = quest.Objectives[0];
                foreach (var site in objective.Targets)
                    Assert.IsTrue(log.TryUsePendingItemOnWorldObject(objective.RequiredWorldObjectId, site.instanceId));
                var reward = quest.Rewards.ChoiceItems[0];
                Assert.IsFalse(log.TryComplete(quest));
                Assert.IsFalse(log.TryComplete(quest, Read("Redwater/redwater_a2").Rewards.ChoiceItems[0]));
                bag.Resize(0);
                Assert.IsFalse(log.TryComplete(quest, reward));
                Assert.IsTrue(log.IsReadyToTurnIn(state));
                bag.Resize(1);
                Assert.IsTrue(log.TryComplete(quest, reward));
                Assert.IsFalse(log.TryComplete(quest, reward));
                Assert.AreEqual(1, bag.CountItem(reward));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void ScalesRemainAnInventoryDelivery()
        {
            var quest = Read("Redwater/redwater_a4");
            var scale = quest.Objectives[0].RequiredItem;
            var actor = new GameObject("Scale delivery");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var bag = actor.GetComponent<MMOInventoryContainer>();
                var state = new MMOQuestRuntimeState(quest);
                Assert.IsTrue(bag.TryAddItem(scale, 3, out _));
                log.RestoreState(new[] { state }, null, null);
                Assert.IsTrue(log.IsReadyToTurnIn(state));
                Assert.IsTrue(bag.TryRemoveItem(scale, 1));
                Assert.IsFalse(log.TryComplete(quest));
                Assert.AreEqual(2, bag.CountItem(scale));
                Assert.IsTrue(bag.TryAddItem(scale, 1, out _));
                log.RestoreState(new[] { state }, null, null);
                Assert.IsTrue(log.TryComplete(quest));
                Assert.AreEqual(0, bag.CountItem(scale));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void RealmCatalogHasReachableChainsAndWearableChoices()
        {
            var realm=AssetDatabase.LoadAssetAtPath<MMORealmContent>("Assets/Resources/RPGClone/Realm/Content.asset");
            var quests=realm.quests.Where(q=>q.QuestId.StartsWith("redwater_")).ToList();
            Assert.AreEqual(25,quests.Count);
            Assert.AreEqual(14491,quests.Where(q=>q.QuestId!="redwater_road").Sum(q=>q.Rewards.Experience));
            var equipment=quests.Where(q=>q.Rewards.ChoiceItems.Count>0).ToList();
            Assert.AreEqual(9,equipment.Count);
            foreach(var q in equipment)
            {
                var choices=q.Rewards.ChoiceItems;
                bool cloaks = q.QuestId == "redwater_c4";
                Assert.AreEqual(cloaks ? 4 : 3,choices.Count);
                if (cloaks) Assert.IsTrue(choices.All(item => item.EquipmentSlot == MMOEquipmentSlotType.Back));
                foreach(var item in choices)
                    Assert.IsTrue(item.Icon && item.EquipmentVisual && realm.items.Contains(item),item.name);
                foreach(MMOPlayableClass c in System.Enum.GetValues(typeof(MMOPlayableClass)))
                    Assert.IsTrue(choices.Any(i=>(cloaks || i.ArmorWeight==MMOItemClassCompatibility.GetMaximumArmorWeight(c))
                        && MMOItemClassCompatibility.CanEquip(i,c)), q.name + " " + c);
            }
            var reached=new HashSet<MMOQuestDefinition>();
            for(int i=0;i<quests.Count;i++)
                foreach(var q in quests)
                    if(q.PrerequisiteQuests.All(reached.Contains)) reached.Add(q);
            Assert.AreEqual(quests.Count,reached.Count);
        }
    }
}
