using UnityEngine;
using System.Collections.Generic;
using RPGClone.Characters;

namespace RPGClone.Inventory
{
    [CreateAssetMenu(menuName = "RPG Clone/Inventory/Item", fileName = "Item")]
    public sealed class MMOItemDefinition : ScriptableObject
    {
        [SerializeField] private string itemId = "item";
        [SerializeField] private string displayName = "Item";
        [SerializeField, TextArea] private string description;
        [SerializeField] private MMOItemType itemType = MMOItemType.Trash;
        [SerializeField] private MMOItemQuality quality = MMOItemQuality.Poor;
        [Header("Presentation")]
        [Tooltip("Square item thumbnail used by inventory, loot, rewards, vendor, equipment, and action bar UI.")]
        [SerializeField] private Sprite icon;
        [SerializeField, Min(1)] private int maxStackSize = 20;
        [SerializeField, Min(0)] private int vendorValueCopper;
        [Header("Container")]
        [SerializeField, Min(0)] private int containerSlotCount;
        [Header("Consumable")]
        [SerializeField] private MMOConsumableType consumableType = MMOConsumableType.None;
        [SerializeField, Min(0)] private int restoreHealthAmount;
        [SerializeField, Min(0)] private int restoreManaAmount;
        [SerializeField, Min(0)] private int experienceRewardAmount;
        [SerializeField, Min(0.1f)] private float consumeDurationSeconds = 10f;
        [SerializeField] private bool requiresStationary = true;
        [Header("Equipment")]
        [SerializeField] private MMOEquipmentSlotType equipmentSlot = MMOEquipmentSlotType.Chest;
        [SerializeField] private MMOArmorWeight armorWeight = MMOArmorWeight.Cloth;
        [SerializeField, Min(1)] private int requiredLevel = 1;
        [SerializeField] private MMOCharacterStats statBonuses = new();
        [SerializeField] private MMOEquipmentVisualDefinition equipmentVisual;
        [Header("Weapon And Shield")]
        [SerializeField] private MMOWeaponType weaponType = MMOWeaponType.None;
        [SerializeField, Min(0f)] private float weaponMinDamage;
        [SerializeField, Min(0f)] private float weaponMaxDamage;
        [SerializeField, Min(0.1f)] private float weaponSpeedSeconds = 2f;
        [SerializeField, Min(0)] private int shieldBlockValue;
        [Tooltip("Leave empty to let every class equip this item. Use this for class-specific weapon and shield rewards.")]
        [SerializeField] private List<MMOPlayableClass> allowedClasses = new();

        [SerializeField, Min(0)] private int wellFedBonus;
        public int WellFedBonus => wellFedBonus;
        public void SetWellFedBonus(int amount) => wellFedBonus = Mathf.Max(0, amount);
        public string WellFedText => wellFedBonus > 0
            ? $" Eat for 10 sec to become Well Fed, gaining {wellFedBonus} Stamina and Spirit for 15 min."
            : string.Empty;

        public string ItemId => string.IsNullOrWhiteSpace(itemId) ? name : itemId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public MMOItemType ItemType => itemType;
        public MMOItemQuality Quality => quality;
        public Sprite Icon => icon;
        public int MaxStackSize => Mathf.Max(1, maxStackSize);
        public int VendorValueCopper => vendorValueCopper;
        public int ContainerSlotCount => IsContainer ? Mathf.Max(1, containerSlotCount) : 0;
        public MMOConsumableType ConsumableType => consumableType;
        public int RestoreHealthAmount => Mathf.Max(0, restoreHealthAmount);
        public int RestoreManaAmount => Mathf.Max(0, restoreManaAmount);
        public int ExperienceRewardAmount => Mathf.Max(0, experienceRewardAmount);
        public float ConsumeDurationSeconds => Mathf.Max(0.1f, consumeDurationSeconds);
        public bool RequiresStationary => requiresStationary;
        public MMOEquipmentSlotType EquipmentSlot => equipmentSlot;
        public MMOArmorWeight ArmorWeight => armorWeight;
        public int RequiredLevel => Mathf.Max(1, requiredLevel);
        public MMOCharacterStats StatBonuses => statBonuses;
        public MMOEquipmentVisualDefinition EquipmentVisual => equipmentVisual;
        public MMOWeaponType WeaponType => weaponType;
        [SerializeField] private Abilities.MMODamageSchool wandSchool;
        public bool IsWand => IsWeapon && weaponType == MMOWeaponType.Wand;
        public Abilities.MMODamageSchool WandSchool => wandSchool;
        public void SetWandSchool(Abilities.MMODamageSchool school) => wandSchool = school;
        public float WeaponMinDamage => Mathf.Max(0f, weaponMinDamage);
        public float WeaponMaxDamage => Mathf.Max(WeaponMinDamage, weaponMaxDamage);
        public float WeaponSpeedSeconds => Mathf.Max(0.1f, weaponSpeedSeconds);
        public int ShieldBlockValue => Mathf.Max(0, shieldBlockValue);
        public IReadOnlyList<MMOPlayableClass> AllowedClasses => allowedClasses;
        public bool IsEquipment => itemType == MMOItemType.Equipment;
        public bool IsContainer => itemType == MMOItemType.Container && containerSlotCount > 0;
        public bool IsConsumable => itemType == MMOItemType.Consumable && consumableType != MMOConsumableType.None;
        public bool IsWeapon => IsEquipment && weaponType != MMOWeaponType.None && weaponType != MMOWeaponType.Shield;
        public bool IsShield => IsEquipment && weaponType == MMOWeaponType.Shield;
        public bool IsTwoHandedWeapon => IsTwoHandedWeaponType(weaponType);
        public float WeaponDps => IsWeapon ? (WeaponMinDamage + WeaponMaxDamage) * 0.5f / WeaponSpeedSeconds : 0f;

