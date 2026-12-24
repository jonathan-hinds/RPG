using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.CharacterSelection;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.PlayerInteraction;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOEnchantingTests
    {
        private GameObject player;
        private MMOProfession job;
        private MMOInventoryContainer bags;
        private MMORealmContent content;
        private MMOCharacterEquipment equipment;
        private MMOCharacterIdentity hero;

        [SetUp]
        public void Setup()
        {
            job = MMOProfession.Enchanting;
            player = new GameObject("Enchanter");
            bags = player.AddComponent<MMOInventoryContainer>();
            hero = player.AddComponent<MMOCharacterIdentity>();
            hero.SetLevel(10);
            equipment = player.AddComponent<MMOCharacterEquipment>();
            content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(player);

        [Test]
        public void ProjectingAnEnchantPublishesOneOutfitAndKeepsItsVisualIdentity()
        {
            var boots = content.items.First(i => i.IsEquipment && i.EquipmentSlot == MMOEquipmentSlotType.Feet && equipment.CanEquip(i));
            var chest = content.items.First(i => i.IsEquipment && i.EquipmentSlot == MMOEquipmentSlotType.Chest && equipment.CanEquip(i));
            var enchanted = boots.WithEnchant(job.Find("boots_movement"));
            Assert.NotNull(enchanted);
            var visuals = player.AddComponent<RPGClone.Player.MMOPlayerEquipmentVisuals>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(RPGClone.Player.MMOPlayerEquipmentVisuals).GetField("equipment", flags).SetValue(visuals, equipment);
            object Signature() => visuals.GetType().GetMethod("CalculateEquipmentSignature", flags).Invoke(visuals, null);
            var restore = equipment.GetType().GetMethod("RestoreOutfit", flags);
            restore.Invoke(equipment, new object[] { new[] { boots, chest } });
            var before = Signature();
            int changes = 0;
            equipment.Changed += _ => changes++;
            restore.Invoke(equipment, new object[] { new[] { enchanted, chest } });
            Assert.AreEqual(1, changes);
            Assert.AreEqual(before, Signature());
            Assert.AreSame(enchanted, equipment.GetEquippedItem(boots.EquipmentSlot));
            restore.Invoke(equipment, new object[] { new[] { enchanted } });
            Assert.AreNotEqual(before, Signature());
        }

        [Test]
        public void TrainerAndSpellbook()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Experimental_ClassicInspiredWorld");
            if (scene.isLoaded)
            {
                Physics.SyncTransforms();
                var terrain = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Terrain>()).First();
                var point = MMOPatrolWorld.OathfireEnchanterLocation;
                point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                Assert.IsEmpty(Physics.OverlapCapsule(point + Vector3.up * .55f, point + Vector3.up * 1.62f,
                    .37f, ~0, QueryTriggerInteraction.Ignore).Where(c => !(c is TerrainCollider)).Select(c => c.name));
            }
            var npc = new GameObject("Ilyra", typeof(CapsuleCollider));
            npc.transform.SetParent(player.transform);
            var trainer = npc.AddComponent<MMOClassTrainerNpc>();
            trainer.ConfigureProfession("oathfire_enchanting", "Ilyra", job);
            player.AddComponent<MMOCurrencyWallet>().SetCopper(20);
            var craft = player.AddComponent<MMOCrafting>();
            Assert.AreEqual(26, trainer.Offers.Count);
            Assert.IsTrue(trainer.CanTrain(trainer.Offers[0], player, out _));
            Assert.IsTrue(craft.Learn(job, null, out _));
            Assert.AreEqual(1, craft.PrimaryCount);
            Assert.AreEqual(6, craft.Get(job).recipes.Count);
            Assert.IsFalse(craft.Learn(job, job.Find("shield_stamina"), out _));
            craft.Get(job).skill = 5;
            Assert.IsTrue(craft.Learn(job, job.Find("shield_stamina"), out _));
            var canvas = new GameObject("Canvas", typeof(Canvas));
            canvas.transform.SetParent(player.transform);
            var book = new GameObject("Book", typeof(RectTransform));
            book.transform.SetParent(canvas.transform);
            book.AddComponent<MMOSpellBookPresenter>().Configure(player.AddComponent<MMOAbilitySystem>());
            var labels = book.GetComponentsInChildren<Text>(true);
            Assert.IsTrue(labels.Any(t => t.text.StartsWith("Enchanting")));
            var button = labels.Single(t => t.text == "Disenchant").GetComponentInParent<Button>();
            Assert.NotNull(button.GetComponent<MMOProfessionDrag>());
            button.onClick.Invoke();
            Assert.IsNull(player.GetComponentInChildren<MMOCraftingPresenter>());
            Assert.NotNull(player.GetComponentInChildren<MMOEnchantTarget>());
        }

        [Test]
        public void CatalogAndProgression()
        {
            Assert.AreEqual(75, job.cap);
            var enchants = job.recipes.Where(r => r.effect != MMOEnchantEffect.None).ToList();
            Assert.AreEqual(27, enchants.Count);
            Assert.AreEqual(27, enchants.Select(r => (r.category, r.effect)).Distinct().Count());
            Assert.AreEqual(31, job.recipes.Select(r => r.Id).Distinct().Count());
            foreach (var recipe in job.recipes)
            {
                Assert.IsTrue(recipe.Icon);
                if (recipe.effect != MMOEnchantEffect.None)
                    Assert.IsTrue(content.items.Any(i => MMOEnchanting.Fits(recipe, i)), recipe.Id);
                Assert.Zero(recipe.Chance(75, 75));
                foreach (var p in recipe.ingredients) Assert.AreSame(p.item, content.FindItem(p.item.ItemId));
                if (recipe.Targeted) Assert.IsFalse(recipe.TryMake(bags, true, out _));
                else Assert.Zero(recipe.Chance(1, 75));
            }
            for (int level = 1; level < 75; ++level)
                Assert.IsTrue(job.recipes.Any(r => r.effect != MMOEnchantEffect.None && r.Chance(level, 75) == 1));
            Assert.AreEqual(.65f, job.Find("disenchant").Chance(16, 75));
            Assert.AreEqual(.25f, job.Find("disenchant").Chance(26, 75));
            Assert.Zero(job.Find("disenchant").Chance(36, 75));
        }

        [TestCase("head_intellect", "Wand", MMOEnchantEffect.Intellect, 1, 8, "glimmer_dust:1")]
        [TestCase("neck_spirit", "Boots", MMOEnchantEffect.Spirit, 1, 12, "glimmer_dust:1")]
        [TestCase("shoulders_strength", "Gloves", MMOEnchantEffect.AttackPower, 4, 16, "glimmer_dust:1,imprint_fortitude:1")]
        [TestCase("back_agility", "1H Weapon", MMOEnchantEffect.HealingPower, 3, 20, "glimmer_dust:1,imprint_wisdom:1")]
        [TestCase("wrists_stamina", "Chest", MMOEnchantEffect.Armor, 24, 23, "glimmer_dust:2,imprint_fortitude:1")]
        [TestCase("waist_stamina", "Boots", MMOEnchantEffect.Stamina, 2, 26, "glimmer_dust:2")]
        [TestCase("ring_spirit", "Shield", MMOEnchantEffect.BlockChance, 2, 32, "glimmer_dust:2,imprint_fortitude:2")]
        [TestCase("trinket_intellect", "Pants", MMOEnchantEffect.Mana, 2, 35, "glimmer_dust:2,imprint_wisdom:1")]
        [TestCase("shirt_spirit", "2H Weapon", MMOEnchantEffect.SpellPower, 3, 40, "glimmer_dust:2,imprint_wisdom:2")]
        [TestCase("tabard_stamina", "2H Weapon", MMOEnchantEffect.MeleeCrit, 2, 50, "glimmer_dust:3,imprint_curiosity:2,small_prism_shard:1")]
        public void ReassignedLessonWorksOnCurrentGear(string savedId, string category, MMOEnchantEffect effect,
            int magnitude, int skill, string cost)
        {
            var recipe = job.Find(savedId);
            Assert.NotNull(recipe);
            Assert.AreEqual(category, recipe.category);
            Assert.AreEqual(effect, recipe.effect);
            Assert.AreEqual(magnitude, recipe.magnitude);
            Assert.AreEqual(skill, recipe.required);
            Assert.AreEqual(skill, recipe.trainingCopper);
            Assert.AreEqual(cost, string.Join(",", recipe.ingredients.Select(p => $"{p.item.ItemId}:{p.quantity}")));

            var gear = content.items.First(i => i.IsEquipment && MMOEnchanting.Category(i) == category);
            bags.SetSlot(0, gear, 1);
            int slot = 1;
            foreach (var ingredient in recipe.ingredients)
                bags.SetSlot(slot++, ingredient.item, ingredient.quantity);
            Assert.IsTrue(MMOEnchanting.Finish(bags, recipe, 0, gear.ItemId, false, out var result, out _), result);
            var enchanted = bags.GetSlot(0).Item;
            Assert.AreSame(recipe, enchanted.Enchantment);
            Assert.AreSame(enchanted, content.FindItem(gear.ItemId + "~d~" + savedId));
            foreach (var ingredient in recipe.ingredients)
                Assert.Zero(bags.CountItem(ingredient.item));

            var stats = enchanted.StatBonuses;
            var before = gear.StatBonuses;
            float change = effect switch
            {
                MMOEnchantEffect.Intellect => stats.Intellect - before.Intellect,
                MMOEnchantEffect.Spirit => stats.Spirit - before.Spirit,
                MMOEnchantEffect.AttackPower => stats.BaseAttackPower - before.BaseAttackPower,
                MMOEnchantEffect.HealingPower => stats.HealingPower - before.HealingPower,
                MMOEnchantEffect.Armor => stats.BaseArmor - before.BaseArmor,
                MMOEnchantEffect.Stamina => stats.Stamina - before.Stamina,
                MMOEnchantEffect.BlockChance => stats.BlockChanceBonus - before.BlockChanceBonus,
                MMOEnchantEffect.Mana => stats.ManaPerFive - before.ManaPerFive,
                MMOEnchantEffect.SpellPower => stats.BaseSpellPower - before.BaseSpellPower,
                MMOEnchantEffect.MeleeCrit => stats.CriticalStrikeChance - before.CriticalStrikeChance,
                _ => 0
            };
            Assert.AreEqual(magnitude, change, .001f);
            if (effect == MMOEnchantEffect.HealingPower)
                Assert.AreEqual(before.SpellDamage, stats.SpellDamage);
        }

        [TestCase("ring_spirit", "+2% Block Chance")]
        [TestCase("tabard_stamina", "+2% Melee Crit")]
        public void DefensiveAndMeleeChancesOnlyApplyWhileWorn(string id, string label)
        {
            var recipe = job.Find(id);
            Assert.AreEqual(label, recipe.effectText);
            var gear = content.items.First(i => MMOEnchanting.Fits(recipe, i) && equipment.CanEquip(i));
            var enchanted = gear.WithEnchant(recipe);
            Assert.IsTrue(equipment.TryEquip(gear));
            var tooltip = MMOTooltipContentBuilder.BuildComparison(enchanted, equipment);
            Assert.IsTrue(tooltip.Lines.Any(l => l.Text == label));
            float Bonus() => gear.IsShield ? hero.Stats.BlockChanceBonus : hero.Stats.CriticalStrikeChance;
            float baseline = Bonus();
            float spellCrit = hero.Stats.SpellCriticalStrikeChance;
            equipment.ClearEquipment();
            Assert.IsTrue(equipment.TryEquip(enchanted));
            Assert.AreEqual(baseline + 2, Bonus(), .001f);
            Assert.AreEqual(spellCrit, hero.Stats.SpellCriticalStrikeChance);
            equipment.ClearEquipment();
            Assert.IsTrue(equipment.TryEquip(gear));
            Assert.AreEqual(baseline, Bonus(), .001f);
        }

        [Test]
        public void ReplacementIsConfirmedAndAtomic()
        {
            var chest = content.items.First(i => i.IsEquipment && i.EquipmentSlot == MMOEquipmentSlotType.Chest);
            var dust = content.FindItem("glimmer_dust");
            var power = job.Find("chest_strength");
            var old = chest.WithEnchant(job.Find("chest_spirit"));
            bags.SetSlot(0, old, 1);
            bags.SetSlot(1, dust, 2);
            Assert.IsFalse(MMOEnchanting.Finish(bags, power, 0, old.ItemId, true, out _, out _));
            bags.SetSlot(2, content.FindItem("imprint_fortitude"), 1);
            Assert.IsFalse(MMOEnchanting.Finish(bags, power, 0, old.ItemId, false, out _, out _));
            Assert.IsFalse(MMOEnchanting.Finish(bags, power, 0, chest.ItemId, true, out _, out _));
            Assert.AreSame(old, bags.GetSlot(0).Item);
            Assert.AreEqual(2, bags.CountItem(dust));
            Assert.IsTrue(MMOEnchanting.Finish(bags, power, 0, old.ItemId, true, out _, out var gain));
            Assert.IsTrue(gain);
            Assert.AreEqual(1, bags.CountItem(dust));
            Assert.IsTrue(bags.GetSlot(2).IsEmpty);
            var result = bags.GetSlot(0).Item;
            Assert.AreEqual(chest.StatBonuses.Strength + 2, result.StatBonuses.Strength);
            Assert.AreEqual(chest.StatBonuses.Spirit, result.StatBonuses.Spirit);
            Assert.AreEqual(MMOEnchanting.Weights(chest), MMOEnchanting.Weights(result));
            Assert.IsNull(content.FindItem(chest.ItemId + "~d~wand_damage"));
        }

        [Test]
        public void ComparisonIncludesEnchantsAndDisplacedShield()
        {
            var boots = content.items.First(i => i.IsEquipment && i.EquipmentSlot == MMOEquipmentSlotType.Feet && equipment.CanEquip(i));
            Assert.IsNull(MMOTooltipContentBuilder.BuildComparison(boots, equipment));
            Assert.IsTrue(equipment.TryEquip(boots.WithEnchant(job.Find("boots_movement"))));
            var tooltip = MMOTooltipContentBuilder.BuildComparison(boots.WithEnchant(job.Find("boots_intellect")), equipment);
            Assert.IsTrue(tooltip.Lines.Any(l => l.Text == "+2 Intellect"));
            Assert.IsTrue(tooltip.Lines.Any(l => l.Text == "-2% Movement Speed"));

            var weapon = content.items.First(i => i.IsWeapon && !i.IsTwoHandedWeapon && equipment.CanEquip(i));
            var shield = content.items.First(i => i.IsShield && equipment.CanEquip(i));
            Assert.IsTrue(equipment.TryEquip(weapon));
            Assert.IsTrue(equipment.TryEquip(shield));
            var two = content.items.First(i => i.IsTwoHandedWeapon && equipment.CanEquip(i));
            var pair = MMOTooltipContentBuilder.BuildComparison(two, equipment);
            Assert.IsTrue(pair.Lines.Any(l => l.Text == shield.DisplayName));
            Assert.IsTrue(pair.Lines.Any(l => l.Text == weapon.DisplayName));
            Assert.IsTrue(pair.Lines.Any(l => l.Text == $"-{shield.ShieldBlockValue} Block"));
        }

        [Test]
        public void WornBonusesFollowItem()
        {
            var boots = content.items.First(i => i.IsEquipment && i.EquipmentSlot == MMOEquipmentSlotType.Feet && equipment.CanEquip(i));
            var speed = job.Find("boots_movement");
            Assert.IsTrue(equipment.TryEquip(boots));
            foreach (var part in speed.ingredients) bags.TryAddItem(part.item, part.quantity, out _);
            Assert.IsTrue(MMOEnchanting.Finish(bags, speed, ~(int)boots.EquipmentSlot, boots.ItemId, false, out _, out _));
            Assert.AreEqual(1.02f, hero.Stats.MovementSpeedMultiplier, .001f);
            Assert.IsTrue(equipment.TryUnequipToInventory(bags, boots.EquipmentSlot, 0));
            Assert.AreEqual(1, hero.Stats.MovementSpeedMultiplier);
            Assert.AreSame(speed, bags.GetSlot(0).Item.Enchantment);
            Assert.IsTrue(equipment.TryEquipFromInventory(bags, 0));
            Assert.AreEqual(1.02f, hero.Stats.MovementSpeedMultiplier, .001f);
        }

        [TestCase("wand_damage")]
        [TestCase("1hweapon_damage")]
        [TestCase("2hweapon_haste")]
        [TestCase("shield_mana")]
        public void WeaponEffects(string id)
        {
            var recipe = job.Find(id);
            var original = content.items.First(i => MMOEnchanting.Fits(recipe, i));
            var item = original.WithEnchant(recipe);
            Assert.AreSame(item, content.FindItem(item.ItemId));
            if (recipe.effect == MMOEnchantEffect.Mana) Assert.AreEqual(3, item.StatBonuses.ManaPerFive);
            else if (recipe.effect == MMOEnchantEffect.Haste) Assert.AreEqual(1.03f, item.StatBonuses.AttackSpeedMultiplier, .001f);
            else Assert.AreEqual(original.WeaponMaxDamage + 3, item.WeaponMaxDamage);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TradeRetainsOriginAndEnchant(bool vendor)
        {
            var gear = content.items.First(i => i.EquipmentSlot == MMOEquipmentSlotType.Chest && MMOEnchanting.CanDisenchant(i));
            var item = (vendor ? gear.AsVendorPurchase() : gear).WithEnchant(job.Find("chest_strength"));
            var giver = new MMOCharacterSaveData();
            giver.inventory.Add(new() { itemId = item.ItemId, quantity = 1 });
            var trade = new MMOTradeSessionSnapshot();
            trade.initiatorOffers.Add(new() { itemId = item.ItemId, quantity = 1 });
            Assert.IsTrue(MMOTradeTransaction.TryBuildSettlement(JsonUtility.FromJson<MMOCharacterSaveData>(JsonUtility.ToJson(giver)),
                new MMOCharacterSaveData(), trade, out _, out var received, out _, out _, out var reason), reason);
            var after = content.FindItem(received.Single(s => s.quantity == 1).itemId);
            Assert.AreSame(item, after);
            Assert.AreEqual(!vendor, MMOEnchanting.CanDisenchant(after));
        }

        [Test]
        public void SalvageAndLossyConversion()
        {
            var recipe = job.Find("disenchant");
            var item = content.items.First(i => i.IsEquipment && MMOEnchanting.CanDisenchant(i));
            bags.SetSlot(0, item, 1);
            Assert.IsFalse(MMOEnchanting.Finish(bags, recipe, 0, item.ItemId, false, out _, out _));
            Assert.IsTrue(MMOEnchanting.Finish(bags, recipe, 0, item.ItemId, true, out _, out var gain));
            Assert.IsTrue(gain);
            Assert.Positive(bags.CountItem(content.FindItem("glimmer_dust")));
            bags.Clear();
            var wisdom = content.FindItem("imprint_wisdom");
            bags.SetSlot(0, wisdom, 2);
            Assert.IsTrue(MMOEnchanting.Finish(bags, recipe, 0, wisdom.ItemId, true, out _, out gain));
            Assert.IsFalse(gain);
            Assert.AreEqual(1, bags.CountItem(wisdom));
            var residue = content.FindItem("imprint_residue");
            Assert.That(bags.CountItem(residue), Is.InRange(1, 2));
            var rebuild = job.Find("imprint_curiosity");
            Assert.IsFalse(rebuild.TryMake(bags, true, out _));
            bags.Clear();
            bags.SetSlot(0, residue, 3);
            Assert.IsTrue(rebuild.TryMake(bags, true, out _));
            Assert.AreEqual(1, bags.CountItem(rebuild.output));
            Assert.Zero(bags.CountItem(residue));
        }

        [Test]
        public void StrengthBiasLeavesOtherOutcomesPossible()
        {
            var gear = content.items.First(i => i.IsEquipment && i.StatBonuses.Strength > 0 && i.StatBonuses.Intellect == 0 && i.StatBonuses.Spirit == 0);
            var w = MMOEnchanting.Weights(gear);
            Assert.Greater(w.y, w.x);
            Assert.AreEqual("imprint_wisdom", MMOEnchanting.Imprint(w, 0));
            Assert.AreEqual("imprint_fortitude", MMOEnchanting.Imprint(w, (w.x + w.y / 2) / (w.x + w.y + w.z)));
            Assert.AreEqual("imprint_curiosity", MMOEnchanting.Imprint(w, .9999f));
        }
    }
}
