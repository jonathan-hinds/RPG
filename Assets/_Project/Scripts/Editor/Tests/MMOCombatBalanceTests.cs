using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Multiplayer;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOCombatBalanceTests
    {
        [TestCase("warrior_charge", MMOAbilityAmountSource.AttackPower, 5f, .175f)]
        [TestCase("warrior_thunderclap", MMOAbilityAmountSource.AttackPower, 8f, .125f)]
        [TestCase("warrior_gouge", MMOAbilityAmountSource.WeaponDamage, 4f, .425f)]
        public void WarriorDirectHit(string id, MMOAbilityAmountSource source, float flat, float coefficient)
        {
            var ability = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility(id);
            var hit = ability.Effects.Single(e => e.EffectType == MMOAbilityEffectType.Damage
                || e.EffectType == MMOAbilityEffectType.Charge);
            Assert.AreEqual(source, hit.AmountSource);
            Assert.AreEqual(flat, hit.FlatAmount);
            Assert.AreEqual(coefficient, hit.Coefficient);
        }

        [Test]
        public void GougeBleedKeepsItsOwnScalingAndStacks()
        {
            var gouge = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("warrior_gouge");
            var bleed = gouge.Effects.Single(e => e.EffectType == MMOAbilityEffectType.PeriodicDamage);
            Assert.AreEqual(MMOAbilityAmountSource.AttackPower, bleed.AmountSource);
            Assert.AreEqual(18f, bleed.FlatAmount);
            Assert.AreEqual(.25f, bleed.Coefficient);
            Assert.AreEqual(9f, bleed.DurationSeconds);
            Assert.AreEqual(3f, bleed.TickSeconds);
            Assert.AreEqual(3, bleed.StackLimit);
        }

        [TestCase(MMOEntityFaction.Player)]
        [TestCase(MMOEntityFaction.Hostile)]
        public void NaturalRegenerationWaitsTenSecondsAfterEachCombatExit(MMOEntityFaction faction)
        {
            var actor = new GameObject("Regeneration");
            try
            {
                var combat = actor.AddComponent<MMOCombatant>();
                var identity = combat.Identity;
                identity.Configure("Actor", 5, null, Color.white, faction, true, new MMOCharacterStats(), 100, 100);
                identity.Health.SetCurrent(10);
                identity.Mana.SetCurrent(10);
                var regen = actor.AddComponent<MMOCharacterRegeneration>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var deadline = typeof(MMOCharacterRegeneration).GetField("nextAllowedRegenTime", flags);
                void Invoke(string name) => typeof(MMOCharacterRegeneration).GetMethod(name, flags).Invoke(regen, null);
                Invoke("OnEnable");
                for (int i = 0; i < 2; i++)
                {
                    combat.RegisterCombatActivity();
                    deadline.SetValue(regen, 0f);
                    Invoke("Update");
                    combat.DisengageFromAllCombat();
                    Assert.AreEqual(Time.time + 10f, (float)deadline.GetValue(regen), .01f);
                    Invoke("Update");
                    Assert.AreEqual(10, identity.Health.CurrentValue);
                    Assert.AreEqual(10, identity.Mana.CurrentValue);
                }
                deadline.SetValue(regen, Time.time);
                Invoke("Update");
                Assert.Greater(identity.Health.CurrentValue, 10);
                Assert.Greater(identity.Mana.CurrentValue, 10);
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }
    }
}
