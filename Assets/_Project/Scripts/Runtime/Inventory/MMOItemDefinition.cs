using UnityEngine;
using System.Collections.Generic;
using RPGClone.Characters;

namespace RPGClone.Inventory
{
    public enum MMOMealEffect
    {
        StaminaAndSpirit, SpellPower, HealingPower, Armor, AttackPower, SpellCrit, Agility
    }

    [CreateAssetMenu(menuName = "RPG Clone/Inventory/Item", fileName = "Item")]
    public sealed partial class MMOItemDefinition : ScriptableObject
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
        [SerializeField] private MMOBrewEffect brewEffect;
        public MMOBrewEffect BrewEffect => brewEffect;
        public bool IsBrew => IsConsumable && consumableType is MMOConsumableType.Potion or MMOConsumableType.Elixir;
        public float CooldownSeconds => consumableType switch
        {
            MMOConsumableType.Potion => 120f,
            MMOConsumableType.Elixir => 3f,
            _ => 0f
        };
        public const float GalestrideBonus = .5f;
        public const int StarflareBonus = 10;
        public string BrewSummary => brewEffect switch
        {
            MMOBrewEffect.Regeneration => "2 health every 5 sec, even in combat",
            MMOBrewEffect.Speed => $"+{GalestrideBonus * 100:0}% movement speed",
            MMOBrewEffect.Threat => "+10% threat from attacks",
            MMOBrewEffect.Armor => "+50 armor",
            MMOBrewEffect.Healing => "+10 healing power",
            MMOBrewEffect.SpellPower => $"+{StarflareBonus} spell power",
            MMOBrewEffect.Thorns => "Melee attackers take 2 Nature damage",
            MMOBrewEffect.Quickening => "+15% melee and casting speed",
            MMOBrewEffect.GuardianSpirit => "Direct heals shield allies for 10 damage",
            _ when RestoreManaAmount == 0 => $"Restores {RestoreHealthAmount} health instantly",
            _ when RestoreHealthAmount == 0 => $"Restores {RestoreManaAmount} mana instantly",
            _ => $"Restores {RestoreHealthAmount} health and {RestoreManaAmount} mana"
        };
        public string BrewDuration => consumeDurationSeconds >= 60
            ? $"{consumeDurationSeconds / 60:0} min" : $"{consumeDurationSeconds:0} sec";
        public string BrewDescription => brewEffect switch
        {
            MMOBrewEffect.None => BrewSummary + ".",
            MMOBrewEffect.Thorns => $"For {BrewDuration}, return 2 Nature damage to melee attackers, generating threat.",
            MMOBrewEffect.GuardianSpirit => $"For {BrewDuration}, direct heals shield the recipient for 8 sec. Absorbs up to 10 damage. Refreshes without stacking.",
            _ => $"{BrewSummary} for {BrewDuration}."
        };
        public string BrewTooltip => $"Use: {BrewDescription} " + (consumableType == MMOConsumableType.Potion
            ? "Shares a 2 min cooldown with other potions." : "Shares a 3 sec cooldown with other elixirs.");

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
        [SerializeField] private MMOMealEffect mealEffect;
        public MMOMealEffect MealEffect => mealEffect;
        public int WellFedBonus => wellFedBonus;
        public void SetWellFedBonus(int amount, MMOMealEffect effect = MMOMealEffect.StaminaAndSpirit)
        {
            wellFedBonus = Mathf.Max(0, amount);
            mealEffect = effect;
        }

        public string MealBonusText => mealEffect switch
        {
            MMOMealEffect.SpellPower => $"+{wellFedBonus} Spell Power",
            MMOMealEffect.HealingPower => $"+{wellFedBonus} Healing Power",
            MMOMealEffect.Armor => $"+{wellFedBonus} Armor",
            MMOMealEffect.AttackPower => $"+{wellFedBonus} Attack Power",
            MMOMealEffect.SpellCrit => $"+{wellFedBonus}% Spell Crit",
            MMOMealEffect.Agility => $"+{wellFedBonus} Agility",
            _ => $"+{wellFedBonus} Stamina and Spirit"
        };
        public string WellFedText => wellFedBonus > 0
            ? $" Eat for 10 sec to become Well Fed, gaining {MealBonusText} for 15 min."
            : string.Empty;

        public string ItemId => string.IsNullOrWhiteSpace(itemId) ? name : itemId;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
        public string Description => description;
        public MMOItemType ItemType => itemType;

        // Base armor, shield block and listed weapon damage are standard equipment values.
        // Enchants can add bonuses even to otherwise plain gear.
        public MMOItemQuality Quality => IsEquipment && (Enchantment?.magnitude > 0 || HasBonusStats(statBonuses))
            ? MMOItemQuality.Uncommon
            : quality;

        private static bool HasBonusStats(MMOCharacterStats stats) => stats != null &&
            (stats.Stamina > 0 || stats.Strength > 0 || stats.Agility > 0 || stats.Intellect > 0 ||
             stats.Spirit > 0 || stats.BaseAttackPower > 0 || stats.SpellDamage > 0 || stats.HealingPower > 0);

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
            Sprite newIcon = null,
            MMOBrewEffect newBrewEffect = MMOBrewEffect.None)
        {
            Configure(newItemId, newDisplayName, newDescription, MMOItemType.Consumable, newQuality, newMaxStackSize, newVendorValueCopper, newIcon);
            consumableType = newConsumableType;
            brewEffect = newBrewEffect;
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

            // Keep the serialized value in sync for installers and catalog readers.
            if (HasBonusStats(statBonuses)) quality = MMOItemQuality.Uncommon;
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

        internal static bool IsTwoHandedWeaponType(MMOWeaponType type)
        {
            return type == MMOWeaponType.TwoHandSword || type == MMOWeaponType.TwoHandMace || type == MMOWeaponType.Staff;
        }
    }
}
