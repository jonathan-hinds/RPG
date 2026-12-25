using System.Linq;
using NUnit.Framework;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOLeatherworkingTests
    {
        [Test]
        public void ApprenticeCanTrainAndCraftEveryPatternUsingRealmItems()
        {
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var starter = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            var job = MMOProfession.FindProfession("leatherworking");
            Assert.IsTrue(job && job.icon && !job.secondary && !job.gathering);
            Assert.AreEqual(75, job.cap);
            Assert.AreEqual(20, job.recipes.Select(r => r.Id).Distinct().Count());
            Assert.AreEqual(20, job.recipes.Count);
            for (int skill = 1; skill < job.cap; skill++)
                Assert.IsTrue(job.recipes.Any(r => r.Chance(skill, job.cap) == 1), $"No orange recipe at {skill}");
            var player = new GameObject("Leatherworker");
            try
            {
                var bags = player.AddComponent<MMOInventoryContainer>();
                var crafting = player.AddComponent<MMOCrafting>();
                player.AddComponent<MMOCurrencyWallet>().SetCopper(2000);
                Assert.IsTrue(crafting.Learn(job, null, out var error), error);
                var progress = crafting.Get(job);
                Assert.AreEqual(1, progress.skill);
                CollectionAssert.AreEquivalent(new[] { "light_leather", "rawcord_gloves" }, progress.recipes);
                var leather = job.Find("light_leather");
                Assert.AreEqual(3, leather.ingredients.Single().quantity);
                Assert.AreSame(realm.FindItem("leather_scraps"), leather.ingredients.Single().item);
                var last = job.recipes.Single(r => r.required == 75);
                Assert.IsFalse(crafting.Learn(job, last, out _));
                var exclusive = MMOProfession.Enchanting.recipes.SelectMany(r => r.ingredients).Select(p => p.item).ToHashSet();
                bags.Resize(30);
                foreach (var recipe in job.recipes.OrderBy(r => r.required))
                {
                    progress.skill = recipe.required;
                    if (!progress.recipes.Contains(recipe.Id))
                        Assert.IsTrue(crafting.Learn(job, recipe, out error), error);
                    Assert.AreSame(realm.FindItem(recipe.Id), recipe.output);
                    Assert.AreSame(recipe.output, starter.FindById(recipe.Id), recipe.Id);
                    Assert.IsTrue(recipe.Icon);
                    Assert.AreEqual(0, recipe.Chance(job.cap, job.cap));
                    Assert.That(recipe.ingredients.Count, Is.InRange(1, 4));
                    Assert.IsFalse(recipe.TryMake(bags, true, out _));
                    foreach (var part in recipe.ingredients)
                    {
                        Assert.IsFalse(exclusive.Contains(part.item));
                        Assert.AreSame(realm.FindItem(part.item.ItemId), part.item);
                        Assert.IsTrue(bags.TryAddItem(part.item, part.quantity, out _));
                    }
                    Assert.IsTrue(recipe.TryMake(bags, false, out error), error);
                    Assert.AreEqual(1, recipe.Available(bags));
                    Assert.IsTrue(recipe.TryMake(bags, true, out error), error);
                    Assert.AreEqual(1, bags.CountItem(recipe.output));
                    foreach (var part in recipe.ingredients) Assert.AreEqual(0, bags.CountItem(part.item));
                    bags.SetSlot(0, null, 0);
                }
                crafting.Restore(MMOProfessionProgress.Copy(crafting.Progress));
                Assert.AreEqual(20, crafting.Get(job).recipes.Count);
                Assert.AreEqual(75, crafting.Get(job).skill);
            }
            finally { Object.DestroyImmediate(player); }
        }

        [Test]
        public void PatternBookGroupsGearAndShowsRequirements()
        {
            var job = MMOProfession.Leatherworking;
            var player = new GameObject("Leatherworker");
            try
            {
                player.AddComponent<MMOInventoryContainer>();
                var craft = player.AddComponent<MMOCrafting>();
                craft.Restore(new() { new MMOProfessionProgress { id = job.id, skill = job.cap,
                    recipes = job.recipes.Select(r => r.Id).ToList() } });
                MMOCraftingPresenter.Open(player.transform, craft, job);
                var window = player.GetComponentInChildren<MMOCraftingPresenter>(true);
                window.Refresh();
                var root = window.GetComponent<MMOStandardWindow>().ContentRoot;
                var list = root.Find("Recipes/Entries");
                var headers = list.GetComponentsInChildren<Text>().Select(t => t.text);
                foreach (string category in new[] { "Materials", "Chest", "Gloves", "Pants", "Boots", "Cloaks" })
                    Assert.AreEqual(1, headers.Count(h => h == category), category);
                foreach (var recipe in job.recipes) Assert.IsNotNull(list.Find(recipe.Id));
                var last = job.recipes.Single(r => r.required == 75);
                list.Find(last.Id).GetComponent<Button>().onClick.Invoke();
                window.Refresh();
                foreach (var part in last.ingredients)
                    Assert.IsNotNull(root.Find(part.item.DisplayName).GetComponent<MMOItemTooltipTrigger>());
                var labels = root.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                Assert.IsTrue(labels.Any(t => t.Contains("Level 12") && t.Contains("Chest")));
                Assert.IsFalse(labels.Any(t => t.Contains("Well Fed")));
            }
            finally { Object.DestroyImmediate(player); }
        }

        [Test]
        public void LeatherworkingOffersDistinctLeatherCutsAndRoleChoices()
        {
            var job = MMOProfession.Leatherworking;
            var gear = job.recipes.Where(r => r.output.IsEquipment).ToArray();
            Assert.AreEqual(19, gear.Length);
            Assert.AreEqual(19, gear.Select(r => r.Icon).Distinct().Count());
            Assert.AreEqual(19, gear.Select(r => r.output.EquipmentVisual.DiffuseTexture).Distinct().Count());
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var groups = gear.GroupBy(r => r.output.EquipmentSlot).ToArray();
            Assert.AreEqual(5, groups.Length);
            foreach (var group in groups)
            {
                Assert.AreEqual(1, group.Select(r => r.category).Distinct().Count());
                Assert.IsTrue(group.Any(r => r.output.StatBonuses.SpellPower > 0));
                Assert.IsTrue(group.Any(r => r.output.StatBonuses.HealingPower > r.output.StatBonuses.SpellPower));
                Assert.IsTrue(group.Any(r => r.output.StatBonuses.Strength > 0 || r.output.StatBonuses.Agility > 0));
                if (group.Key == MMOEquipmentSlotType.Back)
                    Assert.IsTrue(group.Any(r => r.output.StatBonuses.Stamina > 0 && r.output.StatBonuses.BaseArmor > 0));
                else
                    Assert.AreEqual(group.Count(), group.Select(r => r.output.EquipmentVisual.ModelPrefab).Distinct().Count());
                foreach (var r in group)
                {
                    var item = r.output;
                    Assert.AreEqual(group.Key == MMOEquipmentSlotType.Back ? MMOArmorWeight.Cloth : MMOArmorWeight.Leather, item.ArmorWeight);
                    Assert.That(item.RequiredLevel, Is.InRange(5, 12));
                    var s = item.StatBonuses;
                    Assert.LessOrEqual(new[] {s.Stamina, s.Strength, s.Agility, s.Intellect, s.Spirit, s.BaseAttackPower}
                        .Count(value => value != 0), 2);
                    Assert.IsFalse(realm.items.Any(other => other && other != item && other.IsEquipment
                        && other.EquipmentSlot == item.EquipmentSlot && other.ArmorWeight == item.ArmorWeight
                        && other.StatBonuses.Strength == s.Strength && other.StatBonuses.Agility == s.Agility
                        && other.StatBonuses.Spirit == s.Spirit && other.StatBonuses.Stamina == s.Stamina
                        && other.StatBonuses.Intellect == s.Intellect && other.StatBonuses.HealingPower == s.HealingPower
                        && other.StatBonuses.SpellPower == s.SpellPower && other.StatBonuses.BaseArmor == s.BaseArmor
                        && other.StatBonuses.BaseAttackPower == s.BaseAttackPower), item.DisplayName);
                    Assert.IsTrue(r.ingredients.Any(p => p.item.ItemId == "coarse_thread"));
                    Assert.IsTrue(r.ingredients.Any(p => p.item.ItemId == "light_leather"));
                }
            }
        }
    }
}
