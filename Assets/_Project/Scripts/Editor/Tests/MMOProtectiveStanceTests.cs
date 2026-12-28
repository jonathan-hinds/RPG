using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Trainers;
using RPGClone.UI;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOProtectiveStanceTests
    {
        GameObject actor, enemy;
        MMOAbilitySystem system;
        MMOAbilityDefinition stance, bash;
        MMOCharacterEquipment equipment;
        MMOCharacterBuffController buffs;
        MMOItemDefinition shield;
        MMOCharacterIdentity foe;
        const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp]
        public void Setup()
        {
            actor = new GameObject("Warrior");
            actor.AddComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Warrior);
            system = actor.AddComponent<MMOAbilitySystem>();
            var stats = new MMOCharacterStats();
            stats.Configure(10,40,10,10,10,100,0,0,1,2,2,3);
            system.Identity.Configure("Warrior",9,null,Color.white,MMOEntityFaction.Player,true,stats,200,100);
            buffs = actor.AddComponent<MMOCharacterBuffController>();
            equipment = actor.AddComponent<MMOCharacterEquipment>();
            shield = ScriptableObject.CreateInstance<MMOItemDefinition>();
            shield.ConfigureShield("shield","Shield","",MMOItemQuality.Common,37,6,null,0);
            var book = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            stance = book.FindAbility("warrior_protective_stance");
            bash = book.FindAbility("warrior_bash_rank2");
            system.LearnAbility(stance);
            system.LearnAbility(bash);
            enemy = new GameObject("Enemy");
            foe = enemy.AddComponent<MMOCombatant>().Identity;
            foe.Configure("Enemy",9,null,Color.white,MMOEntityFaction.Hostile,true,null,200,0);
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(actor);
            Object.DestroyImmediate(enemy);
            Object.DestroyImmediate(shield);
        }

        bool Usable(MMOAbilityDefinition ability, MMOCharacterIdentity target) =>
            (bool)typeof(MMOAbilitySystem).GetMethod("CanUseOnBar", Methods).Invoke(system,new object[]{ability,target});

        void Set(MMOAbilityDefinition ability) =>
            typeof(MMOCharacterBuffController).GetMethod("SetStance", Methods).Invoke(buffs,new object[]{ability});

        [Test]
        public void LessonsAndRecovery()
        {
            var offers = Resources.Load<MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog").Offers;
            Assert.AreEqual(9,offers.Single(o=>o.Ability==stance && o.RequiredClass==MMOPlayableClass.Warrior).RequiredLevel);
            Assert.AreEqual(8,offers.Single(o=>o.Ability==bash && o.RequiredClass==MMOPlayableClass.Warrior).RequiredLevel);
            Assert.IsTrue(MMOSessionCombatAuthority.RequiresHostResolution(stance));
            Assert.IsTrue(stance.Icon && stance.IsToggled && stance.IsStance);
            Assert.AreEqual(MMOAbilityTargetType.Self,stance.TargetType);
            Assert.AreEqual(7,bash.Effects.Single().FlatAmount);
            Assert.AreEqual(.1f,bash.Effects.Single().Coefficient);
            Assert.AreEqual(3f,bash.Effects.Single().WeaponDpsCoefficient);
            Assert.AreEqual(8,bash.CooldownSeconds);
            var first = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("warrior_bash");
            system.LearnAbility(first);
            typeof(MMOAbilitySystem).GetMethod("StartCooldown",Methods).Invoke(system,new object[]{bash});
            Assert.AreEqual(system.GetCooldownRemaining(bash),system.GetCooldownRemaining(first),.01f);
            Assert.Greater(system.GetCooldownRemaining(bash),7);
        }

        [Test]
        public void NoTargetRequiredAndMissingShieldReportsReason()
        {
            Assert.IsFalse(Usable(stance,null));
            Assert.IsFalse(system.TryUseAbility(stance,null,out string error));
            StringAssert.Contains("Shield",error);
            Assert.IsTrue(equipment.TryEquip(shield));
            Assert.IsTrue(Usable(stance,null));
            system.Identity.SetLevel(8);
            Assert.IsFalse(Usable(stance,foe));
            system.Identity.SetLevel(9);
            actor.GetComponent<MMOCharacterCustomization>().Configure(default,MMOPlayableClass.Shaman);
            Assert.IsFalse(Usable(stance,null));
        }

        [Test]
        public void OnlyShieldArmorAndFullBlockAreDoubled()
        {
            Assert.IsTrue(equipment.TryEquip(shield));
            int armor = system.Identity.Stats.Armor, block = MMOCombatResolver.GetBlockValue(system.Identity);
            Set(stance);
            Assert.AreEqual(armor+37,system.Identity.Stats.Armor);
            Assert.AreEqual(block*2,MMOCombatResolver.GetBlockValue(system.Identity));
            var buff = buffs.ActiveBuffs.Single();
            Assert.AreSame(stance.Icon,buff.Icon);
            Assert.IsFalse(buff.IsExpired);
            Assert.AreEqual(0,buff.DurationSeconds);
            Set(null);
            Assert.AreEqual(armor,system.Identity.Stats.Armor);
            Assert.AreEqual(block,MMOCombatResolver.GetBlockValue(system.Identity));
            Assert.IsEmpty(buffs.ActiveBuffs);
        }

        [TestCase(2, false, false, 2)]
        [TestCase(20, true, false, 15)]
        [TestCase(20, false, true, 30)]
        public void NatureRetaliationPeriodicAndCriticalDamage(int damage, bool periodic, bool critical, int expected)
        {
            Assert.IsTrue(equipment.TryEquip(shield));
            Set(stance);
            int before = foe.Health.CurrentValue;
            foe.GetComponent<MMOCombatant>().ApplyDamage(system.Combatant,null,damage,critical,false,MMODamageSchool.Nature,periodic);
            Assert.AreEqual(expected,before-foe.Health.CurrentValue);
            Assert.AreEqual(2f,system.Identity.Stats.AttackThreatMultiplier);
            Set(null);
            Assert.AreEqual(1f,system.Identity.Stats.AttackThreatMultiplier);
        }

        [TestCase("warrior_challenge",10,0,10,15)]
        [TestCase("warrior_brace",12,10,12,0)]
        [TestCase("warrior_shield_reprisal",14,5,6,3)]
        public void GuardianTrainerAndPrerequisites(string id,int level,int rage,int cooldown,int range)
        {
            var skill = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility(id);
            var offer = Resources.Load<MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog").Offers
                .Single(o=>o.Ability == skill && o.RequiredClass == MMOPlayableClass.Warrior);
            Assert.AreEqual(level,offer.RequiredLevel);
            Assert.AreEqual(level,skill.ProtectiveLevel);
            Assert.AreEqual(rage,skill.RageCost);
            Assert.AreEqual(cooldown,skill.CooldownSeconds);
            Assert.AreEqual(range,skill.Range);
            Assert.IsTrue(skill.Icon && MMOSessionCombatAuthority.RequiresHostResolution(skill));
            system.LearnAbility(skill);
            system.Identity.SetLevel(14);
            Assert.IsTrue(equipment.TryEquip(shield));
            system.Identity.Rage.Gain(40);
            Assert.IsFalse(system.TryUseAbility(skill,foe,out var message));
            StringAssert.Contains("Protective Stance",message);
            Assert.AreEqual(0,system.GetCooldownRemaining(skill));
            Set(stance);
            Assert.AreEqual(5,stance.CooldownSeconds);
            if (id==MMOAbilityDefinition.ChallengeId) Assert.IsFalse(Usable(skill,system.Identity));
            else if (id==MMOAbilityDefinition.BraceId) Assert.IsTrue(Usable(skill,null));
            else
            {
                Assert.IsFalse(Usable(skill,foe));
                typeof(MMOCharacterBuffController).GetMethod("RecordBlock",Methods).Invoke(buffs,null);
                Assert.IsTrue(Usable(skill,foe));
                typeof(MMOCharacterBuffController).GetMethod("ConsumeReprisal",Methods).Invoke(buffs,null);
                Assert.IsFalse(Usable(skill,foe));
            }
        }

        [Test]
        public void ShieldValueDrivesBraceAndReprisalAndExitClearsBoth()
        {
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var brace = realm.FindAbility(MMOAbilityDefinition.BraceId);
            var strike = realm.FindAbility(MMOAbilityDefinition.ReprisalId).Effects.Single();
            Assert.IsTrue(equipment.TryEquip(shield));
            var normal = MMOCombatResolver.GetBlockValue(system.Identity);
            Set(stance);
            Assert.AreEqual(15,system.Identity.Stats.BlockChanceBonus);
            Assert.AreEqual(8+normal*2,strike.CalculateAmount(system.Identity));
            Assert.IsTrue(buffs.ApplyTemporaryModifiers(brace,system.Combatant));
            Assert.AreEqual(5,buffs.FindBuff(brace.AbilityId).DurationSeconds);
            Assert.AreEqual(55,system.Identity.Stats.BlockChanceBonus);
            Assert.AreEqual(normal*3,MMOCombatResolver.GetBlockValue(system.Identity));
            Assert.AreEqual(8+normal*3,strike.CalculateAmountRange(system.Identity).Maximum);
            Set(null);
            Assert.IsNull(buffs.FindBuff(brace.AbilityId));
            Assert.AreEqual(0,system.Identity.Stats.BlockChanceBonus);
            Assert.AreEqual(normal,MMOCombatResolver.GetBlockValue(system.Identity));
        }

        [Test]
        public void DamageAndFlatThreatArePerVictim()
        {
            var realm = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            float Threat(string id,int hit) => (float)typeof(RPGClone.Enemies.MMOEnemyController)
                .GetMethod("AttackThreat",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{system.Identity.Stats,realm.FindAbility(id),hit});
            Assert.IsTrue(equipment.TryEquip(shield));
            Assert.AreEqual(7,Threat("warrior_thunderclap",7));
            Set(stance);
            Assert.AreEqual(.5f,MMOCombatResolver.OutgoingDamageMultiplier(system.Identity,system.Identity));
            Assert.AreEqual(.75f,MMOCombatResolver.OutgoingDamageMultiplier(system.Identity,foe));
            Assert.AreEqual(29,Threat("warrior_thunderclap",7));
            Assert.AreEqual(39,Threat(MMOAbilityDefinition.ReprisalId,7));
            Assert.AreEqual(14,Threat("warrior_bash_rank2",7));
            Assert.Zero(Threat("warrior_thunderclap",0));
        }

        [Test]
        public void StanceHasOneSmallerButtonOnlyAfterTraining()
        {
            var root = new GameObject("Bar", typeof(RectTransform));
            try
            {
                var bar = root.AddComponent<MMOActionBarPresenter>();
                system.ReplaceKnownAbilities(new[]{bash});
                bar.Configure(system,null,null,null);
                Assert.IsNull(root.transform.Find("Stance 1"));
                system.LearnAbility(stance);
                bar.FillEmptySlotsFromKnownAbilities();
                var button = (RectTransform)root.transform.Find("Stance 1");
                Assert.IsNotNull(button);
                Assert.IsNull(root.transform.Find("Stance 2"));
                Assert.Less(button.rect.width,((RectTransform)root.transform.Find("Action Slot 1")).rect.width);
                Assert.AreSame(stance.Icon,button.GetComponent<MMOSlotView>().Icon);
                Assert.IsFalse(bar.Slots.Any(slot=>slot.ability==stance));
                Assert.IsTrue(button.GetComponent<UnityEngine.UI.Button>().interactable);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ClearingADistantTargetRestoresTheIconUnlessManaIsLow()
        {
            var root = new GameObject("Bar", typeof(RectTransform));
            try
            {
                var targets = actor.AddComponent<RPGClone.Targeting.MMOTargetSelectionController>();
                var fire = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("mage_fireball");
                system.LearnAbility(fire);
                var slot = new MMOActionBarSlot();
                slot.SetAbility(fire);
                var bar = root.AddComponent<MMOActionBarPresenter>();
                bar.Configure(system,null,targets,new[]{slot});
                var icon = root.transform.Find("Action Slot 1").GetComponentsInChildren<UnityEngine.UI.Image>(true)
                    .Single(image => image.sprite == fire.Icon);
                var update = typeof(MMOActionBarPresenter).GetMethod("UpdateCooldowns",Methods);
                Assert.AreEqual(Color.white,icon.color);
                enemy.transform.position = Vector3.right * (fire.Range + 1);
                targets.SelectTarget(foe);
                update.Invoke(bar,null);
                Assert.Less(icon.color.g,.5f);
                targets.ClearTarget();
                update.Invoke(bar,null);
                Assert.AreEqual(Color.white,icon.color);
                system.Identity.Mana.SetCurrent(0);
                update.Invoke(bar,null);
                Assert.Less(icon.color.g,.5f);
                system.Identity.Mana.SetCurrent(fire.CalculateManaCost(system.Identity));
                update.Invoke(bar,null);
                Assert.AreEqual(Color.white,icon.color);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ActionAvailabilityReflectsTargetRangeAndResources()
        {
            Assert.IsFalse(Usable(bash,foe));
            system.Identity.Rage.Gain(bash.RageCost);
            Assert.IsTrue(Usable(bash,null));
            Assert.IsFalse(system.TryUseAbility(bash,null,out string reason));
            StringAssert.Contains("no target",reason);
            Assert.IsTrue(Usable(bash,foe));
            enemy.transform.position = Vector3.right*4;
            Assert.IsFalse(Usable(bash,foe));
            Assert.IsTrue(Usable(bash,null));
            var fire = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("mage_fireball");
            system.LearnAbility(fire);
            Assert.IsTrue(Usable(fire,foe));
            Assert.IsTrue(Usable(fire,null));
            system.Identity.Mana.SetCurrent(0);
            Assert.IsFalse(Usable(fire,null));
            Assert.IsFalse(Usable(fire,foe));
            Assert.Less(MMOAbilitySlotAdapter.Present(fire,usable:false).IconTint.g,.5f);
        }
    }
}