        public void Configure(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemType newItemType,
            MMOItemQuality newQuality,
            int newMaxStackSize,
            int newVendorValueCopper,
            Sprite newIcon = null)
        {
            itemId = string.IsNullOrWhiteSpace(newItemId) ? name : newItemId;
            displayName = string.IsNullOrWhiteSpace(newDisplayName) ? itemId : newDisplayName;
            description = newDescription;
            itemType = newItemType;
            quality = newQuality;
            maxStackSize = Mathf.Max(1, newMaxStackSize);
            vendorValueCopper = Mathf.Max(0, newVendorValueCopper);
            icon = newIcon;
            if (itemType != MMOItemType.Container)
            {
                containerSlotCount = 0;
            }

            if (itemType != MMOItemType.Consumable)
            {
                consumableType = MMOConsumableType.None;
                restoreHealthAmount = 0;
                restoreManaAmount = 0;
                experienceRewardAmount = 0;
            }
        }

        public void ConfigureConsumable(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemQuality newQuality,
            int newMaxStackSize,
            int newVendorValueCopper,
            MMOConsumableType newConsumableType,
            int newRestoreHealthAmount,
            int newRestoreManaAmount,
            float newConsumeDurationSeconds,
            bool newRequiresStationary = true,
            Sprite newIcon = null)
        {
            Configure(newItemId, newDisplayName, newDescription, MMOItemType.Consumable, newQuality, newMaxStackSize, newVendorValueCopper, newIcon);
            consumableType = newConsumableType;
            restoreHealthAmount = Mathf.Max(0, newRestoreHealthAmount);
            restoreManaAmount = Mathf.Max(0, newRestoreManaAmount);
            experienceRewardAmount = 0;
            consumeDurationSeconds = Mathf.Max(0.1f, newConsumeDurationSeconds);
            requiresStationary = newRequiresStationary;
        }

        public void ConfigureContainer(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemQuality newQuality,
            int newContainerSlotCount,
            int newVendorValueCopper,
            Sprite newIcon = null)
        {
            Configure(
                newItemId,
                newDisplayName,
                newDescription,
                MMOItemType.Container,
                newQuality,
                1,
                newVendorValueCopper,
                newIcon);
            containerSlotCount = Mathf.Max(1, newContainerSlotCount);
        }

        public void ConfigureExperienceConsumable(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemQuality newQuality,
            int newMaxStackSize,
            int newVendorValueCopper,
            int newExperienceRewardAmount,
            Sprite newIcon = null)
        {
            ConfigureConsumable(
                newItemId,
                newDisplayName,
                newDescription,
                newQuality,
                newMaxStackSize,
                newVendorValueCopper,
                MMOConsumableType.Experience,
                0,
                0,
                0.1f,
                false,
                newIcon);
            experienceRewardAmount = Mathf.Max(0, newExperienceRewardAmount);
        }

