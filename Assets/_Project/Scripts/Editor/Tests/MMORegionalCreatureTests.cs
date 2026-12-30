using System.Linq;
using NUnit.Framework;
using RPGClone.EditorTools;
using RPGClone.Enemies;
using RPGClone.Quests;
using RPGClone.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTests
{
    public class MMORegionalCreatureTests
    {
        private Scene scene;
        private bool opened;
        private MMOEnemyController[] enemies;

        [OneTimeSetUp]
        public void LoadHighlands()
        {
            scene = SceneManager.GetSceneByPath(MMOOrjinAuthoringInstaller.WorldPath);
            opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(MMOOrjinAuthoringInstaller.WorldPath, OpenSceneMode.Additive);
            enemies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MMOEnemyController>(true))
                .Where(e => e.Definition.LootTable != null).ToArray();
        }

        [OneTimeTearDown]
        public void CloseHighlands()
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void EveryNamedPopulationHasOneCompleteLootPool()
        {
            Assert.That(enemies.Length, Is.GreaterThanOrEqualTo(726));
            var definitions = enemies.Select(e => e.Definition).Distinct().ToArray();
            var populations = definitions.GroupBy(d => d.PopulationId).ToArray();
            Assert.AreEqual(populations.Length, definitions.Select(d => d.LootTable).Distinct().Count());
            Assert.AreEqual(populations.Length, definitions.Select(d => d.CharacterProfile.DisplayName).Distinct().Count());
            foreach (var group in populations)
            {
                Assert.IsNotEmpty(group.Key);
                var first = group.First();
                Assert.IsNotEmpty(first.LootTable.Entries);
                foreach (var d in group)
                {
                    Assert.AreEqual(first.CharacterProfile.DisplayName, d.CharacterProfile.DisplayName);
                    Assert.AreSame(first.LootTable, d.LootTable);
                    foreach (var row in d.LootTable.Entries)
                        Assert.IsTrue(row.Item && row.DropChance > 0 && row.IncludesLevel(d.Level), d.name);
                }
            }
        }

        [TestCase("Scraps_for_the_Stores", "briar_wolf", 38)]
        [TestCase("Meat_for_the_Weaponmaster", "briar_wolf", 38)]
        [TestCase("Wolves_at_the_Palisade", "briar_wolf", 38)]
        [TestCase("Trophies_for_Doubters", "thistle_boar", 22)]
        [TestCase("Cores_in_the_Ash", "ash_stalker", 11)]
        [TestCase("Redwater/redwater_b2", "flint_wolf", 21)]
        [TestCase("Redwater/redwater_c4", "flint_wolf", 16)]
        [TestCase("Redwater/redwater_f1", "furnace_stalker", 22)]
        public void HuntMarkersAndCreditRespectTheLocalPack(string path, string population, int count)
        {
            var quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/" + path + ".asset");
            var objective = quest.Objectives.First(o => o.IsScopedKill || o.RequiredCreature);
            var actor = new GameObject("Regional quest test");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var state = new MMOQuestRuntimeState(quest);
                log.RestoreState(new[] { state }, null, null);
                var targets = enemies.Where(e => e.Definition.PopulationId == population
                    && (!objective.IsScopedKill || objective.IncludesSpawn(e.SpawnId))).ToArray();
                Assert.AreEqual(count, targets.Length);
                var markers = MMOQuestMapMarkerProvider.BuildTrackedQuestMarkers(log);
                if (path == "Redwater/redwater_c4")
                    Assert.AreEqual(1, markers.Count(m => m.Label == "Patrol camp"));
                CollectionAssert.AreEquivalent(targets.Select(e => e.transform.position),
                    markers.Where(m => m.MarkerType == MMOMapMarkerType.QuestCreatureArea
                        && m.Label == objective.Summary).Select(m => m.WorldPosition));
                if (population == "furnace_stalker")
                {
                    Assert.AreEqual(4, objective.RequiredCount);
                    CollectionAssert.AreEquivalent(targets.Select(e => e.SpawnId), objective.EligibleSpawnIds);
                    var outsider = enemies.First(e => e.Definition.PopulationId == "ash_stalker");
                    Assert.IsFalse(log.RecordCreatureKilled(outsider.Definition, outsider.name, false, outsider.SpawnId));
                    foreach (var e in targets.GroupBy(e => e.Definition.Level).SelectMany(g => g.Take(2)))
                        Assert.IsTrue(log.RecordCreatureKilled(e.Definition, e.name, false, e.SpawnId));
                    Assert.AreEqual(4, state.GetProgress(0));
                }
                if (objective.RequiredItem != null)
                    CollectionAssert.AreEquivalent(targets, enemies.Where(e => objective.MatchesLootSource(e, quest)));
                if (path == "Wolves_at_the_Palisade")
                {
                    var other = enemies.First(e => e.Definition.PopulationId == "flint_wolf");
                    Assert.IsFalse(log.RecordCreatureKilled(other.Definition, other.name, false, other.SpawnId));
                    foreach (var level in new[] { 2, 3 })
                    {
                        var wolf = targets.First(e => e.Definition.Level == level);
                        Assert.IsTrue(log.RecordCreatureKilled(wolf.Definition, wolf.name, level == 3, wolf.SpawnId));
                    }
                    Assert.AreEqual(2, state.GetProgress(0));
                }
            }
            finally { Object.DestroyImmediate(actor); }
        }
    }
}
