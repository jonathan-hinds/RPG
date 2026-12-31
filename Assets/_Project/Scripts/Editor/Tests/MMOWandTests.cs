using System.Linq;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RPGClone.EditorTests
{
    public sealed class MMOWandTests
    {
        private const string Config = "Assets/_Project/Configs/";
        private MMORealmContent content;
        private MMOCharacterIdentity mage, foe;
        private MMOCharacterEquipment gear;
        private MMOAbilityDefinition shoot;
        private MMOItemDefinition wand;
        private MMOAutoAttackController attacks;
        private MMOAbilitySystem abilities;

        [SetUp]
        public void Create()
        {
            content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            wand = content.FindItem("hearthtwig_wand");
            shoot = content.FindAbility("mage_shoot");
            mage = Actor(MMOEntityFaction.Player);
            foe = Actor(MMOEntityFaction.Hostile);
            foe.transform.position = Vector3.forward * 19;
            mage.gameObject.AddComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Mage);
            gear = mage.gameObject.AddComponent<MMOCharacterEquipment>();
            attacks = mage.gameObject.AddComponent<MMOAutoAttackController>();
            attacks.SetAutoAttackAbility(content.FindAbility("auto_attack"));
            abilities = mage.GetComponent<MMOAbilitySystem>();
            abilities.LearnAbility(shoot);
            mage.Mana.SetCurrent(0);
        }

        private static MMOCharacterIdentity Actor(MMOEntityFaction faction)
        {
            var actor = new GameObject(faction.ToString()).AddComponent<MMOCharacterIdentity>();
            actor.Configure(actor.name, 1, null, Color.white, faction, true, null, 100, 100);
            actor.gameObject.AddComponent<MMOCombatant>();
            return actor;
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(mage.gameObject);
            Object.DestroyImmediate(foe.gameObject);
        }

        [Test]
        public void BuildHasAllWandsAndMageStartingAbility()
        {
            var items = AssetDatabase.LoadAssetAtPath<MMOItemCatalog>(Config + "Items/Starter_Item_Catalog.asset");
            var book = AssetDatabase.LoadAssetAtPath<MMOAbilityCatalog>(Config + "Abilities/Starter_Ability_Catalog.asset");
            Assert.AreSame(shoot, book.FindById("mage_shoot"));
            Assert.IsTrue(shoot.IsWandShot && shoot.Icon && shoot.Projectile.Enabled);
            Assert.AreEqual(0, shoot.CalculateManaCost(mage));
            Assert.AreEqual(30, shoot.Range);
            foreach (var race in new[] { "Orc", "Troll" })
            {
                var archetype = AssetDatabase.LoadAssetAtPath<MMOCharacterArchetypeDefinition>(Config + "Archetypes/" + race + "_Mage.asset");
                Assert.Contains(shoot, archetype.StartingAbilities.ToList());
                Assert.Contains(MMOWeaponType.Wand, archetype.StartingWeaponSkills.ToList());
            }
            var wands = content.items.Where(x => x && x.IsWand).OrderBy(x => x.RequiredLevel).ToArray();
            Assert.AreEqual(7, wands.Length);
            float dps = 0;
            foreach (var item in wands)
            {
                Assert.AreSame(item, items.FindById(item.ItemId));
                Assert.AreEqual(MMOEquipmentSlotType.Ranged, item.EquipmentSlot);
                Assert.IsTrue(item.Icon && item.EquipmentVisual.ModelPrefab.transform.Find("WandTip"));
                Assert.AreEqual(MMOEquipmentSlotType.Ranged, item.EquipmentVisual.EquipmentSlot);
                // The common catch-up wand should not replace a level 9 quest prize.
                if (item.ItemId == "sw_wand")
                    Assert.That(item.WeaponDps, Is.InRange(6.5f, dps));
                else
                {
                    Assert.That(item.WeaponDps, Is.GreaterThan(dps).And.LessThan(10));
                    dps = item.WeaponDps;
                }
                Assert.That(item.RequiredLevel, Is.InRange(1, 12));
                Assert.False(MMOItemClassCompatibility.CanEquip(item, MMOPlayableClass.Warrior));
                Assert.False(MMOItemClassCompatibility.CanEquip(item, MMOPlayableClass.Shaman));
            }
        }

        [Test]
        public void AttackAndShootShareRecoveryButKeepBothWeaponsEquipped()
        {
            var staff = content.FindItem("apprentice_staff");
            Assert.True(gear.TryEquip(staff));
            Assert.False(attacks.StartAutoAttack(foe, shoot));
            Assert.True(gear.TryEquip(wand));
            Assert.True(abilities.TryUseAbility(shoot, foe, out _));
            Assert.AreSame(shoot, attacks.ActiveAttack);
            Assert.That(attacks.CurrentSwingDuration, Is.EqualTo(wand.WeaponSpeedSeconds));
            float ready = attacks.NextSwingTime;
            Assert.Greater(ready, Time.time);
            Assert.True(abilities.IsInAbilityRange(shoot, foe));
            Assert.AreSame(staff, gear.GetEquippedItem(MMOEquipmentSlotType.MainHand));
            Assert.AreSame(wand, gear.GetEquippedItem(MMOEquipmentSlotType.Ranged));
            attacks.ToggleAutoAttack(foe, content.FindAbility("auto_attack"));
            Assert.AreEqual("auto_attack", attacks.ActiveAttack.AbilityId);
            Assert.False(abilities.IsInAbilityRange(attacks.ActiveAttack, foe));
            Assert.GreaterOrEqual(attacks.NextSwingTime, ready);
            attacks.ToggleAutoAttack(foe, shoot);
            attacks.ToggleAutoAttack(foe, shoot);
            Assert.False(attacks.IsAutoAttacking);
            Assert.Zero(mage.Mana.CurrentValue);
        }

        [Test]
        public void ClassSkillAndRangeAreEnforced()
        {
            Assert.False(gear.TryEquip(content.FindItem("violet_watch_wand")));
            Assert.True(gear.TryEquip(wand));
            abilities.ReplaceKnownAbilities(new[] { content.FindAbility("auto_attack") });
            Assert.False(attacks.StartAutoAttack(foe, shoot));
            abilities.LearnAbility(shoot);
            mage.GetComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Shaman);
            Assert.False(gear.CanEquip(wand));
            Assert.False(attacks.StartAutoAttack(foe, shoot));
            foe.transform.position = Vector3.forward * 31;
            Assert.False(abilities.IsInAbilityRange(shoot, foe));
        }

        [Test]
        public void OutOfReachAttackAndRetargetingDoNotCreateCombat()
        {
            var combat = mage.GetComponent<MMOCombatant>();
            Assert.True(attacks.StartAutoAttack(foe));
            Assert.False(combat.IsInCombat);
            Assert.False(foe.GetComponent<MMOCombatant>().IsInCombat);
            combat.EngageCombatWith(foe.GetComponent<MMOCombatant>());
            attacks.StopAutoAttack();
            Assert.True(combat.IsInCombat, "Stopping a swing must not drop enemy aggro.");
            foe.GetComponent<MMOCombatant>().DisengageFromAllCombat();
            Assert.False(combat.IsInCombat);
        }

        [Test]
        public void PushbackRewindsOnlyFirstTwoDirectHits()
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var combat = mage.GetComponent<MMOCombatant>();
            var attacker = foe.GetComponent<MMOCombatant>();
            var fire = content.FindAbility("mage_fireball");
            typeof(MMOAbilitySystem).GetMethod("OnEnable", flags).Invoke(abilities, null);
            abilities.LearnAbility(fire);
            mage.Mana.Configure(100, 100);
            Assert.True(abilities.TryUseAbility(fire, foe, out var reason), reason);
            var cast = typeof(MMOAbilitySystem).GetField("activeCast", flags).GetValue(abilities);
            cast.GetType().GetField("StartTime").SetValue(cast, Time.time - 1.5f);
            int updates = 0;
            abilities.CastTimingChanged += (_, _, _, _) => updates++;
            combat.ApplyDamage(attacker, null, 1, periodic: true, publishToCombatEventStream: false);
            Assert.AreEqual(1.5f / fire.CastTimeSeconds, abilities.CurrentCastNormalized, .001f);
            combat.ApplyDamage(attacker, null, 1, publishToCombatEventStream: false);
            Assert.AreEqual(1f / fire.CastTimeSeconds, abilities.CurrentCastNormalized, .001f);
            combat.ApplyDamage(attacker, null, 1, publishToCombatEventStream: false);
            combat.ApplyDamage(attacker, null, 1, publishToCombatEventStream: false);
            Assert.AreEqual(.5f / fire.CastTimeSeconds, abilities.CurrentCastNormalized, .001f);
            Assert.AreEqual(2, updates);
        }

        [Test]
        public void WandStaysDrawnDuringRecoveryAtMeleeRangeAndStowsForCasting()
        {
            foe.transform.position = Vector3.forward;
            Assert.True(gear.TryEquip(content.FindItem("apprentice_staff")));
            Assert.True(gear.TryEquip(wand));
            var pose = mage.gameObject.AddComponent<MMOPlayerCombatAnimator>();
            pose.Configure(null, null, null, mage.GetComponent<MMOCombatant>(), abilities, attacks);
            Assert.True(attacks.StartAutoAttack(foe, shoot));
            Assert.True(abilities.IsInAbilityRange(shoot, foe));
            Assert.True(pose.UsesWand);
            Assert.False(pose.UsesWeaponAttackPose);
            attacks.ToggleAutoAttack(foe, content.FindAbility("auto_attack"));
            Assert.False(pose.UsesWand);
            Assert.True(attacks.StartAutoAttack(foe, shoot));
            var onEnable = typeof(MMOAutoAttackController).GetMethod("OnEnable",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            onEnable.Invoke(attacks, null);
            abilities.PlayReplicatedCastStarted(content.FindAbility("mage_fireball"), foe, 2.5f);
            Assert.False(attacks.IsShooting);
            Assert.False(pose.UsesWand);
            Assert.AreSame(wand, gear.GetEquippedItem(MMOEquipmentSlotType.Ranged));
        }

        [TestCase("windmill_repair_weapons", "rimepoint_wand")]
        [TestCase("redwater_e3", "violet_watch_wand")]
        public void OnlyMageReceivesTheSubstitution(string questId, string reward)
        {
            var choices = content.quests.Single(q => q.QuestId == questId).Rewards;
            var selected = choices.ChoicesFor(mage).ToList();
            Assert.AreEqual(choices.ChoiceItems.Count, selected.Count);
            Assert.AreSame(content.FindItem(reward), selected.Except(choices.ChoiceItems).Single());
            mage.GetComponent<MMOCharacterCustomization>().Configure(default, MMOPlayableClass.Shaman);
            CollectionAssert.AreEqual(choices.ChoiceItems, choices.ChoicesFor(mage));
        }

        [TestCase("Trog", "dusknut_wand", 5)]
        [TestCase("Embercrest", "cinderpeak_wand", 7)]
        public void PersonalLootHasSingleEligibleRoll(string table, string id, int level)
        {
            var drops = AssetDatabase.LoadAssetAtPath<MMOLootTable>(Config + "Loot/" + table + "_Trash_Loot.asset");
            var entry = drops.Entries.Single(x => x.Item == content.FindItem(id));
            Assert.IsTrue(entry.IncludesLevel(level));
            Assert.That(entry.DropChance, Is.InRange(.01f, .1f));
            Assert.AreEqual(1, entry.MaxQuantity);
        }

        [Test]
        public void BothPlayerLayersHaveShootAndBothMeleeActions()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(EditorTools.MMOLayeredAnimationInstaller.PlayerControllerPath);
            foreach (var layer in controller.layers.Take(2))
            {
                var states = layer.stateMachine.states.Select(x => x.state).ToList();
                foreach (var name in new[] { "Attack1H", "Attack2H", "Casting", "Cast", "Shoot" })
                    Assert.IsNotNull(states.Single(s => s.name == name).motion);
                var clip = (AnimationClip)states.Single(s => s.name == "Shoot").motion;
                Assert.That(clip.length, Is.EqualTo(.9f).Within(.001f));
            }
        }
    }
}