        public void ConfigureEquipment(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemQuality newQuality,
            MMOEquipmentSlotType newEquipmentSlot,
            MMOArmorWeight newArmorWeight,
            MMOCharacterStats newStatBonuses,
            int newVendorValueCopper,
            Sprite newIcon = null)
        {
            Configure(newItemId, newDisplayName, newDescription, MMOItemType.Equipment, newQuality, 1, newVendorValueCopper, newIcon);
            equipmentSlot = newEquipmentSlot;
            armorWeight = newArmorWeight;
            statBonuses ??= new MMOCharacterStats();
            if (newStatBonuses != null)
            {
                statBonuses.CopyFrom(newStatBonuses);
            }
            else
            {
                statBonuses.Configure(0, 0, 0, 0, 0, 0, 0, 0, 0f, 0f, 2f, 3f);
            }

            weaponType = MMOWeaponType.None;
            weaponMinDamage = 0f;
            weaponMaxDamage = 0f;
            weaponSpeedSeconds = 2f;
            shieldBlockValue = 0;
            allowedClasses = new List<MMOPlayableClass>();
        }

        public void SetEquipmentVisual(MMOEquipmentVisualDefinition newEquipmentVisual)
        {
            equipmentVisual = newEquipmentVisual;
        }

        public void SetRequiredLevel(int newRequiredLevel)
        {
            requiredLevel = Mathf.Max(1, newRequiredLevel);
        }

        public void ConfigureWeapon(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemQuality newQuality,
            MMOWeaponType newWeaponType,
            float newMinDamage,
            float newMaxDamage,
            float newSpeedSeconds,
            MMOCharacterStats newStatBonuses,
            int newVendorValueCopper,
            IEnumerable<MMOPlayableClass> newAllowedClasses = null,
            Sprite newIcon = null)
        {
            MMOEquipmentSlotType slot = newWeaponType switch
            {
                MMOWeaponType.Wand => MMOEquipmentSlotType.Ranged,
                MMOWeaponType.Shield => MMOEquipmentSlotType.OffHand,
                _ => MMOEquipmentSlotType.MainHand
            };
            ConfigureEquipment(newItemId, newDisplayName, newDescription, newQuality, slot, MMOArmorWeight.Cloth, newStatBonuses, newVendorValueCopper, newIcon);
            weaponType = newWeaponType;
            weaponMinDamage = Mathf.Max(0f, newMinDamage);
            weaponMaxDamage = Mathf.Max(weaponMinDamage, newMaxDamage);
            weaponSpeedSeconds = Mathf.Max(0.1f, newSpeedSeconds);
            shieldBlockValue = 0;
            SetAllowedClasses(newAllowedClasses);
        }

        public void ConfigureShield(
            string newItemId,
            string newDisplayName,
            string newDescription,
            MMOItemQuality newQuality,
            int newArmor,
            int newBlockValue,
            MMOCharacterStats newStatBonuses,
            int newVendorValueCopper,
            IEnumerable<MMOPlayableClass> newAllowedClasses = null,
            Sprite newIcon = null)
        {
            MMOCharacterStats combinedStats = new();
            combinedStats.Configure(0, 0, 0, 0, 0, 0, 0, 0, 0f, 0f, 2f, 3f);
            if (newStatBonuses != null)
            {
                combinedStats.CopyFrom(newStatBonuses);
            }

            combinedStats.AddValues(0, 0, 0, 0, 0, newArmor, 0, 0, 0f, 0f);
            ConfigureEquipment(newItemId, newDisplayName, newDescription, newQuality, MMOEquipmentSlotType.OffHand, MMOArmorWeight.Mail, combinedStats, newVendorValueCopper, newIcon);
            weaponType = MMOWeaponType.Shield;
            weaponMinDamage = 0f;
            weaponMaxDamage = 0f;
            weaponSpeedSeconds = 2f;
            shieldBlockValue = Mathf.Max(0, newBlockValue);
            SetAllowedClasses(newAllowedClasses);
        }

        public bool CanClassEquip(MMOPlayableClass characterClass)
        {
            return allowedClasses == null || allowedClasses.Count == 0 || allowedClasses.Contains(characterClass);
        }

        private void SetAllowedClasses(IEnumerable<MMOPlayableClass> newAllowedClasses)
        {
            allowedClasses = newAllowedClasses != null ? new List<MMOPlayableClass>(newAllowedClasses) : new List<MMOPlayableClass>();
        }

        private static bool IsTwoHandedWeaponType(MMOWeaponType type)
        {
            return type == MMOWeaponType.TwoHandSword || type == MMOWeaponType.TwoHandMace || type == MMOWeaponType.Staff;
        }
    }
}
