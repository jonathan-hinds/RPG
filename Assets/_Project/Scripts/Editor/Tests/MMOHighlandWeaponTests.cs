using System.Linq;
using NUnit.Framework;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Vendors;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOHighlandWeaponTests
    {
        MMORealmContent realm;
        [SetUp]
        public void Setup() => realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");

        [Test]
        public void FortyWeaponsHaveBuildReferencesAndDistinctSources()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            var enemies = AssetDatabase.FindAssets("t:MMOEnemyDefinition", new[] {"Assets/_Project/Configs/Enemies", "Assets/Characters/Cinderhook"})
                .Select(id => AssetDatabase.LoadAssetAtPath<MMOEnemyDefinition>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(e => e.LootTable).ToList();
            var shop = MMOPatrolWorld.WeaponStock(realm);
            Assert.AreEqual(10, shop.Select(e => e.Item).Distinct().Count());
            var gear = realm.items.Where(i => AssetDatabase.GetAssetPath(i).Contains("/Items/HighlandWeapons/")).ToArray();
            Assert.AreEqual(40, gear.Length);
            CollectionAssert.AreEqual(Enumerable.Range(1, 12), gear.Select(i => i.RequiredLevel).Distinct().OrderBy(level => level));
            Assert.IsTrue(gear.Any(i => i.StatBonuses.SpellPower > 0));
            Assert.IsTrue(gear.Any(i => i.StatBonuses.HealingPower > i.StatBonuses.SpellPower));
            foreach (var item in gear)
            {
                var stats = item.StatBonuses;
                int primary = new[] { stats.Stamina, stats.Strength, stats.Agility, stats.Intellect, stats.Spirit }.Count(v => v > 0);
                Assert.LessOrEqual(primary, 2, item.name);
                Assert.IsFalse(item.IsWand);
                Assert.IsTrue(item.Icon && item.EquipmentVisual && item.EquipmentVisual.ModelPrefab
                    && item.EquipmentVisual.StowedModelPrefab, item.name);
                Assert.AreSame(item, realm.FindItem(item.ItemId));
                Assert.AreSame(item, catalog.FindById(item.ItemId));
                var sources = enemies.Where(e => e.LootTable.Entries.Any(r => r.Item == item &&
                    r.IncludesLevel(e.Level) && r.DropChance > 0 && !r.RequiredQuest)).ToArray();
                var sale = shop.SingleOrDefault(e => e.Item == item);
                if (sale != null)
                {
                    Assert.IsEmpty(sources);
                    Assert.AreEqual(item.WeaponType == MMOWeaponType.Staff ? MMOItemQuality.Uncommon : MMOItemQuality.Common,
                        item.Quality, item.name);
                    Assert.Greater(sale.PriceCopper, item.VendorValueCopper);
                    Assert.AreSame(item.AsVendorPurchase(), catalog.FindById(item.ItemId + "~v~"));
                }
                else
                {
                    Assert.IsNotEmpty(sources, item.name);
                    foreach (var population in sources.GroupBy(e => e.PopulationId))
                        Assert.IsTrue(population.Any(e => e.Level == item.RequiredLevel), item.name);
                    Assert.AreEqual(MMOItemQuality.Uncommon, item.Quality);
                }
            }
            var types = gear.GroupBy(i => i.WeaponType).ToArray();
            Assert.AreEqual(6, types.Length);
            foreach (var group in types)
            {
                Assert.AreEqual(group.Key == MMOWeaponType.Staff ? 2 : 4, group.Select(i => i.EquipmentVisual).Distinct().Count());
                var drops = group.Where(i => !shop.Any(e => e.Item == i)).OrderBy(i => i.RequiredLevel).ToArray();
                CollectionAssert.AreEqual(new[]{5,7,8,9,10}, drops.Select(i => i.RequiredLevel));
                var values = drops.Select(i => i.IsShield ? i.StatBonuses.Armor : i.WeaponDps).ToArray();
                Assert.That(values, Is.Ordered.Ascending);
                Assert.IsTrue(shop.Any(e => e.Item.WeaponType == group.Key));
            }
        }

        [Test]
        public void StaffSwapRemovesHealingAndAppliesSpellPower()
        {
            var go = new GameObject("Shaman");
            try
            {
                go.AddComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Shaman);
                var actor = go.GetComponent<MMOCharacterIdentity>() ?? go.AddComponent<MMOCharacterIdentity>();
                actor.Configure(AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>("Assets/_Project/Configs/Characters/Orc_Shaman.asset"));
                actor.SetLevel(11);
                var equipment = go.AddComponent<MMOCharacterEquipment>();
                int healing = actor.Stats.HealingPower;
                int damage = actor.Stats.SpellDamage;
                Assert.IsTrue(equipment.TryEquip(realm.FindItem("whisperwind_staff")));
                Assert.AreEqual(healing + 3, actor.Stats.HealingPower);
                Assert.AreEqual(damage, actor.Stats.SpellDamage);
                Assert.IsTrue(equipment.TryEquip(realm.FindItem("hearthkeepers_staff").AsVendorPurchase()));
                Assert.AreEqual(healing + 1, actor.Stats.HealingPower);
                Assert.AreEqual(damage + 1, actor.Stats.SpellDamage);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PurchaseChecksFundsAndVendorVariantRoundTrips()
        {
            var seller = new GameObject("Merchant", typeof(CapsuleCollider));
            var buyer = new GameObject("Buyer");
            try
            {
                var vendor = seller.AddComponent<MMOVendorNpc>();
                vendor.Configure("oathfire_weapon_merchant", "Runa Ironhand", "Weapons Merchant", MMOPatrolWorld.WeaponStock(realm), true);
                var bag = buyer.AddComponent<MMOInventoryContainer>();
                bag.Resize(12);
                var wallet = buyer.AddComponent<MMOCurrencyWallet>();
                foreach (var entry in vendor.Stock)
                {
                    wallet.SetCopper(entry.PriceCopper - 1);
                    Assert.IsFalse(vendor.TryBuy(entry, bag, wallet));
                    Assert.AreEqual(entry.PriceCopper - 1, wallet.Copper);
                    wallet.AddCopper(1);
                    Assert.IsTrue(vendor.TryBuy(entry, bag, wallet));
                    Assert.AreEqual(0, wallet.Copper);
                    Assert.AreEqual(1, bag.CountItem(realm.FindItem(entry.Item.ItemId + "~v~")));
                }
            }
            finally
            {
                Object.DestroyImmediate(buyer);
                Object.DestroyImmediate(seller);
            }
        }

        [Test]
        public void MaulUpgradeImprovesSwingAtEqualWeaponSkill()
        {
            var go = new GameObject("Warrior");
            try
            {
                var actor = go.AddComponent<MMOCharacterIdentity>();
                actor.Configure(AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>("Assets/_Project/Configs/Characters/Orc_Warrior.asset"));
                var growth = AssetDatabase.LoadAssetAtPath<MMOLevelProgressionDefinition>("Assets/_Project/Configs/Progression/Warrior_Level_Progression.asset");
                var equipment = go.AddComponent<MMOCharacterEquipment>();
                var maul = realm.FindItem("bellfoundry_maul");
                for (int level = 2; level <= 11; level++)
                {
                    actor.SetLevel(level);
                    actor.ApplyStatGrowth(growth.GetStatGainsForLevel(level), true);
                    Assert.AreEqual(level >= 10, equipment.CanEquip(maul));
                }
                var skill = go.AddComponent<MMOWeaponSkillController>();
                skill.SetSkillToCap(maul.WeaponType);
                var auto = realm.FindAbility("auto_attack").Effects[0];
                Assert.IsTrue(equipment.TryEquip(realm.FindItem("cleavers_stone_maul")));
                var old = MMOCombatResolver.CalculateWeaponDamageRange(actor, auto);
                Assert.IsTrue(equipment.TryEquip(maul));
                var next = MMOCombatResolver.CalculateWeaponDamageRange(actor, auto);
                Assert.AreEqual(16, (next.Minimum + next.Maximum - old.Minimum - old.Maximum) / 2f);
                Assert.IsTrue(equipment.TryEquip(realm.FindItem("barracks_maul").AsVendorPurchase()));
                var fallback = MMOCombatResolver.CalculateWeaponDamageRange(actor, auto);
                Assert.That(fallback.Minimum + fallback.Maximum,
                    Is.InRange(old.Minimum + old.Maximum + 1, next.Minimum + next.Maximum - 1));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
