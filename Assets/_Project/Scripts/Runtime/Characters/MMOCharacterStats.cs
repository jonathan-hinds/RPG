using System;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Characters
{
    [Serializable]
    public sealed class MMOCharacterStats
    {
        private const int HealthPerStamina = 10;
        private const int ManaPerIntellect = 15;
        private const float HealthRegenPerSpiritPerSecond = 0.35f;
        private const float ManaRegenPerSpiritPerSecond = 0.18f;
        private const float AgilityPerMeleeCriticalPercent = 20f;
        private const float AgilityPerDodgePercent = 20f;
        private const float BaseMeleeCriticalStrikeChance = 5f;
        private const float BaseSpellCriticalStrikeChance = 5f;
        private const float BaseDodgeChance = 3f;

        [Header("Primary")]
        [SerializeField, Min(0)] private int stamina = 10;
        [SerializeField, Min(0)] private int strength = 10;
        [SerializeField, Min(0)] private int agility = 10;
        [SerializeField, Min(0)] private int intellect = 10;
        [SerializeField, Min(0)] private int spirit = 10;

        [Header("Combat")]
        [SerializeField, Min(0)] private int armor;
        [SerializeField, Min(0)] private int attackPower = 8;
        [SerializeField, Min(0), Tooltip("Adds equally to spell damage and healing.")] private int spellPower;
        [SerializeField, Min(0), Tooltip("Extra damage only. For split bonuses, enter the damage and healing amounts separately.")] private int spellDamage;
        [SerializeField, Min(0), Tooltip("Extra healing only, in addition to shared Spell Power.")] private int healingPower;
        [SerializeField, Min(0f)] private float meleeMinDamage = 4f;
        [SerializeField, Min(0f)] private float meleeMaxDamage = 7f;
        [SerializeField, Min(0.1f)] private float meleeAttackSpeed = 2f;
        [SerializeField, Min(0.1f)] private float meleeRange = 3f;

        [NonSerialized] private int runtimeAttackPowerBonus;
        [NonSerialized] private float runtimeAttackPowerMultiplier = 1f;
        [NonSerialized] private float runtimeAttackSpeedMultiplier = 1f;
        [NonSerialized] private float runtimeHealthRegenMultiplier = 1f;
        [NonSerialized] private float runtimeManaRegenMultiplier = 1f;
        [NonSerialized] private float runtimeMovementSpeedMultiplier = 1f;
        [NonSerialized] private MMOPlayableClass derivedStatClass = MMOPlayableClass.Warrior;

        [NonSerialized] internal MMOItemDefinition wellFed;
        private int MealBonus(MMOMealEffect effect) => wellFed && wellFed.MealEffect == effect ? wellFed.WellFedBonus : 0;
        [NonSerialized] internal int enchantMovement, enchantHaste, manaPerFive, enchantBlock, enchantMeleeCrit;
        public int BlockChanceBonus => enchantBlock + (protectiveStance ? (braced ? 55 : 15) : 0);
        [NonSerialized] internal bool braced;
        [NonSerialized] internal int totemIntellect, totemStrength, totemBlock, totemMana;
        public int ManaPerFive => manaPerFive + totemMana;
        [NonSerialized] internal int bonusArmor, bonusHealing, bonusSpellPower;
        [NonSerialized] internal float bonusAttackThreat, bonusMovement, bonusHaste;
        [NonSerialized] internal bool protectiveStance;
        public float AttackThreatMultiplier => (1f + bonusAttackThreat) * (protectiveStance ? 2f : 1f);
        public int Stamina => stamina + MealBonus(MMOMealEffect.StaminaAndSpirit);
        public int Strength => strength + totemStrength;
        public int Agility => agility + MealBonus(MMOMealEffect.Agility);
        public int Intellect => intellect + totemIntellect;
        public int Spirit => spirit + MealBonus(MMOMealEffect.StaminaAndSpirit);
        public int BaseArmor => armor;
        public int BaseAttackPower => attackPower;
        public int BaseSpellPower => spellPower;
        public int Armor => armor + Agility * 2 + bonusArmor + MealBonus(MMOMealEffect.Armor);
        public int AttackPower => Mathf.RoundToInt(
            (attackPower + Strength * GetAttackPowerPerStrength(derivedStatClass) + runtimeAttackPowerBonus + MealBonus(MMOMealEffect.AttackPower))
            * Mathf.Max(0.1f, runtimeAttackPowerMultiplier));
        public int SpellPower => spellPower + bonusSpellPower + MealBonus(MMOMealEffect.SpellPower);
        public int SpellDamage => SpellPower + spellDamage;
        public int HealingPower => SpellPower + healingPower + bonusHealing + MealBonus(MMOMealEffect.HealingPower);
        public float MeleeMinDamage => meleeMinDamage;
        public float MeleeMaxDamage => Mathf.Max(meleeMinDamage, meleeMaxDamage);
        public float BaseMeleeAttackSpeed => meleeAttackSpeed;
        public float MeleeAttackSpeed => BaseMeleeAttackSpeed / AttackSpeedMultiplier;
        public float AttackSpeedMultiplier => Mathf.Max(0.1f, runtimeAttackSpeedMultiplier * (1f + bonusHaste + enchantHaste * .01f));
        [NonSerialized] internal float castingSpeedDebuff = 1f;
        public float CastSpeedMultiplier => Mathf.Max(.1f, castingSpeedDebuff * (1f + bonusHaste));
        public float MeleeRange => meleeRange;
        public int MaxHealthBonus => Stamina * HealthPerStamina;
        public int MaxManaBonus => Intellect * ManaPerIntellect;
        // Caster profiles gain two or three Spirit per level for mana recovery.
        // Keep the starter rate, but do not give every point the Warrior health return.
        public float HealthRegenPerSecond
        {
            get
            {
                float rate = derivedStatClass switch
                {
                    MMOPlayableClass.Mage => .07f,
                    MMOPlayableClass.Shaman => .14f,
                    _ => HealthRegenPerSpiritPerSecond
                };
                int starter = Mathf.Min(8, Spirit);
                return (starter * HealthRegenPerSpiritPerSecond + (Spirit - starter) * rate)
                    * Mathf.Max(.1f, runtimeHealthRegenMultiplier);
            }
        }
        public float ManaRegenPerSecond => (Spirit * ManaRegenPerSpiritPerSecond + Intellect * 0.03f) * Mathf.Max(0.1f, runtimeManaRegenMultiplier);
        public float MovementSpeedMultiplier => Mathf.Max(0.1f, runtimeMovementSpeedMultiplier * (1f + bonusMovement + enchantMovement * .01f));
        public float CriticalStrikeChance => Mathf.Clamp(
            BaseMeleeCriticalStrikeChance + enchantMeleeCrit + Agility / AgilityPerMeleeCriticalPercent,
            0f,
            75f);
        public float SpellCriticalStrikeChance => Mathf.Clamp(
            BaseSpellCriticalStrikeChance + MealBonus(MMOMealEffect.SpellCrit) + Intellect / GetIntellectPerSpellCriticalPercent(derivedStatClass),
            0f,
            75f);
        public float DodgeChance => Mathf.Clamp(
            BaseDodgeChance + Agility / AgilityPerDodgePercent,
            0f,
            75f);

        public void Configure(
            int newStamina,
            int newStrength,
            int newAgility,
            int newIntellect,
            int newSpirit,
            int newArmor,
            int newAttackPower,
            int newSpellPower,
            float newMeleeMinDamage,
            float newMeleeMaxDamage,
            float newMeleeAttackSpeed,
            float newMeleeRange,
            int newHealingPower = 0,
            int newSpellDamage = 0)
        {
            SetValues(
                newStamina,
                newStrength,
                newAgility,
                newIntellect,
                newSpirit,
                newArmor,
                newAttackPower,
                newSpellPower,
                newHealingPower,
                newSpellDamage,
                newMeleeMinDamage,
                newMeleeMaxDamage,
                newMeleeAttackSpeed,
                newMeleeRange,
                true);
        }

        public void CopyFrom(MMOCharacterStats source)
        {
            if (source == null)
            {
                return;
            }

            enchantMovement = source.enchantMovement;
            enchantHaste = source.enchantHaste;
            manaPerFive = source.manaPerFive;
            enchantBlock = source.enchantBlock;
            enchantMeleeCrit = source.enchantMeleeCrit;
            Configure(
                source.stamina,
                source.strength,
                source.agility,
                source.intellect,
                source.spirit,
                source.armor,
                source.attackPower,
                source.spellPower,
                source.meleeMinDamage,
                source.meleeMaxDamage,
                source.meleeAttackSpeed,
                source.meleeRange,
                source.healingPower,
                source.spellDamage);
        }

        public void Add(MMOCharacterStats source)
        {
            if (source == null)
            {
                return;
            }

            enchantMovement += source.enchantMovement;
            enchantHaste += source.enchantHaste;
            manaPerFive += source.manaPerFive;
            enchantBlock += source.enchantBlock;
            enchantMeleeCrit += source.enchantMeleeCrit;
            SetValues(
                stamina + source.stamina,
                strength + source.strength,
                agility + source.agility,
                intellect + source.intellect,
                spirit + source.spirit,
                armor + source.armor,
                attackPower + source.attackPower,
                spellPower + source.spellPower,
                healingPower + source.healingPower,
                spellDamage + source.spellDamage,
                meleeMinDamage + source.meleeMinDamage,
                meleeMaxDamage + source.meleeMaxDamage,
                meleeAttackSpeed,
                meleeRange,
                false);
        }

        public void Subtract(MMOCharacterStats source)
        {
            if (source == null)
            {
                return;
            }

            enchantMovement -= source.enchantMovement;
            enchantHaste -= source.enchantHaste;
            manaPerFive -= source.manaPerFive;
            enchantBlock -= source.enchantBlock;
            enchantMeleeCrit -= source.enchantMeleeCrit;
            SetValues(
                stamina - source.stamina,
                strength - source.strength,
                agility - source.agility,
                intellect - source.intellect,
                spirit - source.spirit,
                armor - source.armor,
                attackPower - source.attackPower,
                spellPower - source.spellPower,
                healingPower - source.healingPower,
                spellDamage - source.spellDamage,
                meleeMinDamage - source.meleeMinDamage,
                meleeMaxDamage - source.meleeMaxDamage,
                meleeAttackSpeed,
                meleeRange,
                false);
        }

        public void AddValues(
            int staminaBonus,
            int strengthBonus,
            int agilityBonus,
            int intellectBonus,
            int spiritBonus,
            int armorBonus,
            int attackPowerBonus,
            int spellPowerBonus,
            float meleeMinDamageBonus,
            float meleeMaxDamageBonus,
            int healingPowerBonus = 0,
            int spellDamageBonus = 0)
        {
            SetValues(
                stamina + staminaBonus,
                strength + strengthBonus,
                agility + agilityBonus,
                intellect + intellectBonus,
                spirit + spiritBonus,
                armor + armorBonus,
                attackPower + attackPowerBonus,
                spellPower + spellPowerBonus,
                healingPower + healingPowerBonus,
                spellDamage + spellDamageBonus,
                meleeMinDamage + meleeMinDamageBonus,
                meleeMaxDamage + meleeMaxDamageBonus,
                meleeAttackSpeed,
                meleeRange,
                false);
        }

        public void SetDerivedStatContext(MMOPlayableClass characterClass)
        {
            derivedStatClass = characterClass;
        }

        public void SetRuntimeModifiers(int attackPowerBonusValue, float attackPowerMultiplierValue, float attackSpeedMultiplierValue, float healthRegenMultiplierValue)
        {
            SetRuntimeModifiers(attackPowerBonusValue, attackPowerMultiplierValue, attackSpeedMultiplierValue, healthRegenMultiplierValue, 1f);
        }

        public void SetRuntimeModifiers(int attackPowerBonusValue, float attackPowerMultiplierValue, float attackSpeedMultiplierValue, float healthRegenMultiplierValue, float manaRegenMultiplierValue)
        {
            SetRuntimeModifiers(attackPowerBonusValue, attackPowerMultiplierValue, attackSpeedMultiplierValue, healthRegenMultiplierValue, manaRegenMultiplierValue, 1f);
        }

        public void SetRuntimeModifiers(int attackPowerBonusValue, float attackPowerMultiplierValue, float attackSpeedMultiplierValue, float healthRegenMultiplierValue, float manaRegenMultiplierValue, float movementSpeedMultiplierValue)
        {
            runtimeAttackPowerBonus = Mathf.Max(0, attackPowerBonusValue);
            runtimeAttackPowerMultiplier = Mathf.Max(0.1f, attackPowerMultiplierValue);
            runtimeAttackSpeedMultiplier = Mathf.Max(0.1f, attackSpeedMultiplierValue);
            runtimeHealthRegenMultiplier = Mathf.Max(0.1f, healthRegenMultiplierValue);
            runtimeManaRegenMultiplier = Mathf.Max(0.1f, manaRegenMultiplierValue);
            runtimeMovementSpeedMultiplier = Mathf.Max(0.1f, movementSpeedMultiplierValue);
        }

        private void SetValues(
            int newStamina,
            int newStrength,
            int newAgility,
            int newIntellect,
            int newSpirit,
            int newArmor,
            int newAttackPower,
            int newSpellPower,
            int newHealingPower,
            int newSpellDamage,
            float newMeleeMinDamage,
            float newMeleeMaxDamage,
            float newMeleeAttackSpeed,
            float newMeleeRange,
            bool resetRuntimeModifiers)
        {
            stamina = Mathf.Max(0, newStamina);
            strength = Mathf.Max(0, newStrength);
            agility = Mathf.Max(0, newAgility);
            intellect = Mathf.Max(0, newIntellect);
            spirit = Mathf.Max(0, newSpirit);
            armor = Mathf.Max(0, newArmor);
            attackPower = Mathf.Max(0, newAttackPower);
            spellPower = Mathf.Max(0, newSpellPower);
            healingPower = Mathf.Max(0, newHealingPower);
            spellDamage = Mathf.Max(0, newSpellDamage);
            meleeMinDamage = Mathf.Max(0f, newMeleeMinDamage);
            meleeMaxDamage = Mathf.Max(meleeMinDamage, newMeleeMaxDamage);
            meleeAttackSpeed = Mathf.Max(0.1f, newMeleeAttackSpeed);
            meleeRange = Mathf.Max(0.1f, newMeleeRange);
            if (resetRuntimeModifiers)
            {
                SetRuntimeModifiers(0, 1f, 1f, 1f, 1f, 1f);
            }
        }

        private static int GetAttackPowerPerStrength(MMOPlayableClass characterClass)
        {
            return characterClass == MMOPlayableClass.Warrior || characterClass == MMOPlayableClass.Shaman ? 2 : 1;
        }

        private static float GetIntellectPerSpellCriticalPercent(MMOPlayableClass characterClass)
        {
            return characterClass switch
            {
                MMOPlayableClass.Mage => 59.5f,
                MMOPlayableClass.Shaman => 59.2f,
                _ => 60f
            };
        }
    }
}
