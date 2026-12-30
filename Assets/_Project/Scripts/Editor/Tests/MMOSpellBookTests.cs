using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Crafting;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RPGClone.EditorTests
{
    public sealed class MMOSpellBookTests
    {
        private GameObject player;
        private MMOAbilitySystem spells;
        private MMOCharacterCustomization character;
        private MMOAbilityCatalog catalog;
        private MMOSpellBookPresenter book;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<MMOAbilityCatalog>(
                "Assets/_Project/Configs/Abilities/Starter_Ability_Catalog.asset");
            player = new GameObject("Spellbook test");
            character = player.AddComponent<MMOCharacterCustomization>();
            spells = player.AddComponent<MMOAbilitySystem>();
            var window = Object.Instantiate(Resources.Load<GameObject>("RPGClone/UI/Windows/SpellbookWindow"), player.transform);
            book = window.AddComponent<MMOSpellBookPresenter>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(player);

        private Button[] Tabs => book.GetComponent<MMOStandardWindow>().FindRect("Spellbook Tabs")
            .GetComponentsInChildren<Button>(true);

        private string[] Entries => book.GetComponentsInChildren<MMOSpellBookAbilityView>(true)
            .Select(view => view.transform.Find("Name").GetComponent<Text>().text).ToArray();

        [TestCase(MMOPlayableClass.Warrior, "Guardian", "warrior_bash warrior_bash_rank2 warrior_protective_stance warrior_thunderclap warrior_challenge warrior_brace warrior_shield_reprisal")]
        [TestCase(MMOPlayableClass.Warrior, "Berzerking", "warrior_gouge warrior_berzerkitis")]
        [TestCase(MMOPlayableClass.Warrior, "Strategist", "warrior_charge warrior_press_the_attack")]
        [TestCase(MMOPlayableClass.Mage, "Arcanic", "mage_arcane_missile mage_mage_armor mage_petrify")]
        [TestCase(MMOPlayableClass.Mage, "Frozen", "mage_frostbolt mage_frost_wave")]
        [TestCase(MMOPlayableClass.Mage, "Molten", "mage_fireball mage_fireball_rank2 mage_fire_blast mage_flamestrike mage_molten_armor")]
        [TestCase(MMOPlayableClass.Shaman, "Earth's Healing", "shaman_healing_beam shaman_water_shield")]
        [TestCase(MMOPlayableClass.Shaman, "Earth's Shattering", "shaman_empower_weapon")]
        [TestCase(MMOPlayableClass.Shaman, "Earth's Manifestation", "shaman_lightning_bolt shaman_frost_shock shaman_earthquake shaman_wilds_skin_totem shaman_oceans_current_totem shaman_volcanic_roar_totem shaman_winged_grace_totem")]
        public void ClassTabShowsOnlyItsKnownSpells(MMOPlayableClass type, string tab, string ids)
        {
            character.Configure(MMOPlayableRace.Orc, type);
            var expected = ids.Split(' ').Select(catalog.FindById).ToList();
            Assert.That(expected, Has.None.Null);
            var known = catalog.Abilities.Where(a => a.AbilityId.StartsWith(type.ToString().ToLowerInvariant() + "_")
                || a.AbilityId is "auto_attack" or "orc_blood_fury" or "track_herbs").ToArray();
            if (tab == "Earth's Healing")
                expected.AddRange(known.Where(a => !expected.Contains(a) && a.AbilityId.StartsWith("shaman_")
                    && a.Effects.Any(e => e.EffectType == MMOAbilityEffectType.Heal)));
            spells.ReplaceKnownAbilities(known);
            player.AddComponent<MMOCrafting>().Restore(new()
            {
                new MMOProfessionProgress { id = "enchanting", skill = 1, recipes = new() { "disenchant" } }
            });
            book.Configure(spells);
            Assert.AreEqual(4, Tabs.Length);
            Assert.AreEqual("General", Tabs[0].name);
            Assert.That(Entries, Does.Contain("Auto Attack"));
            Assert.That(Entries, Does.Contain("Blood Fury"));
            Assert.That(Entries, Does.Contain("Track Herbs"));
            if (type == MMOPlayableClass.Mage) Assert.That(Entries, Does.Contain("Shoot"));
            Assert.AreEqual(2, book.GetComponentsInChildren<MMOProfessionDrag>(true).Length);

            Tabs.Single(b => b.name == tab).onClick.Invoke();
            Assert.IsEmpty(book.GetComponentsInChildren<MMOProfessionDrag>(true));
            CollectionAssert.AreEquivalent(expected.Select(a => a.DisplayName), Entries);
            CollectionAssert.AreEqual(known, spells.KnownAbilities);
        }

        [Test]
        public void NewHealAppearsOnSelectedEmptyTabEvenWhenKnownCountIsUnchanged()
        {
            character.Configure(MMOPlayableRace.Troll, MMOPlayableClass.Shaman);
            spells.LearnAbility(catalog.FindById("shaman_lightning_bolt"));
            book.Configure(spells);
            Tabs[1].onClick.Invoke();
            var empty = book.GetComponent<MMOStandardWindow>().FindText("Empty");
            Assert.IsTrue(empty.gameObject.activeSelf);
            var heal = ScriptableObject.CreateInstance<MMOAbilityDefinition>();
            try
            {
                var effect = new MMOAbilityEffectDefinition();
                effect.Configure(MMOAbilityEffectType.Heal, MMOAbilityAmountSource.SpellPower, MMODamageSchool.Nature, 1, 1);
                heal.Configure("shaman_test", "New Heal", "", MMOAbilityTargetType.Friendly, false, false, 25, 0, 0, new[] { effect });
                spells.ReplaceKnownAbilities(new[] { heal });
                typeof(MMOSpellBookPresenter).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(book, null);
                Assert.IsFalse(empty.gameObject.activeSelf);
                CollectionAssert.AreEqual(new[] { "New Heal" }, Entries);
            }
            finally { Object.DestroyImmediate(heal); }
        }

        [Test]
        public void ReopeningKeepsTheTabUntilTheClassChanges()
        {
            character.Configure(MMOPlayableRace.Orc, MMOPlayableClass.Mage);
            spells.LearnAbility(catalog.FindById("mage_frostbolt"));
            book.Configure(spells);
            Tabs.Single(b => b.name == "Frozen").onClick.Invoke();
            book.Toggle();
            book.Toggle();
            CollectionAssert.AreEqual(new[] { "Frostbolt" }, Entries);

            character.Configure(MMOPlayableRace.Orc, MMOPlayableClass.Warrior);
            spells.ReplaceKnownAbilities(new[] { catalog.FindById("auto_attack"), catalog.FindById("warrior_bash") });
            book.Configure(spells);
            CollectionAssert.AreEqual(new[] { "General", "Guardian", "Berzerking", "Strategist" }, Tabs.Select(b => b.name));
            CollectionAssert.AreEqual(new[] { "Auto Attack" }, Entries);
        }
    }
}
