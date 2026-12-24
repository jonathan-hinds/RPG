using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOAlchemyTests
    {
        private GameObject player;
        private MMOProfession job;
        private MMOInventoryContainer bags;
        private MMOCharacterBuffController buffs;

        [SetUp]
        public void Setup()
        {
            job = MMOProfession.Alchemy;
            player = new GameObject("Apothecary");
            bags = player.AddComponent<MMOInventoryContainer>();
            buffs = player.AddComponent<MMOCharacterBuffController>();
        }

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(player);

        [Test]
        public void EverySkillHasABrewAndBothBuildCatalogsContainTheProducts()
        {
            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var catalog = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset");
            var herbs = Resources.Load<MMOGatheringCatalog>("RPGClone/HighlandResources").types
                .Where(t => t.profession == MMOProfession.Herbalism).Select(t => t.item).ToList();
            Assert.IsTrue(job.icon && !job.gathering && !job.secondary);
            Assert.AreEqual(75, job.cap);
            Assert.AreEqual(11, job.recipes.Select(r => r.output.Icon).Distinct().Count());
            for (int skill = 1; skill < job.cap; ++skill)
                Assert.IsTrue(job.recipes.Any(r => r.Chance(skill, job.cap) == 1), skill.ToString());
            foreach (var recipe in job.recipes)
            {
                Assert.AreEqual(0, recipe.Chance(75, 75));
                Assert.IsTrue(recipe.output.IsBrew && !recipe.output.RequiresStationary);
                Assert.AreEqual(recipe.Id, recipe.output.Icon.name);
                Assert.AreSame(recipe.output, content.FindItem(recipe.Id));
                Assert.AreSame(recipe.output, catalog.FindById(recipe.Id));
                Assert.IsTrue(recipe.ingredients.Any(p => herbs.Contains(p.item)));
                if (recipe.required == 1) Assert.AreEqual(1, recipe.ingredients.Single().quantity);
                bags.Clear();
                int index = 0;
                foreach (var part in recipe.ingredients)
                {
                    Assert.AreSame(part.item, content.FindItem(part.item.ItemId));
                    Assert.AreEqual(MMOItemType.Material, part.item.ItemType);
                    bags.SetSlot(index++, part.item, part.quantity);
                }
                Assert.IsTrue(recipe.TryMake(bags, true, out _));
                Assert.AreEqual(1, bags.CountItem(recipe.output));
                Assert.IsFalse(recipe.TryMake(bags, true, out _));
            }
            Assert.AreEqual(1, job.recipes.Count(r => r.output.RestoreHealthAmount > 0));
            Assert.AreEqual(1, job.recipes.Count(r => r.output.RestoreManaAmount > 0));
            Assert.AreEqual(75, job.Find("rosewell_potion").output.RestoreHealthAmount);
            Assert.AreEqual(60, job.Find("starwell_potion").output.RestoreManaAmount);
            Assert.AreEqual(12, job.Find("gale_potion").output.ConsumeDurationSeconds);
        }

        [Test]
        public void OathfireTrainerHasClearanceAndTeachesTwoStarters()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName("Experimental_ClassicInspiredWorld");
            if (scene.isLoaded)
            {
                Physics.SyncTransforms();
                var terrain = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Terrain>()).First();
                var point = MMOPatrolWorld.OathfireAlchemistLocation;
                point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                Assert.IsEmpty(Physics.OverlapCapsule(point + Vector3.up * .55f, point + Vector3.up * 1.62f,
                    .37f, ~0, QueryTriggerInteraction.Ignore).Where(c => !(c is TerrainCollider)).Select(c => c.name));
            }
            var npc = new GameObject("Velra", typeof(CapsuleCollider));
            npc.transform.SetParent(player.transform);
            var trainer = npc.AddComponent<MMOClassTrainerNpc>();
            trainer.ConfigureProfession("oathfire_alchemy", "Velra", job);
            player.AddComponent<MMOCurrencyWallet>().SetCopper(80);
            var craft = player.AddComponent<MMOCrafting>();
            Assert.AreEqual(10, trainer.Offers.Count);
            Assert.IsTrue(trainer.CanTrain(trainer.Offers[0], player, out _));
            Assert.IsTrue(craft.Learn(job, null, out _));
            Assert.AreEqual(1, craft.PrimaryCount);
            CollectionAssert.AreEquivalent(new[] { "rosewell_potion", "starwell_potion" }, craft.Get(job).recipes);
            Assert.IsFalse(craft.Learn(job, job.recipes[2], out _));
            craft.Get(job).skill = 10;
            Assert.IsTrue(craft.Learn(job, job.recipes[2], out _));
            var starflare = job.Find("starflare_elixir");
            Assert.AreEqual(60, starflare.trainingCopper);
            craft.Get(job).skill = 59;
            Assert.IsFalse(craft.CanLearn(job, starflare, out _));
            craft.Get(job).skill = 60;
            Assert.IsTrue(craft.Learn(job, starflare, out _));
        }

        [Test]
        public void SpellbookOpensAlchemyAndDisplaysInstantEffects()
        {
            var spells = player.AddComponent<MMOAbilitySystem>();
            var craft = player.AddComponent<MMOCrafting>();
            craft.Restore(new() { new MMOProfessionProgress { id = "alchemy", skill = 1,
                recipes = new() { "rosewell_potion", "starwell_potion" } } });
            var book = new GameObject("Book", typeof(RectTransform));
            book.transform.SetParent(player.transform);
            book.AddComponent<MMOSpellBookPresenter>().Configure(spells);
            book.GetComponentsInChildren<Text>(true).Single(t => t.text.StartsWith("Alchemy"))
                .GetComponentInParent<Button>().onClick.Invoke();
            var window = player.GetComponentInChildren<MMOCraftingPresenter>();
            window.Refresh();
            var labels = window.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
            Assert.IsTrue(labels.Any(t => t.Contains("75 health instantly")));
            Assert.IsFalse(labels.Any(t => t.Contains("Well Fed")));
        }

        [Test]
        public void ReplicatedElixirsStackByEffectAndStaleTimersCannotRestoreThem()
        {
            var stats = player.GetComponent<MMOCharacterIdentity>().Stats;
            int armor = stats.Armor, healing = stats.HealingPower;
            var snapshot = new MMOActivitySnapshot { sequence = 1, brews = new MMOBrewTimers() };
            foreach (var r in job.recipes.Where(r => r.output.BrewEffect != MMOBrewEffect.None))
                snapshot.brews.effects.Add(new() {itemId = r.Id, seconds = r.output.ConsumeDurationSeconds});
            buffs.ProjectBrews(JsonUtility.FromJson<MMOActivitySnapshot>(JsonUtility.ToJson(snapshot)), 1);
            Assert.AreEqual(9, buffs.ActiveBuffs.Count);
            Assert.AreEqual(2, buffs.MeleeRetaliationDamage);
            Assert.AreEqual(armor + 50, stats.Armor);
            Assert.AreEqual(healing + 20, stats.HealingPower, "Dawnsong and Starflare both boost healing.");
            Assert.AreEqual(1.1f, stats.AttackThreatMultiplier);
            Assert.AreEqual(1.5f, stats.MovementSpeedMultiplier);
            snapshot.sequence = 2;
            buffs.ProjectBrews(snapshot, 11);
            Assert.AreEqual(1.5f, stats.MovementSpeedMultiplier);
            Assert.AreEqual(8, buffs.ActiveBuffs.Count);
            snapshot.sequence = 3;
            buffs.ProjectBrews(snapshot, 13);
            Assert.AreEqual(1f, stats.MovementSpeedMultiplier);
            Assert.AreEqual(7, buffs.ActiveBuffs.Count);
            buffs.ProjectBrews(new MMOActivitySnapshot { sequence = 4 }, 0);
            buffs.ProjectBrews(snapshot, 0);
            Assert.IsEmpty(buffs.ActiveBuffs);
            Assert.AreEqual(0, buffs.MeleeRetaliationDamage);
            Assert.AreEqual(armor, stats.Armor);
            Assert.AreEqual(healing, stats.HealingPower);
            Assert.AreEqual(1, stats.AttackThreatMultiplier);
        }

        [Test]
        public void StarflareRefreshesSharedSpellPowerWithoutStackingAndExpiresAfterAnHour()
        {
            var item = job.Find("starflare_elixir").output;
            Assert.AreEqual(MMOConsumableType.Elixir, item.ConsumableType);
            Assert.AreEqual(3600, item.ConsumeDurationSeconds);
            Assert.AreEqual("+10 spell power for 60 min.", item.BrewDescription);
            var stats = player.GetComponent<MMOCharacterIdentity>().Stats;
            int power = stats.SpellPower, damage = stats.SpellDamage, healing = stats.HealingPower;
            var snapshot = new MMOActivitySnapshot { sequence = 1, brews = new() {
                effects = new() { new() { itemId = item.ItemId, seconds = item.ConsumeDurationSeconds } } } };
            buffs.ProjectBrews(snapshot, 3599);
            Assert.AreEqual(power + 10, stats.SpellPower);
            Assert.AreEqual(power, stats.BaseSpellPower);
            Assert.AreEqual(damage + 10, stats.SpellDamage);
            Assert.AreEqual(healing + 10, stats.HealingPower);
            snapshot.sequence++;
            buffs.ProjectBrews(snapshot, 0);
            Assert.AreEqual(3600, buffs.ActiveBuffs.Single().RemainingSeconds, .05f);
            Assert.AreEqual(power + 10, stats.SpellPower);
            snapshot.sequence++;
            buffs.ProjectBrews(snapshot, 3600);
            Assert.IsEmpty(buffs.ActiveBuffs);
            Assert.AreEqual(power, stats.SpellPower);
            Assert.AreEqual(damage, stats.SpellDamage);
            Assert.AreEqual(healing, stats.HealingPower);
        }

        [TestCase("bloodbloom_potion", 35, MMOBrewEffect.Thorns, 3600)]
        [TestCase("nightfall_potion", 45, MMOBrewEffect.Quickening, 10)]
        [TestCase("dawnfire_potion", 65, MMOBrewEffect.GuardianSpirit, 3600)]
        public void ReplacementsKeepTheirRecipeAndIcon(string id, int skill, MMOBrewEffect effect, int seconds)
        {
            var recipe = job.Find(id);
            Assert.AreEqual(skill, recipe.required);
            Assert.AreEqual(id, recipe.output.Icon.name);
            Assert.AreEqual(effect, recipe.output.BrewEffect);
            Assert.AreEqual(seconds, recipe.output.ConsumeDurationSeconds);
            Assert.AreEqual(effect == MMOBrewEffect.Quickening ? 120 : 3, recipe.output.CooldownSeconds);
        }

        private static MMOAbilityDefinition HealingBeam => AssetDatabase.LoadAssetAtPath<MMOAbilityDefinition>(
            "Assets/_Project/Configs/Abilities/Shaman_Healing_Beam.asset");

        [Test]
        public void QuickeningSpeedsSwingsAndCastsUntilExpiry()
        {
            var caster = player.GetComponent<MMOCharacterIdentity>();
            var spell = HealingBeam;
            float baseline = MMOCombatResolver.GetAttackSpeed(caster);
            var snapshot = new MMOActivitySnapshot { sequence = 1, brews = new() { potion = 120,
                effects = new() { new() { itemId = "nightfall_potion", seconds = 10 } } } };
            buffs.ProjectBrews(snapshot, 0);
            Assert.AreEqual(baseline / 1.15f, MMOCombatResolver.GetAttackSpeed(caster), .001f);
            Assert.AreEqual(2f / 1.15f, spell.CastTimeFor(caster), .001f);
            snapshot.sequence++;
            buffs.ProjectBrews(snapshot, 10);
            Assert.AreEqual(baseline, MMOCombatResolver.GetAttackSpeed(caster), .001f);
            Assert.AreEqual(spell.CastTimeSeconds, spell.CastTimeFor(caster));
            Assert.AreEqual(110, buffs.RemainingCooldown(job.Find("rosewell_potion").output), .05f);
        }

        [Test]
        public void GuardianShieldRefreshesWithoutStackingAndPreservesPartialAbsorption()
        {
            var ally = new GameObject("Ally");
            ally.transform.SetParent(player.transform);
            var recipient = ally.AddComponent<MMOCharacterBuffController>();
            ally.GetComponent<MMOCharacterIdentity>().Health.Configure(100, 100);
            buffs.ProjectBrews(new MMOActivitySnapshot { sequence = 1, brews = new() {
                effects = new() { new() { itemId = "dawnfire_potion", seconds = 3600 } } } }, 0);
            recipient.ApplyGuardianShieldFrom(buffs, HealingBeam);
            Assert.AreEqual(4, recipient.AbsorbGuardianDamage(4));
            Assert.AreEqual(6, recipient.ActiveBuffs.Single().ShieldPoints);
            recipient.ApplyGuardianShieldFrom(recipient, HealingBeam);
            Assert.AreEqual(6, recipient.ActiveBuffs.Single().ShieldPoints, "The shield alone cannot grant shields.");
            var saved = new MMOActivitySnapshot { sequence = 2, brews = recipient.CaptureBrews() };
            saved = JsonUtility.FromJson<MMOActivitySnapshot>(JsonUtility.ToJson(saved));
            Assert.AreEqual(6, recipient.AbsorbGuardianDamage(30));
            Assert.IsEmpty(recipient.ActiveBuffs);
            recipient.ProjectBrews(saved, 2);
            Assert.AreEqual(6, recipient.ActiveBuffs.Single().ShieldPoints);
            Assert.AreEqual(6, recipient.ActiveBuffs.Single().RemainingSeconds, .05);
            recipient.ApplyGuardianShieldFrom(buffs, HealingBeam);
            Assert.AreEqual(8, recipient.ActiveBuffs.Single().RemainingSeconds, .05);
            Assert.AreEqual(10, recipient.AbsorbGuardianDamage(30));
            recipient.ProjectBrews(saved, 0);
            Assert.IsEmpty(recipient.ActiveBuffs);
            buffs.ApplyGuardianShieldFrom(buffs, HealingBeam);
            Assert.AreEqual(2, buffs.ActiveBuffs.Count);
            Assert.AreEqual(10, buffs.AbsorbGuardianDamage(20));
            Assert.AreEqual("brew_GuardianSpirit", buffs.ActiveBuffs.Single().BuffId);
        }

        [Test]
        public void RegenerationPaysExactlyTwoPerCompletedInterval()
        {
            var buff = new MMOActiveBuff(new() { TickSeconds = 5, DurationSeconds = 3600 });
            Assert.AreEqual(0, buff.ConsumeRegeneration(4.9f));
            Assert.AreEqual(2, buff.ConsumeRegeneration(5));
            Assert.AreEqual(0, buff.ConsumeRegeneration(5));
            Assert.AreEqual(4, buff.ConsumeRegeneration(15));
            Assert.AreEqual(1434, buff.ConsumeRegeneration(3601));
        }

        [Test]
        public void BagAndActionBarShareThePotionSweepAndRespectNetworkAge()
        {
            var potion = job.Find("rosewell_potion").output;
            var mana = job.Find("starwell_potion").output;
            var elixir = job.Find("briar_elixir").output;
            var spells = player.AddComponent<MMOAbilitySystem>();
            var identity = player.GetComponent<MMOCharacterIdentity>();
            identity.Health.Configure(100, 100);
            Assert.IsFalse(buffs.CanDrinkBrew(potion, out _));
            identity.Health.SetCurrent(50);
            Assert.IsTrue(buffs.CanDrinkBrew(potion, out _));
            bags.SetSlot(0, potion, 2);
            bags.SetSlot(1, mana, 1);
            buffs.ProjectBrews(new MMOActivitySnapshot {sequence = 1, brews = new() { potion = 62, elixir = 1 }}, 2);
            Assert.IsFalse(buffs.CanDrinkBrew(potion, out _));
            Assert.AreEqual(60, buffs.RemainingCooldown(mana), .05);
            Assert.IsTrue(buffs.CanDrinkBrew(elixir, out _));
            var panel = new GameObject("Bag", typeof(RectTransform));
            panel.transform.SetParent(player.transform);
            panel.AddComponent<MMOInventoryPresenter>().Configure(bags);
            var bar = new GameObject("Bar", typeof(RectTransform));
            bar.transform.SetParent(player.transform);
            var slot = new MMOActionBarSlot();
            slot.SetItem(mana);
            bar.AddComponent<MMOActionBarPresenter>().Configure(spells, null, null, new[] {slot});
            var layers = new[] { panel.transform.Find("Slots/Inventory Slot 1/Slot Visual Layers"),
                bar.transform.Find("Action Slot 1/Slot Visual Layers") };
            foreach (var root in layers)
            {
                var sweep = root.Find("Cooldown Sweep").GetComponent<Image>();
                Assert.IsTrue(sweep.gameObject.activeSelf && sweep.sprite);
                Assert.AreEqual(Image.FillMethod.Radial360, sweep.fillMethod);
                Assert.IsFalse(sweep.fillClockwise);
                Assert.AreEqual(.5f, sweep.fillAmount, .001);
                Assert.AreEqual("60", root.Find("Cooldown Text").GetComponent<Text>().text);
            }
            buffs.ProjectBrews(new MMOActivitySnapshot {sequence = 2}, 0);
            panel.GetComponent<MMOInventoryPresenter>().RefreshNow();
            bar.GetComponent<MMOActionBarPresenter>().ApplySlots(new[] {slot});
            foreach (var root in layers) Assert.IsFalse(root.Find("Cooldown Sweep").gameObject.activeSelf);
        }
    }
}
