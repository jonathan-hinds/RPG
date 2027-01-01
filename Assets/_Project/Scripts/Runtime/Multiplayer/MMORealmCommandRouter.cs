using RPGClone.Abilities;
using RPGClone.CharacterSelection;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Loot;
using RPGClone.Quests;
using RPGClone.Services;
using RPGClone.Trainers;
using RPGClone.Vendors;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    /// <summary>Validates actor-bound intentions against authoritative runtime objects.</summary>
    public static class MMORealmCommandRouter
    {
        public static bool Execute(MMORealmActor actor, MMORealmCommand command, out string failure)
        {
            failure = null;
            if (!MMOGameplaySessionService.IsHostAuthority || actor == null || command == null) return false;
            if (command.kind != null && command.kind.StartsWith("group.")) return MMORealmGroups.Execute(actor, command, out failure);
            if (command.kind == "preferences.actionbar") return actor.SetActionBarPreferences(command.actionBarSlots);
            MMOCharacterIdentity identity = actor.GetComponent<MMOCharacterIdentity>();
            if (command.kind is "death.release" or "death.healer" or "death.recover")
            {
                if (actor.TryDeathAction(command.kind, command.index)) return true;
                failure = "You cannot do that here.";
                return false;
            }
            if (identity.Health.CurrentValue <= 0) { failure = "You cannot do that while dead."; return false; }
            if (actor.TryGetComponent(out Buffs.MMOCharacterBuffController buffs) && buffs.IsPetrified)
            {
                failure = "Unable to act while petrified.";
                return false;
            }
            MMOInventoryContainer inventory = actor.GetComponent<MMOInventoryContainer>();
            MMOCurrencyWallet wallet = actor.GetComponent<MMOCurrencyWallet>();
            MMOQuestLog quests = actor.GetComponent<MMOQuestLog>();
            MMOCharacterEquipment equipment = actor.GetComponent<MMOCharacterEquipment>();
            MMOAbilitySystem abilities = actor.GetComponent<MMOAbilitySystem>();
            var crafting = actor.GetComponent<Crafting.MMOCrafting>();
            if (crafting && crafting.Busy && command.kind is "world.begin" or "consumable.use" or "ability.use" or "attack.start")
            {
                failure = "Finish or cancel crafting first.";
                return false;
            }
            switch (command.kind)
            {
                case "bank.open":
                case "bank.deposit":
                case "bank.withdraw":
                case "bank.move":
                case "bank.equip":
                case "bank.remove":
                case "bank.unlock":
                    var patrolWorld = Characters.MMOPatrolWorld.Instance;
                    if (!patrolWorld || !patrolWorld.NearBanker(actor.transform.position))
                    { failure = "Move closer to the banker."; return false; }
                    if (actor.IsInteracting || crafting.Busy || actor.GetComponent<Combat.MMOCombatant>().IsInCombat ||
                        PlayerInteraction.MMOPlayerInteractionState.FindCurrentTrade(actor.CharacterId) != null)
                    { failure = "Finish combat, trading or crafting before banking."; return false; }
                    return command.kind == "bank.open" || actor.Bank.TryApply(command, inventory, wallet, out failure);
                case "profession.unlearn":
                    return crafting && crafting.Unlearn(Crafting.MMOProfession.FindProfession(command.id), out failure);
                case "gather.loot":
                    return crafting && crafting.ClaimGather(actor, command.id, out failure);
                case "resource.gather":
                    var resources = Crafting.MMOGatheringWorld.Instance;
                    return resources && crafting.StartGathering(resources.At(command.index), command.otherIndex, out failure);
                case "craft.start":
                    var job = Crafting.MMOProfession.FindProfession(command.id);
                    return job && !actor.IsInteracting &&
                        crafting.StartBatch(job, command.choice, command.index, out failure,
                            command.otherIndex, command.target, command.flag);
                case "craft.cancel":
                    if (!crafting.Busy) return false;
                    crafting.StopBatch("Cancelled.");
                    return true;
                case "ability.use":
                    MMOAbilityDefinition ability = actor.GetComponent<MMOCharacterPersistenceAgent>().FindAbilityById(command.id);
                    var tracker = Crafting.MMOProfession.Tracker(ability);
                    if (tracker) return !command.flag && abilities.KnowsAbility(ability) &&
                        crafting.ToggleTracking(tracker, out failure);
                    // Even a generic ability request must respect the actor's weapon timer.
                    if (ability != null && ability.IsAutoAttack)
                        return !command.flag && actor.GetComponent<MMOAutoAttackController>().StartAutoAttack(ResolveTarget(command.target), ability);
                    return command.flag
                        ? abilities.TryUseAbilityAtPosition(ability, command.position.ToVector3(), out failure)
                        : abilities.TryUseAbility(ability, ResolveTarget(command.target), out failure);
                case "ability.cancel": abilities.CancelActiveCast("Cancelled by player."); return true;
                case "attack.start":
                    var opponent = ResolveTarget(command.target);
                    if (actor.GetComponent<MMOAutoAttackController>().StartAutoAttack(opponent)) return true;
                    failure = opponent && opponent.Faction == MMOEntityFaction.Player
                        ? "You can only attack a living opponent during an active duel."
                        : "You cannot attack that target.";
                    return false;
                case "attack.stop": actor.GetComponent<MMOAutoAttackController>().StopAutoAttack(); return true;
                case "inventory.destroy":
                    if (PlayerInteraction.MMOPlayerInteractionState.FindCurrentTrade(actor.CharacterId) != null)
                    {
                        failure = "Finish trading before destroying items.";
                        return false;
                    }
                    if (inventory.TryDestroyStack(command.index, command.id, command.quantity)) return true;
                    failure = "That stack has changed. Check your bags and try again.";
                    return false;
                case "inventory.move": return inventory.TryMoveSlot(command.index, command.otherIndex);
                case "inventory.bag.equip": return inventory.TryEquipBagFromInventory(command.index, command.otherIndex);
                case "inventory.bag.unequip": return inventory.TryUnequipBagToInventory(command.index, command.otherIndex);
                case "gear.equip": return equipment.TryEquipFromInventory(inventory, command.index);
                case "gear.unequip": return equipment.TryUnequipToInventory(inventory, (MMOEquipmentSlotType)command.index, command.otherIndex);
                case "consumable.use":
                    MMOItemStack stack = inventory.GetSlot(command.index);
                    if (stack == null || stack.IsEmpty || !stack.Item.IsConsumable) return false;
                    MMOItemDefinition item = stack.Item;
                    if (command.id != item.ItemId)
                    {
                        failure = "That stack has changed. Check your bags.";
                        return false;
                    }
                    if (item.IsBrew)
                    {
                        if (abilities.IsCasting || actor.IsInteracting)
                        {
                            failure = "You are busy.";
                            return false;
                        }
                        return actor.GetComponent<Buffs.MMOCharacterBuffController>()
                            .TryDrinkBrew(inventory, command.index, item, out failure);
                    }
                    if (item.ConsumableType == MMOConsumableType.Experience)
                    {
                        MMOExperienceComponent experience = actor.GetComponent<MMOExperienceComponent>();
                        if (experience == null || experience.IsAtMaxLevel || !inventory.TryRemoveItem(item, 1)) return false;
                        actor.GetComponent<MMOAutoAttackController>()?.CancelShooting();
                        experience.AddExperience(item.ExperienceRewardAmount);
                        return true;
                    }
                    if ((item.ConsumableType == MMOConsumableType.Food || item.ConsumableType == MMOConsumableType.Water)
                        && actor.TryGetComponent(out Player.MMOPlayerMotor motor)
                        && (!motor.IsGrounded || motor.CurrentPlanarSpeed > .05f))
                    {
                        failure = "Stand still on land to eat or drink.";
                        return false;
                    }
                    if ((item.ConsumableType == MMOConsumableType.Food || item.ConsumableType == MMOConsumableType.Water) &&
                        (actor.GetComponent<MMOCombatant>().IsInCombat || abilities.IsCasting))
                    {
                        failure = "You cannot eat or drink in combat or while casting.";
                        return false;
                    }
                    if (!actor.GetComponent<MMOConsumableEffectController>().TryConsume(item)) return false;
                    if (item.ConsumableType is MMOConsumableType.Food or MMOConsumableType.Water)
                        actor.GetComponent<MMOAutoAttackController>()?.StopAutoAttack();
                    else actor.GetComponent<MMOAutoAttackController>()?.CancelShooting();
                    return inventory.TryRemoveItem(item, 1);
                case "quest.accept":
                case "quest.complete":
                case "quest.track":
                    MMOQuestDefinition quest = quests.QuestCatalog.FindById(command.id);
                    if (quest == null) return false;
                    if (command.kind == "quest.track") { quests.SetTracked(quest, command.flag); return true; }
                    string npcId = command.kind == "quest.accept" ? quest.OfferedByNpcId : quest.TurnedInToNpcId;
                    if (!NearQuestNpc(actor, npcId)) { failure = "Move closer to the quest giver."; return false; }
                    if (command.kind == "quest.accept" && (quests.GetQuestState(quest) == MMOQuestState.Accepted || quests.GetQuestState(quest) == MMOQuestState.ReadyToTurnIn || quests.GetQuestState(quest) == MMOQuestState.Completed)) return true;
                    if (command.kind == "quest.complete" && quests.GetQuestState(quest) == MMOQuestState.Completed) return true;
                    return command.kind == "quest.accept" ? quests.TryAccept(quest, out failure)
                        : quests.TryComplete(quest, MMOItemCatalog.FindLoadedById(command.choice), out failure);
                case "quest.speak":
                    if (!NearQuestNpc(actor, command.id)) { failure = "Move closer to speak to that NPC."; return false; }
                    quests.RecordSpeakToNpc(command.id);
                    return true;
                case "quest.item":
                    MMOItemDefinition questItem = MMOItemCatalog.FindLoadedById(command.id);
                    return questItem != null && inventory.CountItem(questItem) > 0 && quests.TryBeginUseQuestItem(questItem);
                case "world.begin":
                    if (!MMOSharedWorldObjectStateService.TryGetInteractable(command.id, out MMOQuestWorldInteractable beginning))
                    { failure = "This object could not be found. Update your client and reconnect."; return false; }
                    if (!beginning.IsSharedAvailable) { failure = "This object is no longer available."; return false; }
                    if (!Near(actor, beginning, beginning.InteractionDistance)) { failure = "Move closer to the object."; return false; }
                    if (!quests.CanUsePendingItemOnWorldObject(beginning.WorldObjectId, beginning.InstanceId)
                        && (beginning.LootItem == null || !quests.NeedsWorldItem(beginning.WorldObjectId, beginning.LootItem, beginning.InstanceId)))
                    { failure = "You do not need this object for an active quest."; return false; }
                    actor.BeginWorldInteraction(command.id, beginning.InteractionCastSeconds, quests.RequiresClearApproach(beginning.WorldObjectId));
                    return true;
                case "world.loot":
                case "world.use":
                    if (!MMOSharedWorldObjectStateService.TryGetInteractable(command.id, out MMOQuestWorldInteractable world))
                    { failure = "This object could not be found. Update your client and reconnect."; return false; }
                    return world.TryRealmInteraction(actor.gameObject, command.kind == "world.use", out failure);
                case "corpse.skin":
                case "corpse.loot":
                    if (!MMOEnemyController.TryGetEnemy(command.id, out MMOEnemyController enemy) || enemy == null) return false;
                    MMOLootableCorpse corpse = enemy.GetComponent<MMOLootableCorpse>();
                    if (!enemy.IsCorpse || !corpse || string.IsNullOrEmpty(command.choice) || corpse.KillId != command.choice)
                    {
                        failure = "That corpse is gone.";
                        return false;
                    }
                    if (command.kind == "corpse.skin") return crafting.StartSkinning(corpse, command.choice, out failure);
                    return corpse.TryRealmLoot(actor.gameObject, actor.CharacterId, command.index, out failure);
                case "vendor.buy":
                case "vendor.sell":
                case "vendor.trash":
                    foreach (MMOVendorNpc vendor in Object.FindObjectsByType<MMOVendorNpc>(FindObjectsSortMode.None))
                    {
                        if (vendor.VendorId != command.id || !Near(actor, vendor, vendor.InteractionDistance)) continue;
                        if (command.kind == "vendor.sell") return vendor.TrySellInventorySlot(inventory, wallet, command.index, out _, out _);
                        if (command.kind == "vendor.trash") return vendor.SellTrash(inventory, wallet) > 0;
                        if (command.index < 0 || command.index >= vendor.Stock.Count) return false;
                        return vendor.TryBuy(vendor.Stock[command.index], inventory, wallet);
                    }
                    return false;
                case "trainer.learn":
                    foreach (MMOClassTrainerNpc trainer in Object.FindObjectsByType<MMOClassTrainerNpc>(FindObjectsSortMode.None))
                    {
                        if (trainer.TrainerId != command.id || !Near(actor, trainer, trainer.InteractionDistance)) continue;
                        foreach (MMOTrainerOfferEntry offer in trainer.Offers)
                            if (offer.Id == command.choice) return trainer.TryTrain(offer, actor.gameObject, out failure);
                    }
                    return false;
                default: failure = "Unknown realm command."; return false;
            }
        }

        public static string TargetId(MMOCharacterIdentity target)
        {
            if (target == null) return string.Empty;
            if (MMOGameplaySessionService.Players.TryGetParticipant(target, out MMOPlayerParticipant participant)) return "p:" + participant.CharacterId;
            MMOEnemyController enemy = target.GetComponent<MMOEnemyController>();
            return enemy != null ? "e:" + enemy.SpawnId : string.Empty;
        }

        private static MMOCharacterIdentity ResolveTarget(string target)
        {
            if (string.IsNullOrEmpty(target)) return null;
            if (target.StartsWith("p:") && MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(target.Substring(2), out MMOPlayerParticipant player)) return player.Identity;
            if (target.StartsWith("e:") && MMOEnemyController.TryGetEnemy(target.Substring(2), out MMOEnemyController enemy)) return enemy.GetComponent<MMOCharacterIdentity>();
            return null;
        }

        private static bool NearQuestNpc(MMORealmActor actor, string id)
        {
            foreach (MMOQuestNpc npc in Object.FindObjectsByType<MMOQuestNpc>(FindObjectsSortMode.None))
                if (npc.NpcId == id && Near(actor, npc, npc.InteractionDistance)) return true;
            return false;
        }
        private static bool Near(Component actor, Component target, float distance) => (actor.transform.position - target.transform.position).sqrMagnitude <= (distance + 0.5f) * (distance + 0.5f);
    }
}
