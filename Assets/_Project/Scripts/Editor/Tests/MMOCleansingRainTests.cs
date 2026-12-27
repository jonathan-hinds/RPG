using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using RPGClone.Trainers;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOCleansingRainTests
    {
        static MMOAbilityDefinition Spell(string id) =>
            Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility(id);

        [TestCase("shaman_healing_beam_rank2", 8, 36, 2.2f)]
        [TestCase("shaman_cleansing_rain", 9, 42, 0f)]
        public void ShamanTrainerOffersPackagedFriendlyHeals(string id, int level, int mana, float cast)
        {
            var spell = Spell(id);
            Assert.IsTrue(spell);
            var offer = Resources.Load<MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog")
                .Offers.Single(entry => entry.Ability == spell);
            Assert.AreEqual(MMOPlayableClass.Shaman, offer.RequiredClass);
            Assert.AreEqual(level, offer.RequiredLevel);
            Assert.AreEqual(mana, spell.CalculateManaCost(null));
            Assert.AreEqual(cast, spell.CastTimeSeconds);
            Assert.AreEqual(0f, spell.CooldownSeconds);
            Assert.IsFalse(spell.IsChanneled);
            Assert.IsTrue(spell.Icon);
            Assert.AreEqual(MMOAbilityTargetType.Friendly, spell.TargetType);
            Assert.IsTrue(spell.CastOnSelfWhenFriendlyTargetInvalid);
            Assert.IsTrue(MMOSessionCombatAuthority.RequiresHostResolution(spell));
            Assert.IsFalse(MMOSessionCombatAuthority.IsHostileCombatAbility(spell));
        }

        [Test]
        public void RainUsesOneRankTwoHealAndLeavesRankOneIntact()
        {
            var first = Spell("shaman_healing_beam");
            var second = Spell(MMOAbilityDefinition.HealingBeamRank2Id);
            var rain = Spell(MMOAbilityDefinition.CleansingRainId);
            Assert.AreEqual(30, first.Effects.Single().FlatAmount);
            Assert.AreEqual(2f, first.CastTimeSeconds);
            Assert.AreEqual(first.CastTimeSeconds + .2f, second.CastTimeSeconds);
            Assert.IsTrue(first.VisualEffects);
            Assert.AreSame(first.VisualEffects, second.VisualEffects);
            Assert.IsFalse(second.Effects.Single().IsPeriodicHeal);
            Assert.IsTrue(rain.Effects.Single().IsPeriodicHeal);
            Assert.IsTrue(Resources.Load<Shader>("CleansingRain"));
            foreach (var effect in new[] { second.Effects.Single(), rain.Effects.Single() })
            {
                Assert.AreEqual(58f, effect.FlatAmount);
                Assert.AreEqual(MMOAbilityEffectType.Heal, effect.EffectType);
                Assert.AreEqual(MMOAbilityAmountSource.SpellPower, effect.AmountSource);
                Assert.AreEqual(first.Effects.Single().Coefficient, effect.Coefficient);
            }
        }

        [Test]
        public void FiveIntervalsIncludeExpiryWithoutDuplicateOrUpfrontHealing()
        {
            var rain = Spell(MMOAbilityDefinition.CleansingRainId);
            var application = MMOBuffApplication.FromAbility(rain, rain.Effects.Single());
            application.PeriodicHealTotal = 58;
            var buff = new MMOActiveBuff(application);
            Assert.AreEqual(15f, buff.DurationSeconds);
            Assert.AreEqual(3f, buff.TickSeconds);
            Assert.AreEqual(0, buff.ConsumePeriodicHealing(2.99f));
            int total = 0;
            for (int i = 1; i <= 5; ++i)
            {
                int tick = buff.ConsumePeriodicHealing(i * 3);
                Assert.That(tick, Is.InRange(11, 12));
                total += tick;
                Assert.AreEqual(0, buff.ConsumePeriodicHealing(i * 3));
            }
            Assert.AreEqual(58, total);
            Assert.AreEqual(0, buff.ConsumePeriodicHealing(19f));
            var late = new MMOActiveBuff(application);
            Assert.AreEqual(23, late.ConsumePeriodicHealing(6.25f));
            Assert.AreEqual(35, late.ConsumePeriodicHealing(15f));
        }

        [Test]
        public void RainSnapshotsHealingPowerAndPublishesOnlyEffectiveHealing()
        {
            var rain = Spell(MMOAbilityDefinition.CleansingRainId);
            var actor = new GameObject("Shaman");
            var healer = actor.AddComponent<MMOCombatant>();
            var results = new System.Collections.Generic.List<int>();
            void Observe(CombatEventRecord record, MMOCombatant source, MMOCombatant target, MMOAbilityDefinition spell)
            {
                if (target == healer && spell == rain && record.eventType == CombatEventType.HealResolved)
                    results.Add(record.healAmount);
            }
            MMOCombatEventStream.CombatEventResolved += Observe;
            try
            {
                healer.Identity.Stats.Configure(1, 1, 1, 1, 1, 0, 0, 10, 1, 2, 2, 3, newHealingPower: 15, newSpellDamage: 90);
                var buff = new MMOActiveBuff(MMOBuffApplication.FromAbility(rain, rain.Effects.Single(), healer));
                Assert.AreEqual(78, buff.ConsumePeriodicHealing(15));
                healer.Identity.Health.Configure(100, 96);
                int notices = 0;
                healer.Healed += (_, _, _, _) => notices++;
                healer.ApplyHeal(healer, rain, 16, periodic: true);
                healer.ApplyHeal(healer, rain, 15, periodic: true);
                Assert.AreEqual(100, healer.Identity.Health.CurrentValue);
                Assert.AreEqual(1, notices);
                CollectionAssert.AreEqual(new[] { 4, 0 }, results);
            }
            finally
            {
                MMOCombatEventStream.CombatEventResolved -= Observe;
                Object.DestroyImmediate(actor);
            }
        }

        [Test]
        public void RefreshKeepsOneTimelineAndReplicasCannotProduceHealing()
        {
            var rain = Spell(MMOAbilityDefinition.CleansingRainId);
            var target = new GameObject("Rain recipient");
            try
            {
                var buffs = target.AddComponent<MMOCharacterBuffController>();
                var application = MMOBuffApplication.FromAbility(rain, rain.Effects.Single());
                application.PeriodicHealTotal = 58;
                var first = buffs.ApplyBuff(application);
                Assert.AreEqual(12, first.ConsumePeriodicHealing(3));
                Assert.AreSame(first, buffs.ApplyBuff(application));
                Assert.AreEqual(0, first.ConsumePeriodicHealing(3));
                Assert.AreEqual(11, first.ConsumePeriodicHealing(6));
                Assert.AreEqual(1, first.StackCount);
                Assert.AreEqual(1, buffs.ActiveBuffs.Count);
                buffs.RemoveBuff(rain.AbilityId);
                Assert.IsTrue(buffs.ApplyReplicatedBuffs(rain, null));
                var replica = buffs.ActiveBuffs.Single();
                Assert.IsFalse(replica.IsHarmful);
                Assert.AreEqual(0, replica.ConsumePeriodicHealing(15));
            }
            finally { Object.DestroyImmediate(target); }
        }
    }
}
