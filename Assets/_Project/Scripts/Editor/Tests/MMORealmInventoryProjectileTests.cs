using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RPGClone.Abilities;
using RPGClone.CharacterSelection;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace RPGClone.EditorTests
{
    public sealed class MMORealmInventoryProjectileTests
    {
        private readonly List<Object> owned = new();
        private MMOInventoryContainer inventory;
        private MMOQuestLog log;
        private MMOCharacterPersistenceAgent agent;
        private MMOQuestDefinition quest;
        private MMOItemDefinition pelt;
        private MMOItemDefinition hoof;
        private MMOItemDefinition snout;

        [SetUp]
        public void SetUp()
        {
            MMOCharacterSession.Clear();
            MMOGameplaySessionService.EndSession();
            pelt = Item("Matted_Pelt"); hoof = Item("Cracked_Hoof"); snout = Item("Greasy_Snout");
            quest = AssetDatabase.LoadAssetAtPath<MMOQuestDefinition>("Assets/_Project/Configs/Quests/Scraps_for_the_Stores.asset");
            GameObject actor = Own(new GameObject("Inventory projection regression"));
            inventory = actor.AddComponent<MMOInventoryContainer>();
            log = actor.AddComponent<MMOQuestLog>();
            log.Configure(AssetDatabase.LoadAssetAtPath<MMOQuestCatalog>("Assets/_Project/Configs/Quests/Starter_Quest_Catalog.asset"));
            agent = actor.AddComponent<MMOCharacterPersistenceAgent>();
            agent.MarkAsRemoteSessionReplica();
            // Intentionally use the original narrow catalog, as the shipped player prefab does.
            agent.SetItemCatalog(AssetDatabase.LoadAssetAtPath<MMOItemCatalog>("Assets/_Project/Configs/Items/Starter_Item_Catalog.asset"));
            Assert.That(Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindItem(hoof.ItemId), Is.SameAs(hoof));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = owned.Count - 1; i >= 0; i--) Object.DestroyImmediate(owned[i]);
            owned.Clear();
            MMOGameplaySessionService.EndSession();
        }

        [Test]
        public void UnrelatedLootSaleAndCombatSnapshots_DoNotRepeatQuestProgress()
        {
            agent.ApplyRealmState(Snapshot(1), false);
            List<MMOQuestObjectiveProgressEvent> events = new();
            log.ObjectiveProgressed += events.Add;
            MMOCharacterSaveData looted = Snapshot(1);
            looted.inventory.Add(Slot(1, hoof, 1));
            agent.ApplyRealmState(looted, false);
            agent.ApplyRealmState(Snapshot(1), false); // Sold hoof.
            MMOCharacterSaveData combat = Snapshot(1);
            combat.currentHealth = 42;
            agent.ApplyRealmState(combat, false);
            Assert.That(events, Is.Empty);
            Assert.That(log.ActiveQuests.Single().GetProgress(0), Is.EqualTo(1));
            agent.ApplyRealmState(Snapshot(2), false);
            agent.ApplyRealmState(Snapshot(2), false);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].PreviousProgress, Is.EqualTo(1));
            Assert.That(events[0].CurrentProgress, Is.EqualTo(2));
        }

        [Test]
        public void LoginAndProgressDecrease_AreSilent_ButLaterGainsAreReported()
        {
            List<MMOQuestObjectiveProgressEvent> events = new();
            log.ObjectiveProgressed += events.Add;
            agent.ApplyRealmState(Snapshot(3), false);
            agent.ApplyRealmState(Snapshot(2), false);
            Assert.That(events, Is.Empty);
            agent.ApplyRealmState(Snapshot(3), false);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].PreviousProgress, Is.EqualTo(2));
        }

        [Test]
        public void CompleteSnapshot_EmitsOneInventoryChange_WithAllItemsResolved()
        {
            agent.ApplyRealmState(Snapshot(1), false);
            int changed = 0;
            inventory.Changed += () =>
            {
                changed++;
                Assert.That(inventory.CountItem(pelt), Is.EqualTo(2));
                Assert.That(inventory.CountItem(hoof), Is.EqualTo(3));
                Assert.That(inventory.CountItem(snout), Is.EqualTo(1));
            };
            MMOCharacterSaveData data = Snapshot(2);
            data.inventory.Add(Slot(1, hoof, 3)); data.inventory.Add(Slot(2, snout, 1));
            agent.ApplyRealmState(data, false);
            Assert.That(changed, Is.EqualTo(1));
        }

        [TestCase("Cracked_Hoof")]
        [TestCase("Greasy_Snout")]
        public void SellThenReloot_UpdatesTheVisibleSlot(string itemName)
        {
            MMOItemDefinition item = Item(itemName);
            GameObject panel = Own(new GameObject("Projection bag", typeof(RectTransform)));
            MMOInventoryPresenter presenter = panel.AddComponent<MMOInventoryPresenter>();
            presenter.Configure(inventory);
            MMOCharacterSaveData data = Snapshot(1);
            data.inventory.Add(Slot(1, item, 1));
            agent.ApplyRealmState(data, false);
            AssertVisible(panel, item);
            agent.ApplyRealmState(Snapshot(1), false);
            Assert.That(inventory.CountItem(item), Is.Zero);
            panel.SetActive(false);
            agent.ApplyRealmState(data, false);
            panel.SetActive(true);
            Assert.That(inventory.CountItem(item), Is.EqualTo(1));
            AssertVisible(panel, item);
        }

        [Test]
        public void UnknownItem_RejectsSnapshotBeforeClearingExistingInventory()
        {
            agent.ApplyRealmState(Snapshot(1), false);
            MMOCharacterSaveData data = Snapshot(2);
            data.inventory.Add(new MMOInventorySlotSaveData { slotIndex = 1, itemId = "missing-definition", quantity = 1 });
            Assert.Throws<InvalidOperationException>(() => agent.ApplyRealmState(data, false));
            Assert.That(inventory.CountItem(pelt), Is.EqualTo(1));
            Assert.That(MMORealmCommands.IsProjecting, Is.False);
        }

        [Test]
        public void SnapshotWithOverflowLoot_KeepsAnOpenEquippedBagVisible()
        {
            MMOItemDefinition bag = Item("Brown_Leather_Satchel");
            MMOCharacterSaveData data = Snapshot(1);
            data.equippedBagItemIds.Add(bag.ItemId);
            for (int i = 1; i < inventory.BaseSlotCount; i++) data.inventory.Add(Slot(i, hoof, 1));
            data.inventory.Add(Slot(inventory.BaseSlotCount, snout, 1));
            agent.ApplyRealmState(data, false);
            GameObject panel = Own(new GameObject("Equipped bag", typeof(RectTransform)));
            MMOInventoryPresenter presenter = panel.AddComponent<MMOInventoryPresenter>();
            presenter.Configure(inventory, 0);
            Assert.That(panel.activeSelf, Is.True);
            agent.ApplyRealmState(data, false);
            Assert.That(panel.activeSelf, Is.True);
            Assert.That(inventory.GetSlot(inventory.BaseSlotCount).Item, Is.SameAs(snout));
            Assert.That(panel.GetComponentsInChildren<Image>().Any(image => image.sprite == snout.Icon), Is.True);
        }

        [Test]
        public void ProjectileImpact_IsDelayedAndOccursExactlyOnce()
        {
            int hits = 0;
            var settings = new MMOProjectileSettings(18, 4, Vector3.zero, Vector3.zero);
            var flight = new MMOProjectileFlight(settings, Vector3.zero, Vector3.right * 18, () => hits++);
            Assert.That(hits, Is.Zero);
            Assert.That(flight.Advance(Vector3.right * 18, 0.5f), Is.EqualTo(MMOProjectileResult.Flying));
            Assert.That(hits, Is.Zero);
            Assert.That(flight.Advance(Vector3.right * 18, 0.51f), Is.EqualTo(MMOProjectileResult.Impact));
            flight.Advance(Vector3.right * 18, 1);
            Assert.That(hits, Is.EqualTo(1));
        }

        [Test]
        public void MovingTarget_IsTracked_AndExpirationCannotDealDamage()
        {
            int hits = 0;
            var settings = new MMOProjectileSettings(10, 1, Vector3.zero, Vector3.zero);
            var flight = new MMOProjectileFlight(settings, Vector3.zero, Vector3.right * 5, () => hits++);
            flight.Advance(Vector3.right * 5, 0.25f);
            Assert.That(flight.Advance(Vector3.right * 50, 0.75f), Is.EqualTo(MMOProjectileResult.Expired));
            Assert.That(hits, Is.Zero);
            Assert.That(flight.Position.x, Is.EqualTo(10).Within(0.001));
            Assert.That(flight.Advance(flight.Position, 5), Is.EqualTo(MMOProjectileResult.Expired));
            Assert.That(hits, Is.Zero);
        }

        [Test]
        public void AuthoredProjectiles_IncludeFireballAndFrostShock_WithoutDelayingChannelTicks()
        {
            MMORealmContent content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var projectiles = content.abilities.Where(ability => ability.Projectile.Enabled).ToArray();
            Assert.That(projectiles.Length, Is.EqualTo(5));
            Assert.That(projectiles.Any(ability => ability.AbilityId == "mage_fireball_rank2"), Is.True);
            Assert.That(projectiles.Any(ability => ability.AbilityId == "mage_frostbolt"), Is.True);
            Assert.That(projectiles.Single(ability => ability.IsWandShot).AbilityId, Is.EqualTo("mage_shoot"));
            Assert.That(projectiles.Any(ability => ability.name == "Mage_Fireball"), Is.True);
            Assert.That(projectiles.Any(ability => ability.name == "Shaman_Frost_Shock"), Is.True);
            Assert.That(content.abilities.Where(ability => ability.IsChanneled).All(ability => !ability.Projectile.Enabled), Is.True);
            var frost = projectiles.Single(ability => ability.name == "Shaman_Frost_Shock");
            var flight = new MMOProjectileFlight(frost.Projectile, Vector3.zero, Vector3.right * 25);
            Assert.That(flight.Advance(Vector3.right * 25, 0.1f), Is.EqualTo(MMOProjectileResult.Flying));
            Assert.That(flight.Advance(Vector3.right * 25, 0.101f), Is.EqualTo(MMOProjectileResult.Impact));
        }

        [Test]
        public void Frostbolt_RealmAndTrainerUseTheSameSpellAndFlight()
        {
            var content = Resources.Load<MMORealmContent>("RPGClone/Realm/Content");
            var spell = content.FindAbility("mage_frostbolt");
            var fire = content.FindAbility("mage_fireball");
            var offers = Resources.Load<Trainers.MMOTrainerOfferCatalog>("RPGClone/Starter_Trainer_Offer_Catalog")
                .Offers.Where(o => o.RequiredClass == Characters.MMOPlayableClass.Mage);
            Assert.That(offers.Single(o => o.Ability == spell).RequiredLevel, Is.EqualTo(5));
            Assert.That(offers.Single(o => o.Ability == content.FindAbility("mage_flamestrike")).RequiredLevel, Is.EqualTo(9));
            Assert.That(spell.Icon, Is.Not.Null);
            Assert.That(spell.CastTimeSeconds, Is.EqualTo(1.6f));
            Assert.That(spell.CooldownSeconds, Is.Zero);
            Assert.That(spell.ManaCost, Is.EqualTo(15));
            Assert.That(fire.ManaCost, Is.EqualTo(20));
            Assert.That(spell.Range, Is.EqualTo(fire.Range));
            Assert.That(spell.Projectile.TravelSeconds(30), Is.LessThan(fire.Projectile.TravelSeconds(30)));
            var fx = spell.VisualEffects;
            Assert.That(fx.CastPrefabControlsHitTiming, Is.True);
            Assert.That(fx.CastPrefab.GetComponent<Vfx.MMOAbilityVfxProjectile>().Speed, Is.EqualTo(spell.Projectile.Speed));
            foreach (var prefab in new[] { fx.CastingPrefab, fx.CastPrefab, fx.HitPrefab })
                Assert.That(prefab.GetComponent<Vfx.MageSpellVfx>(), Is.Not.Null);
            var damage = spell.Effects.Single(e => e.EffectType == MMOAbilityEffectType.Damage);
            Assert.That(damage.DamageSchool, Is.EqualTo(MMODamageSchool.Frost));
            Assert.That(damage.FlatAmount, Is.LessThan(fire.Effects[0].FlatAmount));
            Assert.That(damage.Coefficient, Is.LessThan(fire.Effects[0].Coefficient));
        }

        [Test]
        public void Frostbolt_RepeatedHitsRefreshOneSixSecondSlow()
        {
            var spell = Resources.Load<MMORealmContent>("RPGClone/Realm/Content").FindAbility("mage_frostbolt");
            var target = Own(new GameObject("Frostbolt target"));
            var buffs = target.AddComponent<Buffs.MMOCharacterBuffController>();
            var stats = target.GetComponent<Characters.MMOCharacterIdentity>().Stats;
            for (int i = 0; i < 2; ++i)
            {
                Assert.That(buffs.ApplyTemporaryModifiers(spell, null), Is.True);
                var slow = buffs.ActiveBuffs.Single();
                Assert.That(slow.DurationSeconds, Is.EqualTo(6));
                Assert.That(slow.IsHarmful, Is.True);
                Assert.That(slow.Description, Does.Contain("Movement speed reduced by 50%"));
                Assert.That(stats.MovementSpeedMultiplier, Is.EqualTo(.5f));
                Assert.That(buffs.IsMovementPrevented, Is.False);
            }
            buffs.RemoveBuff(spell.AbilityId);
            Assert.That(stats.MovementSpeedMultiplier, Is.EqualTo(1));
        }

        private T Own<T>(T value) where T : Object { owned.Add(value); return value; }
        private static MMOItemDefinition Item(string name) => AssetDatabase.LoadAssetAtPath<MMOItemDefinition>("Assets/_Project/Configs/Items/" + name + ".asset");
        private static MMOInventorySlotSaveData Slot(int index, MMOItemDefinition item, int count) => new() { slotIndex = index, itemId = item.ItemId, quantity = count };
        private MMOCharacterSaveData Snapshot(int count) => new()
        {
            characterId = "projection-test", characterName = "Projection", level = 1, currentHealth = 50, currentMana = 50,
            inventory = new() { Slot(0, pelt, count) },
            activeQuests = new() { new() { questId = quest.QuestId, objectiveProgress = new() { count } } }
        };
        private static void AssertVisible(GameObject panel, MMOItemDefinition item)
        {
            var slot = panel.transform.Find("Slots/Inventory Slot 2");
            Assert.That(slot, Is.Not.Null);
            var icon = slot.GetComponentsInChildren<Image>(true).Single(image => image.name == "Primary Icon");
            Assert.That(icon.enabled && icon.gameObject.activeInHierarchy, Is.True);
            Assert.That(icon.sprite, Is.SameAs(item.Icon));
            Assert.That(icon.color.a, Is.GreaterThan(0));
        }
    }
}
