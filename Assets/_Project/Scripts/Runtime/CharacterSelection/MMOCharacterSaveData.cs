using System;
using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Inventory;
using RPGClone.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RPGClone.CharacterSelection
{
    [Serializable]
    public sealed class MMOCharacterRosterSaveData
    {
        public List<MMOCharacterSaveData> characters = new();
    }

    [Serializable]
    public class MMOCharacterSaveData
    {
        public string characterId;
        public string accountId;
        public string characterName;
        public string normalizedCharacterName;
        public MMOPlayableRace race;
        public MMOPlayableClass characterClass;
        public string headStyleId = "head_1";
        public string faceId = "face_1";
        public string hairstyleId = "hair_1";
        public string hairColorId = "hair_black";
        public int level = 1;
        public int currentExperience;
        public int totalExperienceEarned;
        public int currentHealth;
        public int currentMana;
        public string sceneName = RPGClone.Multiplayer.MMORealmConfiguration.WorldScene;
        public Vector3SaveData position;
        public Vector3SaveData rotationEuler;
        public int copper;
        public MMOBankData bank;
        public List<MMOInventorySlotSaveData> inventory = new();
        public List<string> equippedBagItemIds = new();
        public List<MMOEquipmentSlotSaveData> equipment = new();
        public List<MMOWeaponSkillSaveEntry> weaponSkills = new();
        public Buffs.MMOBrewTimers brews;
        public long brewSavedAt;
        public List<Crafting.MMOProfessionProgress> professions = new();
        public List<string> forgottenProfessions = new();
        public List<string> learnedAbilityIds = new();
        public List<MMOActionBarSlotSaveData> actionBarSlots = new();
        public List<MMOQuestStateSaveData> activeQuests = new();
        public List<string> completedQuestIds = new();
        public string pendingUsableItemId;

        // Retire only the former test grant. Unknown IDs still fail normal load validation.
        public const string RetiredTestCoin = "lucky_copper_coin";

        public void RetireTestStock()
        {
            inventory?.RemoveAll(slot => slot?.itemId == RetiredTestCoin);
            bank?.items?.RemoveAll(slot => slot?.itemId == RetiredTestCoin);
            if (actionBarSlots == null) return;
            foreach (var slot in actionBarSlots)
                if (slot?.itemId == RetiredTestCoin && slot.bindingType == MMOActionBarSlotBindingType.Item)
                {
                    slot.itemId = "";
                    slot.bindingType = MMOActionBarSlotBindingType.Empty;
                }
        }

        public string DisplayName => string.IsNullOrWhiteSpace(characterName) ? $"{race} {characterClass}" : characterName;
    }

    [Serializable]
    public sealed class MMOInventorySlotSaveData
    {
        public int slotIndex;
        public string itemId;
        public int quantity;
    }

    [Serializable]
    public sealed class MMOEquipmentSlotSaveData
    {
        public MMOEquipmentSlotType slotType;
        public string itemId;
    }

    [Serializable]
    public sealed class MMOActionBarSlotSaveData
    {
        public int slotIndex;
        public MMOActionBarSlotBindingType bindingType;
        public string professionId;
        public string abilityId;
        public string itemId;
        public Key key = Key.None;
    }

    [Serializable]
    public sealed class MMOQuestStateSaveData
    {
        public string questId;
        public bool tracked = true;
        public List<int> objectiveProgress = new();
        public List<string> objectiveIds = new();
        public List<string> creditedTargets = new();
        public List<string> legacyCounters = new();
    }

    [Serializable]
    public struct Vector3SaveData
    {
        public float x;
        public float y;
        public float z;

        public Vector3SaveData(Vector3 value)
        {
            x = value.x;
            y = value.y;
            z = value.z;
        }

        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z);
        }
    }
}
