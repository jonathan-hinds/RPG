using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.CharacterSelection;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOCookingTests
    {
        private MMOProfession job;
        private MMORealmContent content;
        private GameObject player;
        private MMOInventoryContainer bags;
        private MMOCrafting craft;

        [SetUp]
        public void Setup()
        {
            job = MMOProfession.Cooking;
            content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            player = new GameObject("Cooking test");
            bags = player.AddComponent<MMOInventoryContainer>();
            player.AddComponent<MMOCurrencyWallet>().SetCopper(200);
            craft = player.AddComponent<MMOCrafting>();
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(player);

        [Test]
        public void EveryIngredientIsACommonMaterialAndEverySkillHasAPath()
        {
            Assert.That(job.icon, Is.Not.Null);
            Assert.That(job.cap, Is.EqualTo(75));
            Assert.That(job.recipes.Select(r => r.Id).Distinct().Count(), Is.EqualTo(13));
            Assert.That(job.recipes.Count(r => r.ingredients.Count > 1), Is.EqualTo(11));
            foreach (var r in job.recipes)
            {
                Assert.That(content.FindItem(r.Id), Is.SameAs(r.output));
                Assert.That(r.output.ConsumableType, Is.EqualTo(MMOConsumableType.Food));
                Assert.That(r.output.Icon, Is.Not.Null);
                Assert.That(r.output.ConsumeDurationSeconds, Is.GreaterThan(10));
                Assert.That(r.output.WellFedBonus, Is.Positive);
                StringAssert.Contains(r.output.MealBonusText, r.output.WellFedText);
                Assert.That(r.required, Is.LessThan(r.yellow));
                Assert.That(r.yellow, Is.LessThan(r.green));
                Assert.That(r.green, Is.LessThan(r.gray));
                Assert.AreEqual(0, r.Chance(75, job.cap));
                Assert.AreEqual(r.ingredients.Count, r.ingredients.Select(p => p.item).Distinct().Count());
                foreach (var part in r.ingredients)
                {
                    Assert.That(part.item.ItemType, Is.EqualTo(MMOItemType.Material));
                    Assert.That(part.item.Quality, Is.EqualTo(MMOItemQuality.Common));
                    Assert.That(part.item.Icon, Is.Not.Null);
                    Assert.That(content.FindItem(part.item.ItemId), Is.SameAs(part.item));
                }
            }
            for (int skill = 1; skill < job.cap; skill++)
                Assert.That(job.recipes.Any(r => r.Chance(skill, job.cap) == 1), Is.True, $"Skill {skill}");
        }

        [TestCase("Boar", "boar_meat")]
        [TestCase("Wolf", "wolf_meat")]
        [TestCase("Wolf", "dull_wolf_fang")]
        [TestCase("Embercrest", "embercrest_scale")]
        [TestCase("SunscaleOrjin", "sunscale_orjin_scale")]
        [TestCase("Orjin", "orjin_meat")]
        [TestCase("SunscaleOrjin", "orjin_meat")]
        [TestCase("Spiralhorn", "spiralhorn_meat")]
        [TestCase("RustmaneSpiralhorn", "spiralhorn_meat")]
        public void WildlifeDropsCookableMaterials(string animal, string id)
        {
            var table = AssetDatabase.LoadAssetAtPath<MMOLootTable>($"Assets/_Project/Configs/Loot/{animal}_Trash_Loot.asset");
            var drop = table.Entries.Single(e => e.Item == content.FindItem(id));
            Assert.That(drop.RequiredQuest, Is.Null);
            Assert.That(drop.DropChance, Is.GreaterThan(0));
            Assert.IsTrue(job.recipes.Any(r => r.ingredients.Any(p => p.item == drop.Item)));
        }

        [Test]
        public void BuyOnceAndRestoreThroughRealmCharacterState()
        {
            Assert.IsFalse(craft.CanLearn(job, job.recipes[2], out _));
            Assert.IsTrue(craft.Learn(job, null, out _));
            Assert.IsFalse(craft.Learn(job, null, out _));
            Assert.AreEqual(190, player.GetComponent<MMOCurrencyWallet>().Copper);
            Assert.AreEqual(2, craft.Get(job).recipes.Count);
            Assert.IsFalse(craft.Learn(job, job.recipes[2], out _));
            craft.Get(job).skill = 10;
            Assert.IsTrue(craft.Learn(job, job.recipes[2], out _));
            var state = new MMOCharacterSaveData { professions = craft.Progress, copper = 180 };
            var persistence = player.AddComponent<MMOCharacterPersistenceAgent>();
            persistence.ApplyRealmState(JsonUtility.FromJson<MMOCharacterSaveData>(JsonUtility.ToJson(state)), false);
            var captured = persistence.CaptureCurrentCharacterData();
            craft.Get(job).recipes.Clear();
            Assert.AreEqual(10, captured.professions.Single().skill);
            Assert.AreEqual(3, captured.professions.Single().recipes.Count);
            persistence.ApplyRealmState(new MMOCharacterSaveData(), false);
            Assert.IsNull(craft.Get(job));
        }

        [Test]
        public void NoPartialCraftAndSlotFreedByIngredientsIsUsable()
        {
            var recipe = job.Find("spiralhorn_jerky");
            bags.Resize(2);
            var meat = recipe.ingredients[0].item;
            var salt = recipe.ingredients[1].item;
            bags.SetSlot(0, meat, 3);
            Assert.IsFalse(recipe.TryMake(bags, true, out _));
            Assert.AreEqual(3, bags.CountItem(meat));
            bags.SetSlot(1, salt, 2);
            Assert.IsFalse(recipe.TryMake(bags, true, out _));
            Assert.AreEqual(3, bags.CountItem(meat));
            Assert.AreEqual(2, bags.CountItem(salt));
            bags.SetSlot(0, meat, 2);
            Assert.IsTrue(recipe.TryMake(bags, false, out _));
            Assert.AreEqual(2, bags.CountItem(meat));
            int changes = 0;
            bags.Changed += () => changes++;
            Assert.IsTrue(recipe.TryMake(bags, true, out _));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(0, bags.CountItem(meat));
            Assert.AreEqual(1, bags.CountItem(salt));
            Assert.AreEqual(1, bags.CountItem(recipe.output));
        }

        [Test]
        public void LongMealRequiredAndBoughtJerkyNeverQualifies()
        {
            var bought = content.FindItem("razorcrag_jerky");
            var cooked = job.recipes[0].output;
            var buffs = player.AddComponent<MMOCharacterBuffController>();
            var eating = buffs.ApplyBuff(new MMOBuffApplication { BuffId = "consumable_food", Meal = cooked, DurationSeconds = 15 });
            Assert.False(eating.CanGrantWellFed(9.99f));
            Assert.True(eating.CanGrantWellFed(10));
            buffs.RemoveBuff("consumable_food");
            Assert.IsNull(buffs.FindBuff("consumable_food"));
            Assert.IsNull(buffs.FindBuff("well_fed"));
            var jerky = buffs.ApplyBuff(new MMOBuffApplication { BuffId = "consumable_food", Meal = bought });
            Assert.False(jerky.CanGrantWellFed(10));
            Assert.False(MMOTooltipContentBuilder.BuildItem(bought).Lines.Any(l => l.Text.Contains("Well Fed")));
            Assert.True(MMOTooltipContentBuilder.BuildItem(cooked).Lines.Any(l => l.Text.Contains("Well Fed")));
        }

        [Test]
        public void FoodBuffReplacesAndRestoresStats()
        {
            var buffs = player.AddComponent<MMOCharacterBuffController>();
            var identity = player.GetComponent<MMOCharacterIdentity>();
            var stats = identity.Stats;
            int stamina = stats.Stamina, spirit = stats.Spirit, max = identity.Health.MaxValue;
            int armor = stats.Armor, agility = stats.Agility, spell = stats.SpellDamage;
            int healing = stats.HealingPower, attack = stats.AttackPower;
            float crit = stats.SpellCriticalStrikeChance;
            Assert.AreEqual(7, job.recipes.Select(r => r.output.MealEffect).Distinct().Count());
            foreach (var meal in job.recipes)
            {
                buffs.ProjectMeals(new MMOActivitySnapshot { wellFed = meal.Id, wellFedSeconds = 900 });
                int Bonus(MMOMealEffect effect) => meal.output.MealEffect == effect ? meal.output.WellFedBonus : 0;
                int baseBonus = Bonus(MMOMealEffect.StaminaAndSpirit);
                Assert.AreEqual(stamina + baseBonus, stats.Stamina);
                Assert.AreEqual(spirit + baseBonus, stats.Spirit);
                Assert.AreEqual(max + 10 * baseBonus, identity.Health.MaxValue);
                Assert.AreEqual(agility + Bonus(MMOMealEffect.Agility), stats.Agility);
                Assert.AreEqual(armor + Bonus(MMOMealEffect.Armor) + 2 * Bonus(MMOMealEffect.Agility), stats.Armor);
                Assert.AreEqual(attack + Bonus(MMOMealEffect.AttackPower), stats.AttackPower);
                Assert.AreEqual(spell + Bonus(MMOMealEffect.SpellPower), stats.SpellDamage);
                Assert.AreEqual(healing + Bonus(MMOMealEffect.HealingPower) + Bonus(MMOMealEffect.SpellPower), stats.HealingPower);
                Assert.AreEqual(crit + Bonus(MMOMealEffect.SpellCrit), stats.SpellCriticalStrikeChance, .001f);
                Assert.AreEqual(1, buffs.ActiveBuffs.Count);
            }
            buffs.ProjectMeals(new MMOActivitySnapshot());
            Assert.AreEqual(stamina, stats.Stamina);
            Assert.AreEqual(spirit, stats.Spirit);
            Assert.AreEqual(max, identity.Health.MaxValue);
        }

        [Test]
        public void WolfMeatStartsCookingAndRibsRequireHighlandWolves()
        {
            var broth = job.Find("wolf_broth");
            Assert.AreEqual(1, broth.required);
            Assert.AreEqual("wolf_meat", broth.ingredients.Single().item.ItemId);
            var wolves = AssetDatabase.LoadAssetAtPath<RPGClone.Animation.MMOCreatureVisualDefinition>(
                "Assets/Characters/Wolf/Wolf_Visual.asset").MatchingEnemyDefinitions;
            foreach (var wolf in wolves)
            {
                var ribs = wolf.LootTable.Entries.SingleOrDefault(e => e.Item == content.FindItem("wolf_ribs"));
                Assert.AreEqual(wolf.Level >= 7, ribs != null && ribs.DropChance > 0
                    && ribs.IncludesLevel(wolf.Level) && ribs.RequiredQuest == null, wolf.name);
            }
        }

        [Test]
        public void OathfireCookHasRoomAndOnlyTeachesCooking()
        {
            var point = MMOPatrolWorld.OathfireCookLocation;
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Experimental_ClassicInspiredWorld");
            if (scene.isLoaded)
            {
                Physics.SyncTransforms();
                var terrain = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Terrain>()).First();
                point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                var hits = Physics.OverlapCapsule(point + Vector3.up * .55f, point + Vector3.up * 1.62f,
                    .37f, ~0, QueryTriggerInteraction.Ignore);
                Assert.IsEmpty(hits.Where(c => !(c is TerrainCollider)).Select(c => c.name).ToArray());
            }
            var npc = new GameObject("Trainer test");
            try
            {
                npc.AddComponent<CapsuleCollider>();
                var trainer = npc.AddComponent<MMOClassTrainerNpc>();
                trainer.ConfigureProfession("test-cooking", "Cook", job);
                Assert.AreEqual(12, trainer.Offers.Count);
                Assert.IsTrue(trainer.Offers.All(o => o.Profession == job && !o.Ability));
                Assert.IsTrue(trainer.CanTrain(trainer.Offers[0], player, out _));
                Assert.IsFalse(trainer.CanTrain(trainer.Offers[1], player, out _));
            }
            finally { Object.DestroyImmediate(npc); }
        }

        [Test]
        public void FullRecipeListAndSixReagentsFitStandardWindow()
        {
            craft.Restore(new() { new MMOProfessionProgress { id = job.id, skill = job.cap,
                recipes = job.recipes.Select(r => r.Id).ToList() } });
            MMOCraftingPresenter.Open(player.transform, craft, job);
            var window = player.GetComponentInChildren<MMOCraftingPresenter>(true);
            window.Refresh();
            var root = window.GetComponent<MMOStandardWindow>().ContentRoot;
            root.Find("Recipes/Entries/oathfire_feast").GetComponent<Button>().onClick.Invoke();
            window.Refresh();
            Assert.AreEqual(13, job.recipes.Count(r => root.Find("Recipes/Entries/" + r.Id)));
            Assert.IsTrue(root.Find("Recipes").GetComponent<ScrollRect>().vertical);
            Assert.IsFalse(root.Find("Create").GetComponent<Button>().interactable);
            foreach (var part in job.recipes.Last().ingredients)
                Assert.IsNotNull(root.Find(part.item.DisplayName).GetComponent<MMOItemTooltipTrigger>());
            Assert.IsTrue(root.Find("Rock Salt").GetComponent<Image>().raycastTarget);
            foreach (RectTransform child in root)
            {
                Assert.LessOrEqual(child.anchoredPosition.x + child.rect.width, root.rect.width + .1f, child.name);
                Assert.LessOrEqual(-child.anchoredPosition.y + child.rect.height, root.rect.height + .1f, child.name);
            }
        }
    }
}
