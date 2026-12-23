using System.Collections.Generic;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;

namespace RPGClone.Tests
{
    public sealed class MMOEquipmentStatIntegrationTests
    {
        private readonly List<Object> createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }

            createdObjects.Clear();
        }

        [Test]
        public void ConfigureProfile_UsesAuthoredResourceMaximumsWithoutDoubleCountingBaseStats()
        {
            MMOCharacterStats baseStats = CreateStats(15, 10, 8, 12, 10);
            MMOCharacterProfile profile = Track(ScriptableObject.CreateInstance<MMOCharacterProfile>());
            profile.Configure(
                "Profile Baseline",
                7,
                125,
                180,
                Color.white,
                newFaction: MMOEntityFaction.Player,
                newBaseStats: baseStats);

            GameObject character = CreateCharacter(MMOPlayableClass.Mage);
            MMOCharacterIdentity identity = character.GetComponent<MMOCharacterIdentity>();
            identity.Configure(profile);

            Assert.That(identity.Health.MaxValue, Is.EqualTo(125));
            Assert.That(identity.Mana.MaxValue, Is.EqualTo(180));
        }

        [Test]
        public void EquipAndUnequip_UpdatesResourceMaximumsAndPreservesCurrentPercent()
        {
            GameObject character = CreateCharacter(MMOPlayableClass.Mage);
            MMOCharacterIdentity identity = character.GetComponent<MMOCharacterIdentity>();
            identity.Configure(
                "Equipment Test",
                7,
                null,
                Color.white,
                MMOEntityFaction.Player,
                true,
                CreateStats(10, 5, 5, 10, 5),
                100,
                100);
            identity.Health.SetCurrent(50);
            identity.Mana.SetCurrent(50);

            MMOItemDefinition item = CreateArmor(
                "resource_test_vest",
                MMOEquipmentSlotType.Chest,
                MMOArmorWeight.Cloth,
                CreateStats(2, 0, 0, 2, 0));
            item.SetRequiredLevel(4);

            MMOCharacterEquipment equipment = character.GetComponent<MMOCharacterEquipment>();
            Assert.That(equipment.TryEquip(item), Is.True);
            Assert.That(identity.Stats.Stamina, Is.EqualTo(12));
            Assert.That(identity.Stats.Intellect, Is.EqualTo(12));
            Assert.That(identity.Health.MaxValue, Is.EqualTo(120));
            Assert.That(identity.Health.CurrentValue, Is.EqualTo(60));
            Assert.That(identity.Mana.MaxValue, Is.EqualTo(130));
            Assert.That(identity.Mana.CurrentValue, Is.EqualTo(65));

            equipment.ClearEquipment();
            Assert.That(identity.Stats.Stamina, Is.EqualTo(10));
            Assert.That(identity.Stats.Intellect, Is.EqualTo(10));
            Assert.That(identity.Health.MaxValue, Is.EqualTo(100));
            Assert.That(identity.Health.CurrentValue, Is.EqualTo(50));
            Assert.That(identity.Mana.MaxValue, Is.EqualTo(100));
            Assert.That(identity.Mana.CurrentValue, Is.EqualTo(50));
        }

        [Test]
        public void EquippingStatGains_PreservesActiveRuntimeModifiers()
        {
            MMOCharacterStats stats = CreateStats(0, 10, 0, 0, 0, attackPower: 5);
            stats.SetDerivedStatContext(MMOPlayableClass.Warrior);
            stats.SetRuntimeModifiers(10, 2f, 1f, 1f, 1f, 1f);

            Assert.That(stats.AttackPower, Is.EqualTo(70));

            stats.Add(CreateStats(0, 1, 0, 0, 0));
            Assert.That(stats.AttackPower, Is.EqualTo(74));

            stats.Subtract(CreateStats(0, 1, 0, 0, 0));
            Assert.That(stats.AttackPower, Is.EqualTo(70));
        }

        [Test]
        public void DerivedStats_ApplyClassicPrimaryStatContributions()
        {
            MMOCharacterStats stats = CreateStats(10, 10, 10, 10, 10, armor: 3, spellPower: 7);
            stats.SetDerivedStatContext(MMOPlayableClass.Warrior);

            Assert.That(stats.MaxHealthBonus, Is.EqualTo(100));
            Assert.That(stats.MaxManaBonus, Is.EqualTo(150));
            Assert.That(stats.AttackPower, Is.EqualTo(20));
            Assert.That(stats.Armor, Is.EqualTo(23));
            Assert.That(stats.SpellPower, Is.EqualTo(7));
            Assert.That(stats.CriticalStrikeChance, Is.GreaterThan(5f));
            Assert.That(stats.SpellCriticalStrikeChance, Is.GreaterThan(5f));
            Assert.That(stats.DodgeChance, Is.GreaterThan(3f));
            Assert.That(stats.HealthRegenPerSecond, Is.GreaterThan(0f));
            Assert.That(stats.ManaRegenPerSecond, Is.GreaterThan(0f));

            stats.SetDerivedStatContext(MMOPlayableClass.Mage);
            Assert.That(stats.AttackPower, Is.EqualTo(10));

            MMOCharacterStats moreIntellect = CreateStats(10, 10, 10, 20, 10, armor: 3, spellPower: 7);
            moreIntellect.SetDerivedStatContext(MMOPlayableClass.Mage);
            Assert.That(moreIntellect.SpellPower, Is.EqualTo(stats.SpellPower));
            Assert.That(moreIntellect.SpellCriticalStrikeChance, Is.GreaterThan(stats.SpellCriticalStrikeChance));
        }

        [TestCase("Orc_Mage")]
        [TestCase("Troll_Mage")]
        [TestCase("Orc_Shaman")]
        [TestCase("Troll_Shaman")]
        [TestCase("Orc_Warrior")]
        [TestCase("Troll_Warrior")]
        public void PlayableProfiles_HaveNoInnateSpellBonusesAtAnyLevel(string name)
        {
            var archetype = AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeDefinition>(
                $"Assets/_Project/Configs/Archetypes/{name}.asset");
            MMOCharacterStats stats = new();
            stats.CopyFrom(archetype.StartingProfile.BaseStats);
            for (int level = 1; level <= archetype.Progression.MaxLevel; level++)
            {
                if (level > 1)
                {
                    archetype.Progression.GetStatGainsForLevel(level).ApplyTo(stats);
                }

                Assert.That(stats.SpellDamage, Is.Zero, $"Damage at level {level}");
                Assert.That(stats.HealingPower, Is.Zero, $"Healing at level {level}");
            }
        }

        [Test]
        public void GearCombinesSharedAndSeparateBonusesBeforeApplyingSpellCoefficients()
        {
            GameObject character = CreateCharacter(MMOPlayableClass.Shaman);
            var caster = character.GetComponent<MMOCharacterIdentity>();
            var equipment = character.GetComponent<MMOCharacterEquipment>();
            var staff = Track(ScriptableObject.CreateInstance<MMOItemDefinition>());
            staff.ConfigureWeapon("test_staff", "Test Staff", "", MMOItemQuality.Uncommon,
                MMOWeaponType.Staff, 1f, 2f, 3f, CreateStats(0, 0, 0, 0, 0, spellPower: 18), 0);
            var split = CreateStats(0, 0, 0, 0, 0);
            split.AddValues(0, 0, 0, 0, 0, 0, 0, 0, 0f, 0f, healingPowerBonus: 40, spellDamageBonus: 13);
            var robe = CreateArmor("test_robe", MMOEquipmentSlotType.Chest, MMOArmorWeight.Cloth, split);
            MMOAbilityEffectDefinition damage = new();
            damage.Configure(MMOAbilityEffectType.Damage, MMOAbilityAmountSource.SpellPower, MMODamageSchool.Fire, 24f, 0.85f);
            MMOAbilityEffectDefinition heal = new();
            heal.Configure(MMOAbilityEffectType.Heal, MMOAbilityAmountSource.SpellPower, MMODamageSchool.Holy, 30f, 0.8f);

            Assert.That(equipment.TryEquip(staff), Is.True);
            Assert.That(caster.Stats.SpellDamage, Is.EqualTo(18));
            Assert.That(caster.Stats.HealingPower, Is.EqualTo(18));
            Assert.That(equipment.TryEquip(robe), Is.True);
            Assert.That(caster.Stats.SpellDamage, Is.EqualTo(31));
            Assert.That(caster.Stats.HealingPower, Is.EqualTo(58));
            Assert.That(damage.CalculateAmount(caster), Is.EqualTo(50));
            Assert.That(heal.CalculateAmount(caster), Is.EqualTo(76));
            Assert.That(MMOTooltipContentBuilder.BuildAbilityEffectSummary(null, damage, caster), Is.EqualTo("Deals 50 Fire damage."));
            Assert.That(MMOTooltipContentBuilder.BuildAbilityEffectSummary(null, heal, caster), Is.EqualTo("Heals 76 health."));

            equipment.ClearEquipment();
            Assert.That(damage.CalculateAmount(caster), Is.EqualTo(24));
            Assert.That(heal.CalculateAmount(caster), Is.EqualTo(30));
        }

        [Test]
        public void CanEquip_RejectsItemsAboveCharacterLevel()
        {
            GameObject character = CreateCharacter(MMOPlayableClass.Mage);
            MMOCharacterIdentity identity = character.GetComponent<MMOCharacterIdentity>();
            identity.Configure(
                "Level Test",
                4,
                null,
                Color.white,
                MMOEntityFaction.Player,
                true,
                CreateStats(10, 5, 5, 10, 5),
                100,
                100);

            MMOItemDefinition item = CreateArmor(
                "level_test_vest",
                MMOEquipmentSlotType.Chest,
                MMOArmorWeight.Cloth,
                CreateStats(1, 0, 0, 1, 0));
            item.SetRequiredLevel(5);

            Assert.That(character.GetComponent<MMOCharacterEquipment>().CanEquip(item), Is.False);
        }

        [TestCase(0, 1, 0f)]
        [TestCase(485, 1, 0.5f)]
        [TestCase(825, 5, 0.5f)]
        [TestCase(1250, 10, 0.5f)]
        [TestCase(5500, 60, 0.5f)]
        [TestCase(16500, 60, 0.75f)]
        [TestCase(50000, 60, 0.75f)]
        public void ArmorUsesAttackerLevelAndCapsAtSeventyFivePercent(int armor, int level, float expected)
        {
            Assert.That(MMOCombatResolver.ArmorReduction(armor, level), Is.EqualTo(expected).Within(0.00001f));
        }

        [Test]
        public void PhysicalHitsUseSourceLevelAndCarryFractionsButSpellsBleedsAndReplayBypassArmor()
        {
            var attacker = Track(new GameObject("Attacker")).AddComponent<MMOCombatant>();
            attacker.Identity.Configure("Attacker", 5, null, Color.white, MMOEntityFaction.Hostile, true,
                CreateStats(0, 0, 0, 0, 0), 100, 0);
            var defender = CreateCharacter(MMOPlayableClass.Warrior).AddComponent<MMOCombatant>();
            defender.Identity.Configure("Defender", 10, null, Color.white, MMOEntityFaction.Player, true,
                CreateStats(0, 0, 0, 0, 0, armor: 825), 500, 0);

            for (int i = 0; i < 10; i++)
                defender.ApplyDamage(attacker, null, 5, false, false);
            Assert.That(defender.Identity.Health.CurrentValue, Is.EqualTo(475));
            defender.ApplyDamage(attacker, null, 40, true, false);
            Assert.That(defender.Identity.Health.CurrentValue, Is.EqualTo(435));
            defender.ApplyDamage(attacker, null, 40, false, false, MMODamageSchool.Nature);
            defender.ApplyDamage(attacker, null, 40, false, false, periodic: true);
            defender.ApplyResolvedDamage(attacker, null, 40, false, false);
            Assert.That(defender.Identity.Health.CurrentValue, Is.EqualTo(315));
        }

        [Test]
        public void VendorSetsHaveDistinctProtectionAndLeaveRoomForOtherDefenses()
        {
            var totals = new int[3];
            var pieces = new int[3];
            foreach (string guid in AssetDatabase.FindAssets("t:MMOItemDefinition", new[] { "Assets/_Project/Equipment/Armor" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<MMOItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (!item.ItemId.StartsWith("cinderweave_") && !item.ItemId.StartsWith("wolfpelt_")
                    && !item.ItemId.StartsWith("bonebreaker_")) continue;
                totals[(int)item.ArmorWeight] += item.StatBonuses.BaseArmor;
                pieces[(int)item.ArmorWeight]++;
            }

            CollectionAssert.AreEqual(new[] { 4, 4, 4 }, pieces);
            CollectionAssert.AreEqual(new[] { 47, 127, 249 }, totals);
            Assert.That(MMOCombatResolver.ArmorReduction(totals[2] + 57 + 60, 5), Is.InRange(0.30f, 0.31f));
        }

        private GameObject CreateCharacter(MMOPlayableClass characterClass)
        {
            GameObject character = Track(new GameObject("Equipment Stat Test Character"));
            character.AddComponent<MMOCharacterCustomization>().Configure(MMOPlayableRace.Orc, characterClass);
            character.AddComponent<MMOCharacterIdentity>();
            character.AddComponent<MMOCharacterEquipment>().EnsureDefaultSlots();
            return character;
        }

        private MMOItemDefinition CreateArmor(
            string itemId,
            MMOEquipmentSlotType slot,
            MMOArmorWeight armorWeight,
            MMOCharacterStats stats)
        {
            MMOItemDefinition item = Track(ScriptableObject.CreateInstance<MMOItemDefinition>());
            item.ConfigureEquipment(
                itemId,
                itemId,
                string.Empty,
                MMOItemQuality.Uncommon,
                slot,
                armorWeight,
                stats,
                0);
            return item;
        }

        private static MMOCharacterStats CreateStats(
            int stamina,
            int strength,
            int agility,
            int intellect,
            int spirit,
            int armor = 0,
            int attackPower = 0,
            int spellPower = 0)
        {
            MMOCharacterStats stats = new();
            stats.Configure(
                stamina,
                strength,
                agility,
                intellect,
                spirit,
                armor,
                attackPower,
                spellPower,
                0f,
                0f,
                2f,
                3f);
            return stats;
        }

        private T Track<T>(T value) where T : Object
        {
            createdObjects.Add(value);
            return value;
        }
    }
}
