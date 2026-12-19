using System.Linq;
using NUnit.Framework;
using RPGClone.Animation;
using UnityEditor;

namespace RPGClone.EditorTests
{
    public class MMORedwaterTests
    {
        [TestCase("Boar", 7, 9)]
        [TestCase("Wolf", 7, 9)]
        [TestCase("Orjin", 7, 9)]
        [TestCase("SunscaleOrjin", 7, 9)]
        [TestCase("Embercrest", 7, 8)]
        [TestCase("AshCanyonCreature", 9, 10)]
        [TestCase("BristlebackInvader", 9, 10)]
        public void InventoryIncludesStrongerRedwaterVariants(string creature, int first, int last)
        {
            var visual = AssetDatabase.LoadAssetAtPath<MMOCreatureVisualDefinition>(
                $"Assets/Characters/{creature}/{creature}_Visual.asset");
            var original = visual.DefaultEnemyDefinition;
            var previous = original;
            for (int level = first; level <= last; level++)
            {
                var variant = visual.MatchingEnemyDefinitions.Single(d => d.Level == level);
                Assert.AreSame(original.LootTable, variant.LootTable);
                Assert.AreSame(original.AutoAttackAbility, variant.AutoAttackAbility);
                if (previous.Level < level)
                {
                    var stats = variant.CharacterProfile.BaseStats;
                    var prior = previous.CharacterProfile.BaseStats;
                    Assert.Greater(variant.CharacterProfile.MaxHealth, previous.CharacterProfile.MaxHealth);
                    Assert.Greater(stats.Strength, prior.Strength);
                    Assert.Greater(stats.BaseAttackPower, prior.BaseAttackPower);
                    Assert.Greater(variant.ExperienceReward, previous.ExperienceReward);
                }
                previous = variant;
            }
        }
    }
}
