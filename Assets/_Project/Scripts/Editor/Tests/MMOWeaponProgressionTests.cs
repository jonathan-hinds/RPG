using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using UnityEditor;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOWeaponProgressionTests
    {
        GameObject actor;
        MMOCharacterIdentity identity;
        MMOCharacterEquipment equipment;
        MMOItemDefinition weapon;

        [SetUp]
        public void Setup()
        {
            actor = new GameObject("Weapon progression");
            identity = actor.AddComponent<MMOCharacterIdentity>();
            equipment = actor.AddComponent<MMOCharacterEquipment>();
            weapon = ScriptableObject.CreateInstance<MMOItemDefinition>();
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(weapon);
        }

        void Level(MMOPlayableClass job, int target)
        {
            const string root = "Assets/_Project/Configs/";
            actor.AddComponent<MMOCharacterCustomization>().Configure(default, job);
            identity.Configure(AssetDatabase.LoadAssetAtPath<MMOCharacterProfile>(root + $"Characters/Orc_{job}.asset"));
            var growth = AssetDatabase.LoadAssetAtPath<MMOLevelProgressionDefinition>(root + $"Progression/{job}_Level_Progression.asset");
            for (int level = 2; level <= target; ++level)
            {
                identity.SetLevel(level);
                identity.ApplyStatGrowth(growth.GetStatGainsForLevel(level), true);
            }
        }

        [TestCase(MMOPlayableClass.Warrior, 3, 120, 3.5f)]
        [TestCase(MMOPlayableClass.Warrior, 10, 250, 5.95f)]
        [TestCase(MMOPlayableClass.Shaman, 10, 235, 5.32f)]
        [TestCase(MMOPlayableClass.Mage, 10, 190, 4.69f)]
        public void HealthAndNaturalRecoveryFollowClassGrowth(MMOPlayableClass job, int level, int health, float rate)
        {
            Level(job, level);
            Assert.AreEqual(health, identity.Health.MaxValue);
            Assert.AreEqual(rate, identity.Stats.HealthRegenPerSecond, .001f);
        }

        [TestCase(MMOPlayableClass.Warrior, 4, 50, 140)]
        [TestCase(MMOPlayableClass.Warrior, 11, 85, 270)]
        [TestCase(MMOPlayableClass.Shaman, 4, 42, 135)]
        [TestCase(MMOPlayableClass.Shaman, 11, 63, 255)]
        public void OffensiveGrowthPreservesHealth(MMOPlayableClass job, int level, int ap, int hp)
        {
            Level(job, level);
            Assert.AreEqual(ap, identity.Stats.AttackPower);
            Assert.AreEqual(hp, identity.Health.MaxValue);
        }

        [TestCase(MMOPlayableClass.Warrior, 5)]
        [TestCase(MMOPlayableClass.Shaman, 3)]
        public void AttackPowerGrowsAtTheSameRateThroughTheLevelCap(MMOPlayableClass job, int gain)
        {
            Level(job, 1);
            var growth = AssetDatabase.LoadAssetAtPath<MMOLevelProgressionDefinition>(
                $"Assets/_Project/Configs/Progression/{job}_Level_Progression.asset");
            for (int level = 2; level <= growth.MaxLevel; ++level)
            {
                int before = identity.Stats.AttackPower;
                identity.SetLevel(level);
                identity.ApplyStatGrowth(growth.GetStatGainsForLevel(level), true);
                Assert.AreEqual(before + gain, identity.Stats.AttackPower, $"Level {level}");
            }
        }

        void Equip(float min, float max, float speed)
        {
            weapon.ConfigureWeapon("test_maul", "Test Maul", "", MMOItemQuality.Common,
                MMOWeaponType.TwoHandMace, min, max, speed, null, 1);
            Assert.IsTrue(equipment.TryEquip(weapon));
            actor.AddComponent<MMOWeaponSkillController>().SetSkillToCap(MMOWeaponType.TwoHandMace);
        }

        [TestCase(6, 10, 3.5f, 17, 22, 25)]
        [TestCase(12, 18, 3.5f, 21, 28, 29)]
        [TestCase(8, 16, 2.8f, 21, 28, 29)]
        public void BashRanksAndBleedUseListedDpsAndPreviewMatches(float min, float max, float speed, int firstRank, int bash, int bleed)
        {
            Level(MMOPlayableClass.Warrior, 11);
            Equip(min, max, speed);
            var book = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            void Check(MMOAbilityEffectDefinition effect, int expected)
            {
                Assert.AreEqual(expected, effect.CalculateAmount(identity));
                Assert.AreEqual(expected, effect.CalculateAmountRange(identity).Minimum);
                Assert.AreEqual(expected, effect.CalculateAmountRange(identity).Maximum);
            }
            Check(book.FindAbility("warrior_bash_rank2").Effects[0], bash);
            Check(book.FindAbility("warrior_gouge").Effects[1], bleed);
            Check(book.FindAbility("warrior_bash").Effects[0], firstRank);
        }

        [TestCase(8, 2f, 4.25f)]
        [TestCase(8, 3.5f, 4.25f)]
        [TestCase(11, 2f, 5.75f)]
        [TestCase(11, 2.4f, 5.75f)]
        [TestCase(11, 3.5f, 5.75f)]
        public void EmpowerDamagePerSecondIsStableAcrossSpeeds(int level, float speed, float expected)
        {
            Level(MMOPlayableClass.Shaman, level);
            Equip(6, 10, speed);
            var buff = actor.AddComponent<MMOCharacterBuffController>();
            var spell = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("shaman_empower_weapon");
            Assert.AreEqual(15 + 30 * level, identity.Mana.MaxValue);
            Assert.IsTrue(buff.ApplyTemporaryModifiers(spell, null));
            Assert.That(buff.CalculateMeleeAttackBonusDamage() / speed, Is.EqualTo(expected).Within(.5f / speed));
        }
    }
}
