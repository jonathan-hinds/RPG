using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Multiplayer;
using RPGClone.Trainers;
using RPGClone.Targeting;
using System.Reflection;
using RPGClone.UI;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public class MMOPetrifyTests
    {
        [TestCase("mage_petrify", 10, 30, 2f)]
        [TestCase("mage_fireball_rank2", 8, 40, 2.4f)]
        public void TrainerUsesPackagedAbility(string id, int level, int cost, float cast)
        {
            var ability = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility(id);
            var offer = Resources.Load<MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog")
                .Offers.Single(x => x.Ability == ability);
            Assert.AreEqual(MMOPlayableClass.Mage, offer.RequiredClass);
            Assert.AreEqual(level, offer.RequiredLevel);
            Assert.AreEqual(cost, ability.CalculateManaCost(null));
            Assert.AreEqual(cast, ability.CastTimeSeconds);
            Assert.IsTrue(ability.Icon);
            Assert.AreEqual(MMOAbilityTargetType.Hostile, ability.TargetType);
        }

        [Test]
        public void PetrifyIsHarmfulAndItsTooltipStatesTheBreakCondition()
        {
            var spell = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("mage_petrify");
            var effect = spell.Effects.Single();
            Assert.AreEqual(MMOAbilityEffectType.Petrify, effect.EffectType);
            Assert.AreEqual(MMODamageSchool.Arcane, effect.DamageSchool);
            var debuff = new MMOActiveBuff(MMOBuffApplication.FromAbility(spell, effect));
            Assert.IsTrue(debuff.PreventsMovement && debuff.IsHarmful);
            Assert.AreEqual(20, debuff.DurationSeconds);
            Assert.IsTrue(MMOTooltipContentBuilder.BuildBuff(debuff).Lines.Any(l => l.Text.Contains("Damage breaks")));
        }

        [Test]
        public void SelectionRenderersNeverBelongToThePetrifiedTarget()
        {
            var owner = new GameObject("Selector");
            var first = new GameObject("Controlled");
            var second = new GameObject("Opponent");
            var presenter = owner.AddComponent<MMOSelectionIndicatorPresenter>();
            var selection = owner.GetComponent<MMOTargetSelectionController>();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            void Call(string name) => presenter.GetType().GetMethod(name, flags).Invoke(presenter, null);
            Object Get(string name) => presenter.GetType().GetField(name, flags).GetValue(presenter) as Object;
            try
            {
                Call("Awake");
                Call("OnEnable");
                var a = first.AddComponent<MMOCharacterIdentity>();
                var b = second.AddComponent<MMOCharacterIdentity>();
                a.SetSelectable(true);
                b.SetSelectable(true);
                second.transform.position = Vector3.right * 6;
                selection.SelectTarget(a);
                Call("LateUpdate");
                // Petrify keeps references to every mesh renderer under the unit.
                var hidden = first.GetComponentsInChildren<Renderer>(true);
                selection.SelectTarget(b);
                Call("LateUpdate");
                foreach (var key in new[] { "groundRoot", "reticleRoot" })
                {
                    var root = (GameObject)Get(key);
                    Assert.IsTrue(root.activeInHierarchy);
                    Assert.IsFalse(root.GetComponentsInChildren<Renderer>().Intersect(hidden).Any());
                    Assert.That(root.transform.position.x, Is.EqualTo(6).Within(.6f));
                }
            }
            finally
            {
                Call("OnDisable");
                foreach (var key in new[] { "groundRoot", "reticleRoot", "groundMaterial", "reticleOrbMaterial",
                    "reticleMaterial", "groundMesh", "billboardMesh" })
                    Object.DestroyImmediate(Get(key));
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void DiminishingReturnsCapAndResetAfterRelease()
        {
            PetrifyResistance target = new();
            Assert.AreEqual(20, target.Resolve(0,20,1));
            Assert.AreEqual(0, target.Resolve(21,20,.75f));
            Assert.AreEqual(10, target.Resolve(22,20,.74f));
            Assert.AreEqual(0, target.Resolve(24,20,.5f));
            Assert.AreEqual(5, target.Resolve(26,20,.49f));
            Assert.AreEqual(0, target.Resolve(29,20,.25f));
            Assert.AreEqual(2.5f, target.Resolve(31,20,.24f));
            Assert.AreEqual(2.5f, target.Resolve(34,20,.24f));
            target.Released(35);
            Assert.AreEqual(0, target.Resolve(54,20,.5f));
            Assert.AreEqual(20, target.Resolve(55,20,.99f));
        }

        [Test]
        public void RemovingTheDebuffRestoresActionsWithoutAVisualDelay()
        {
            var actor = new GameObject("Petrify recipient");
            var enemy = new GameObject("Hostile target");
            try
            {
                var hero = actor.AddComponent<MMOCharacterIdentity>();
                hero.Configure("Mage", 10, null, Color.white, MMOEntityFaction.Player, true, null, 100, 100);
                var foe = enemy.AddComponent<MMOCharacterIdentity>();
                foe.Configure("Enemy", 10, null, Color.white, MMOEntityFaction.Hostile, true, null, 100, 100);
                enemy.AddComponent<Combat.MMOCombatant>();
                var abilities = actor.AddComponent<MMOAbilitySystem>();
                var buffs = actor.AddComponent<MMOCharacterBuffController>();
                var book = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
                var fireball = book.FindAbility("mage_fireball_rank2");
                var petrify = book.FindAbility("mage_petrify");
                abilities.LearnAbility(fireball);
                buffs.ApplyBuff(MMOBuffApplication.FromAbility(petrify, petrify.Effects.Single()));
                Assert.IsTrue(buffs.IsPetrified && buffs.IsMovementPrevented);
                Assert.IsFalse(abilities.TryUseAbility(fireball, foe, out _));
                buffs.RemoveBuff(petrify.AbilityId);
                Assert.IsFalse(buffs.IsPetrified || buffs.IsMovementPrevented);
                Assert.IsTrue(abilities.TryUseAbility(fireball, foe, out string failure), failure);
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void FireballKeepsTheOriginalFlightAndUpgradesDamage()
        {
            var catalog = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var first = catalog.FindAbility("mage_fireball");
            var second = catalog.FindAbility("mage_fireball_rank2");
            Assert.AreEqual(JsonUtility.ToJson(first.Projectile), JsonUtility.ToJson(second.Projectile));
            Assert.AreSame(first.VisualEffects, second.VisualEffects);
            Assert.AreEqual(20, first.Effects.Single().FlatAmount);
            Assert.AreEqual(42, second.Effects.Single().FlatAmount);
            Assert.AreEqual(.69f, second.Effects.Single().Coefficient);
            Assert.AreEqual(MMODamageSchool.Fire, second.Effects.Single().DamageSchool);
        }
    }
}
