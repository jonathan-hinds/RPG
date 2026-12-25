using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOMoltenArmorTests
    {
        GameObject mage;
        MMOCharacterIdentity caster;
        MMOCharacterBuffController buffs;
        MMOAbilityDefinition molten, arcane;

        [SetUp]
        public void Setup()
        {
            mage = new GameObject("Mage");
            buffs = mage.AddComponent<MMOCharacterBuffController>();
            caster = mage.GetComponent<MMOCharacterIdentity>();
            var book = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            molten = book.FindAbility("mage_molten_armor");
            arcane = book.FindAbility("mage_mage_armor");
            Power(0);
        }

        void Power(int sp) => caster.Stats.Configure(10, 10, 10, 10, 10, 10, 0, sp, 1, 2, 2, 3, newSpellDamage: 8);

        [TearDown]
        public void Cleanup() => Object.DestroyImmediate(mage);

        [Test]
        public void LevelElevenInstantFireWardUsesOneIconAndRequiresAuthority()
        {
            var offer = Resources.Load<MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog")
                .Offers.Single(o => o.Ability == molten);
            Assert.AreEqual(11, offer.RequiredLevel);
            Assert.AreEqual(MMOPlayableClass.Mage, offer.RequiredClass);
            Assert.AreEqual(100, molten.CalculateManaCost(caster));
            Assert.AreEqual(0, molten.CastTimeSeconds);
            Assert.AreEqual(MMOAbilityTargetType.Self, molten.TargetType);
            Assert.IsTrue(MMOSessionCombatAuthority.RequiresHostResolution(molten));
            Assert.IsFalse(MMOSessionCombatAuthority.IsHostileCombatAbility(molten));
            Assert.AreEqual(MMODamageSchool.Fire, molten.Effects.Single().DamageSchool);
            Assert.IsTrue(molten.Icon);
            Assert.AreNotEqual(arcane.Icon, molten.Icon);
            buffs.ApplyReplicatedBuffs(molten, null);
            Assert.AreSame(molten.Icon, buffs.ActiveBuffs.Single().Icon);
            Assert.AreEqual(arcane.Effects.Single().DurationSeconds, buffs.ActiveBuffs.Single().DurationSeconds);
        }

        [Test]
        public void EitherWardReplacesTheOtherInOneNotificationAndRefreshesWithoutStacking()
        {
            int armor = caster.Stats.Armor;
            float regen = caster.Stats.ManaRegenPerSecond;
            int changes = 0;
            buffs.BuffsChanged += _ => ++changes;
            buffs.ApplyTemporaryModifiers(arcane, null);
            Assert.AreEqual(regen*1.5f, caster.Stats.ManaRegenPerSecond);
            buffs.ApplyReplicatedBuffs(molten, null);
            Assert.AreEqual(regen, caster.Stats.ManaRegenPerSecond);
            Assert.AreEqual(armor+50, caster.Stats.Armor);
            buffs.ApplyTemporaryModifiers(molten, null);
            Assert.AreEqual(molten, buffs.ActiveBuffs.Single().Ability);
            Assert.AreEqual(armor+50, caster.Stats.Armor);
            buffs.ApplyReplicatedBuffs(arcane, null);
            Assert.AreEqual(arcane, buffs.ActiveBuffs.Single().Ability);
            Assert.AreEqual(armor, caster.Stats.Armor);
            Assert.AreEqual(regen*1.5f, caster.Stats.ManaRegenPerSecond);
            Assert.AreEqual(4, changes);
        }

        [Test]
        public void ThornsUseCurrentSpellPowerAndMatchTheTooltip()
        {
            buffs.ApplyTemporaryModifiers(molten, null);
            var effect = buffs.ActiveBuffs.Single().Ability.Effects.Single();
            Assert.AreEqual(2, effect.CalculateAmount(caster));
            Power(24);
            Assert.AreEqual(14, effect.CalculateAmount(caster));
            StringAssert.Contains("14 Fire damage", MMOTooltipContentBuilder.BuildAbilityEffectSummary(molten, effect, caster));
            Power(10);
            Assert.AreEqual(7, effect.CalculateAmount(caster));
        }
    }
}
