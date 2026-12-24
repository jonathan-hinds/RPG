using System.Linq;
using NUnit.Framework;
using RPGClone.Crafting;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOWildLootTests
    {
        [Test]
        public void EquipmentAndReagentsAreAvailableThroughBothCatalogsAndEnemyLoot()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var items = realm.items.Where(i => AssetDatabase.GetAssetPath(i).Contains("/Items/WildLoot/")).ToArray();
            var gear = items.Where(i => i.IsEquipment).ToArray();
            Assert.AreEqual(15, gear.Length);
            Assert.AreEqual(3, gear.GroupBy(i => i.ArmorWeight).Count(g => g.Count() == 5));
            Assert.GreaterOrEqual(gear.Count(i => i.StatBonuses.SpellPower > 0), 3);
            Assert.GreaterOrEqual(gear.Count(i => i.StatBonuses.HealingPower > i.StatBonuses.SpellPower), 3);
            Assert.AreEqual(15, items.Count(i => i.ItemType == MMOItemType.Trash && i.Quality == MMOItemQuality.Poor));
            Assert.AreEqual(8, items.Count(i => i.ItemType == MMOItemType.Material && i.Quality == MMOItemQuality.Common));
            Assert.AreEqual(4, MMOProfession.Cooking.recipes.Count(r => r.ingredients.Any(p => items.Contains(p.item))));
            var enemies = AssetDatabase.FindAssets("t:MMOEnemyDefinition", new[] {"Assets/_Project/Configs/Enemies", "Assets/Characters/Cinderhook"})
                .Select(id => AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(e => e.LootTable).ToList();
            var linen = realm.FindItem("highland_linen");
            Assert.AreSame(linen, catalog.FindById("highland_linen"));
            Assert.AreEqual(MMOItemType.Material, linen.ItemType);
            Assert.IsTrue(linen.Icon);
            foreach (var enemy in enemies)
            {
                var rolls = enemy.LootTable.Entries.Where(r => r.IncludesLevel(enemy.Level)).ToList();
                Assert.GreaterOrEqual(rolls.Count(r => r.Item.IsEquipment && r.Item.Quality == MMOItemQuality.Uncommon), 2, enemy.name);
                Assert.AreEqual(rolls.Count, rolls.Select(r => r.Item).Distinct().Count(), enemy.name);
                var skinnable = Resources.Load<MMOSkinningTable>("RPGClone/Professions/SkinningTable").wildlife.Contains(enemy);
                Assert.AreEqual(!skinnable, rolls.Any(r => r.Item.ItemType == MMOItemType.Currency), enemy.name);
                var cloth = rolls.SingleOrDefault(r => r.Item == linen);
                Assert.AreEqual(!skinnable, cloth != null, enemy.name);
                if (cloth == null) continue;
                Assert.IsNull(cloth.RequiredQuest);
                Assert.That(cloth.DropChance, Is.InRange(.2f, .5f));
                Assert.That(cloth.MaxQuantity, Is.InRange(1, 3));
            }
            foreach (var item in items)
            {
                Assert.IsTrue(item.Icon && catalog.FindById(item.ItemId) == item, item.name);
                Assert.IsTrue(enemies.Any(e => e.LootTable.Entries.Any(r => r.Item == item && r.DropChance > 0 && r.IncludesLevel(e.Level))), item.name);
                if (!item.IsEquipment) continue;
                var stats = item.StatBonuses;
                Assert.IsTrue(item.EquipmentVisual && item.RequiredLevel <= 12 && item.Quality == MMOItemQuality.Uncommon);
                Assert.IsTrue(realm.items.Any(i => !items.Contains(i) && i.EquipmentVisual == item.EquipmentVisual && i.Icon == item.Icon));
                Assert.LessOrEqual(new[] { stats.Strength, stats.Stamina, stats.Agility, stats.Intellect, stats.Spirit, stats.BaseAttackPower }.Count(v => v > 0), 2);
                Assert.IsTrue(stats.SpellDamage == 0 || stats.HealingPower == stats.SpellPower);
            }
        }

        [Test]
        public void EnemyLevelFiltersRollsAndScalesOnlyCurrency()
        {
            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var table = ScriptableObject.CreateInstance<MMOLootTable>();
            var state = Random.state;
            try
            {
                var restricted = new MMOLootTableEntry(content.FindItem("wild_tallow"), 1, 1, 1);
                restricted.SetEnemyLevels(7, 9);
                table.Configure(new[] {restricted, new MMOLootTableEntry(content.FindItem("copper"), 1, 1, 2)});
                for (int level = 1; level <= 12; level++)
                {
                    var loot = table.GenerateLoot(null, level);
                    Assert.AreEqual(level >= 7 && level <= 9 ? 2 : 1, loot.Count);
                    Assert.That(loot.Last().Quantity, Is.InRange(level, level * 2));
                    if (loot.Count == 2) Assert.AreEqual(1, loot.First().Quantity);
                }
            }
            finally
            {
                Random.state = state;
                Object.DestroyImmediate(table);
            }
        }
    }
}
