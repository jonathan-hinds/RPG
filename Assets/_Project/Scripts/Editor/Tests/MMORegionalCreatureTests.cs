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
        [TestCase("Break_the_Ash_Line", "ash_stalker", 11)]
        [TestCase("Break_the_First_Wave", "bristleback_invader", 24)]
        [TestCase("Bristleback_Pressure", "bristleback", 22)]
        [TestCase("Redwater/redwater_a1", "embercrest", 20)]
        [TestCase("Redwater/redwater_a2", "reed_orjin", 43)]
        [TestCase("Redwater/redwater_b2", "flint_wolf", 47)]
        [TestCase("Redwater/redwater_b4", "sunscale_orjin", 22)]
        [TestCase("Redwater/redwater_c1", "ironhide_boar", 56)]
        [TestCase("Redwater/redwater_c4", "flint_wolf", 47)]
        [TestCase("Redwater/redwater_d1", "cinderhook_outrunner", 26)]
        [TestCase("Redwater/redwater_d1", "cinderhook_mystic", 10, 1)]
        [TestCase("Redwater/redwater_e1", "bristleback_lancer", 5)]
        [TestCase("Redwater/redwater_e3", "flint_wolf,reed_orjin,sunscale_orjin", 112)]
        [TestCase("Redwater/redwater_f1", "furnace_stalker", 22)]
        [TestCase("Redwater/redwater_f3", "sunscale_orjin", 22)]
        [TestCase("Redwater/redwater_g1", "cinderhook_mystic", 10)]
        [TestCase("Redwater/redwater_g1", "cinderhook_roadman", 6, 1)]
        [TestCase("Sailwatch/sailwatch_03", "sicklefur_wolf", 10)]
        [TestCase("Sailwatch/sailwatch_03", "marrow_wolf", 10, 1)]
        [TestCase("Sailwatch/sailwatch_03", "whistling_wolf", 10, 2)]
        [TestCase("Sailwatch/sailwatch_05", "sailcloth_embercrest", 12)]
        [TestCase("Sailwatch/sailwatch_09", "knuckle_trog", 10)]
        [TestCase("Sailwatch/sailwatch_13", "redoubt_bristleback", 10)]
        [TestCase("Sailwatch/sailwatch_16", "cinderhook_factor,cinderhook_glasskeeper", 14)]
        [TestCase("Sailwatch/sailwatch_20", "vault_invader,vault_lancer", 14)]
        public void HuntMarkersAndCreditCoverWholePopulations(string path, string population, int count, int index = 0)
        {
            var quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/" + path + ".asset");
            var objective = quest.Objectives[index];
            var actor = new GameObject("Regional quest test");
            try
            {
                var log = actor.AddComponent<MMOQuestLog>();
                var state = new MMOQuestRuntimeState(quest);
                log.RestoreState(new[] { state }, null, null);
                var populations = population.Split(',');
                var targets = enemies.Where(e => populations.Contains(e.Definition.PopulationId)).ToArray();
                Assert.AreEqual(count, targets.Length);
                var markers = MMOQuestMapMarkerProvider.BuildTrackedQuestMarkers(log);
                if (path == "Redwater/redwater_c4")
                    Assert.AreEqual(1, markers.Count(m => m.Label == "Patrol camp"));
                CollectionAssert.AreEquivalent(targets.Select(e => e.transform.position),
                    markers.Where(m => m.MarkerType == MMOMapMarkerType.QuestCreatureArea
                        && m.Label == objective.Summary).Select(m => m.WorldPosition));
                if (objective.RequiredItem != null)
                    CollectionAssert.AreEquivalent(targets, enemies.Where(e => objective.MatchesLootSource(e, quest)));
                if (objective.ObjectiveType != MMOQuestObjectiveType.KillCreature) return;

                foreach (var definition in enemies.Select(e => e.Definition).Distinct())
                    Assert.AreEqual(populations.Contains(definition.PopulationId),
                        objective.MatchesKillPopulation(definition), definition.name);
                var variants = targets.Select(e => e.Definition).Distinct().ToArray();
                for (int i = 0; i < objective.RequiredCount; i++)
                {
                    var variant = variants[i % variants.Length];
                    Assert.IsTrue(log.HasIncompleteKillObjective(variant));
                    Assert.IsTrue(log.RecordCreatureKilled(variant, i % 2 == 1));
                }
                Assert.AreEqual(objective.RequiredCount, state.GetProgress(index));
                Assert.IsFalse(log.RecordCreatureKilled(variants[0]));
                Assert.AreEqual(quest.Objectives.Count == 1, log.IsReadyToTurnIn(state));
                for (int other = 0; other < quest.Objectives.Count; other++)
                    if (index != other) Assert.Zero(state.GetProgress(other));
            }
            finally { Object.DestroyImmediate(actor); }
        }
    }
}
