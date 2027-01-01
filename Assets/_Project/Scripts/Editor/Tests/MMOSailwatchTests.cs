using System.Linq;
using NUnit.Framework;
using RPGClone.Animation;
using RPGClone.Characters;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOSailwatchTests
    {
        private static MMORealmContent Realm => Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
        private static MMOQuestDefinition Quest(int n) => Realm.quests.Single(q => q.QuestId == $"sailwatch_{n:00}");

        [Test]
        public void AllFieldQuestItemsHaveDedicatedSpritesAndNoSalePrice()
        {
            var items = Realm.items.Where(i => i.ItemType == MMOItemType.Quest).ToArray();
            var additions = items.Where(i => i.ItemId.StartsWith("sw_")).ToArray();
            Assert.AreEqual(15, additions.Length);
            foreach (var item in additions)
            {
                Assert.IsNotNull(item.Icon, item.ItemId);
                Assert.Zero(item.VendorValueCopper);
                Assert.AreEqual(1, items.Count(i => i.Icon && i.Icon.texture == item.Icon.texture), item.ItemId);
            }
        }

        [Test]
        public void CordsComeOnlyFromFeedingEmbercrestsAndAreConsumedOnDelivery()
        {
            var quest = Quest(5);
            var goal = quest.Objectives.Single();
            var cord = Realm.FindItem("sw_waxed_cord");
            Assert.AreSame(cord, goal.RequiredItem);
            var entry = goal.RequiredCreature.LootTable.Entries.Single(r => r.Item == cord);
            Assert.AreSame(quest, entry.RequiredQuest);
            Assert.IsTrue(entry.OnlyDropWhileQuestNeedsItem);
            var actor = new GameObject("Mill delivery");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var bag = actor.GetComponent<MMOInventoryContainer>();
                var state = new MMOQuestRuntimeState(quest);
                foreach (var old in new[] {"embercrest_scale", "wolf_meat", "brittle_crest"})
                    Assert.IsTrue(bag.TryAddItem(Realm.FindItem(old), 3, out _));
                for (int i = 0; i <= 3; i++)
                {
                    if (i != 0) Assert.IsTrue(bag.TryAddItem(cord, 1, out _));
                    log.RestoreState(new[] {state}, null, null);
                    Assert.AreEqual(i, state.GetProgress(0));
                    Assert.AreEqual(i < 3, log.NeedsQuestItem(quest, cord));
                    Assert.AreEqual(i < 3, goal.RequiredCreature.LootTable.CanClaimQuestDrop(cord, log, 10));
                    Assert.AreEqual(i == 3, log.IsReadyToTurnIn(state));
                }
                Assert.IsTrue(log.TryComplete(quest));
                Assert.Zero(bag.CountItem(cord));
                Assert.IsFalse(goal.RequiredCreature.LootTable.CanClaimQuestDrop(cord, log, 10));
                Assert.AreEqual(3, bag.CountItem(Realm.FindItem("embercrest_scale")));
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void AllProfilesAreRegisteredAndKeepRegionalKillExperience()
        {
            var visuals = AssetDatabase.FindAssets("t:MMOCreatureVisualDefinition")
                .Select(id => AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                .SelectMany(v => v.MatchingEnemyDefinitions).ToArray();
            var definitions = AssetDatabase.FindAssets("t:MMOEnemyDefinition", new[] {"Assets/_Project/Configs/Enemies/Sailwatch"})
                .Select(id => AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            Assert.AreEqual(24, definitions.Length);
            Assert.AreEqual(20, definitions.Select(e => e.PopulationId).Distinct().Count());
            foreach (var d in definitions)
            {
                CollectionAssert.Contains(visuals, d);
                Assert.That(d.Level, Is.InRange(10, 13));
                Assert.AreEqual(MMOExperienceScaling.NormalKillExperience(d.Level), d.ExperienceReward);
                foreach (var drop in d.LootTable.Entries)
                {
                    Assert.False(drop.Item.ItemId is "wolf_meat" or "embercrest_scale");
                    if (drop.Item == Realm.FindItem("sw_waxed_cord"))
                        Assert.AreEqual("sailcloth_embercrest", d.PopulationId);
                }
            }
        }

        [TestCase(1)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(12)]
        public void FieldSitesRequirePersonalPickupsAndPreserveProgress(int number)
        {
            var actor = new GameObject("Field delivery");
            try
            {
                var q = Quest(number);
                var log = actor.AddComponent<MMOQuestLog>();
                var bag = actor.GetComponent<MMOInventoryContainer>();
                var state = new MMOQuestRuntimeState(q);
                foreach (var stack in q.StartItems)
                    Assert.True(bag.TryAddItem(stack.Item, stack.Quantity, out _));
                log.RestoreState(new[] { state }, null, null);
                Assert.False(log.IsReadyToTurnIn(state));
                Assert.False(q.Objectives.Any(g => g.ObjectiveType == MMOQuestObjectiveType.Discover));
                Assert.False(q.StartItems.Any(s => s.Item != Realm.FindItem("sw_flap_hook")));
                var action = q.Objectives.First(g => g.UsableItem);
                Assert.False(log.CanBeginUseQuestItem(action.UsableItem));
                foreach (var goal in q.Objectives)
                {
                    string id = goal.RequiredWorldObjectId;
                    if (goal.ObjectiveType == MMOQuestObjectiveType.CollectItem)
                    {
                        var source = goal.RequiredCreature;
                        var pool = source.LootTable;
                        Assert.True(pool.CanClaimQuestDrop(goal.RequiredItem, log, source.Level));
                        Assert.AreEqual(1f, pool.Entries.Single(e => e.Item == goal.RequiredItem).DropChance);
                        Assert.True(bag.TryAddItem(goal.RequiredItem, 1, out _));
                        log.RestoreState(new[] {state}, null, null);
                        Assert.False(pool.CanClaimQuestDrop(goal.RequiredItem, log, source.Level));
                    }
                    foreach (var target in goal.Targets)
                    {
                        string site = target.instanceId;
                        if (goal.ObjectiveType == MMOQuestObjectiveType.CollectQuestItem)
                        {
                            Assert.False(log.TryLootWorldItem(id, goal.RequiredItem, 1, "wrong-site"));
                            Assert.True(log.TryLootWorldItem(id, goal.RequiredItem, 1, site), target.label);
                            Assert.False(log.TryLootWorldItem(id, goal.RequiredItem, 1, site));
                        }
                        else
                        {
                            Assert.True(log.TryBeginUseQuestItem(goal.UsableItem), target.label);
                            Assert.False(log.TryUsePendingItemOnWorldObject(id, "wrong-site"));
                            int count = bag.CountItem(goal.UsableItem);
                            Assert.True(log.TryUsePendingItemOnWorldObject(id, site), target.label);
                            Assert.False(log.TryUsePendingItemOnWorldObject(id, site));
                            if (goal.SpendUsableItem) Assert.AreEqual(count-1, bag.CountItem(goal.UsableItem));
                            if (goal.ActionReward) Assert.AreEqual(1, bag.CountItem(goal.ActionReward));
                        }
                        var saved = new MMOQuestRuntimeState(q);
                        saved.RestoreProgress(q.Objectives.Select(o=>o.ObjectiveId).ToList(),
                            state.ObjectiveProgress.ToList(),state.CreditedTargets.ToList(),state.LegacyCounters.ToList());
                        state = saved;
                        log.RestoreState(new[]{ state },null,null);
                        Assert.True(state.HasTarget(goal,target.key));
                    }
                }
                Assert.True(log.IsReadyToTurnIn(state));
                if (number == 7)
                {
                    CollectionAssert.AreEqual(new[] {"sw_mill_maul","sw_mill_hammer","sw_mill_staff"},
                        q.Rewards.ChoiceItems.Select(i=>i.ItemId));
                    Assert.False(log.TryComplete(q));
                }
                Assert.True(log.TryComplete(q,q.Rewards.ChoiceItems.FirstOrDefault()));
                foreach (var item in Realm.items.Where(i=>i.ItemType==MMOItemType.Quest && i.ItemId.StartsWith("sw_")))
                    Assert.Zero(bag.CountItem(item),item.ItemId);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void CampaignIsReachableAndReservesItsOwnObjectCategories()
        {
            var chain = Enumerable.Range(1, 21).Select(Quest).ToArray();
            Assert.AreEqual(65, Realm.quests.Count);
            Assert.AreEqual(19800, chain.Sum(q => q.Rewards.Experience));
            foreach (var q in chain)
            {
                Assert.IsTrue(q.PrerequisiteQuests.All(p => p.QuestId == "redwater_g2" || chain.TakeWhile(a => a != q).Contains(p)));
                foreach (var o in q.Objectives.Where(o => !string.IsNullOrEmpty(o.RequiredWorldObjectId)))
                {
                    Assert.IsTrue(o.RequiredWorldObjectId.StartsWith("sw_"));
                    if (o.UsableItem) Assert.IsTrue(q.StartItems.Any(s => s.Item == o.UsableItem)
                        || q.Objectives.TakeWhile(g => g != o).Any(g => g.RequiredItem == o.UsableItem));
                }
            }
        }
    }
}
