using System;
using RPGClone.Characters;
using RPGClone.Combat;
using UnityEngine;

namespace RPGClone.Abilities
{
    [Serializable]
    public sealed class MMOAbilityEffectDefinition
    {
        [SerializeField] private MMOAbilityEffectType effectType = MMOAbilityEffectType.Damage;
        [SerializeField] private MMOAbilityAmountSource amountSource = MMOAbilityAmountSource.Flat;
        [SerializeField] private MMODamageSchool damageSchool = MMODamageSchool.Physical;
        [SerializeField, Min(0f)] private float flatAmount = 1f;
        [SerializeField, Min(0f)] private float coefficient = 1f;
        [SerializeField, Min(0f)] private float weaponDpsCoefficient;
        [SerializeField, Min(0f)] private float durationSeconds;
        [SerializeField, Min(0)] private int attackPowerBonus;
        [SerializeField, Min(0.1f)] private float attackPowerMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float attackSpeedMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float healthRegenMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float manaRegenMultiplier = 1f;
        [SerializeField, Min(0.1f)] private float movementSpeedMultiplier = 1f;
        [SerializeField, Range(0f, 1f)] private float damageTakenAsManaPercent;
        [SerializeField, Range(0f, 1f)] private float meleeDamageFromMaximumManaPercent;
        [SerializeField] private bool preventsMovement;
        [SerializeField] private bool harmfulEffect;
        [SerializeField, Min(0.1f)] private float tickSeconds = 1f;
        [SerializeField, Min(1)] private int stackLimit = 1;
        [SerializeField, Min(0.1f)] private float chargeSpeed = 18f;
        [SerializeField, Min(0.1f)] private float chargeStopDistance = 2.5f;
        [SerializeField, Min(0f)] private float chargeImpactDelaySeconds = 0.18f;

        public MMOAbilityEffectType EffectType => effectType;
        public MMOAbilityAmountSource AmountSource => amountSource;
        public MMODamageSchool DamageSchool => damageSchool;
        public float FlatAmount => flatAmount;
        public float Coefficient => coefficient;
        public float WeaponDpsCoefficient => weaponDpsCoefficient;
        public bool IsPeriodicHeal => effectType == MMOAbilityEffectType.Heal && durationSeconds > 0f;
        public float DurationSeconds => durationSeconds;
        public int AttackPowerBonus => attackPowerBonus;
        public float AttackPowerMultiplier => attackPowerMultiplier;
        public float AttackSpeedMultiplier => attackSpeedMultiplier;
        public float HealthRegenMultiplier => healthRegenMultiplier;
        public float ManaRegenMultiplier => Mathf.Max(0.1f, manaRegenMultiplier);
        public float MovementSpeedMultiplier => Mathf.Max(0.1f, movementSpeedMultiplier);
        public float DamageTakenAsManaPercent => Mathf.Clamp01(damageTakenAsManaPercent);
        public float MeleeDamageFromMaximumManaPercent => Mathf.Clamp01(meleeDamageFromMaximumManaPercent);
        public bool PreventsMovement => preventsMovement;
        public bool HarmfulEffect => harmfulEffect;
        public float TickSeconds => Mathf.Max(0.1f, tickSeconds);
        public int StackLimit => Mathf.Max(1, stackLimit);
        public float ChargeSpeed => Mathf.Max(0.1f, chargeSpeed);
        public float ChargeStopDistance => Mathf.Max(0.1f, chargeStopDistance);
        public float ChargeImpactDelaySeconds => Mathf.Max(0f, chargeImpactDelaySeconds);

        private float SpellPowerBonus(MMOCharacterStats stats)
        {
            int power = effectType switch
            {
                MMOAbilityEffectType.Heal => stats.HealingPower,
                MMOAbilityEffectType.TemporaryStatModifier => stats.SpellPower,
                _ => stats.SpellDamage
            };
            return power * coefficient;
        }

        // Instant attacks and bleeds use the weapon's listed DPS. Their AP term is already explicit.
        private float AttackPowerAmount(MMOCharacterIdentity caster)
        {
            float amount = caster.Stats.AttackPower * coefficient;
            if (weaponDpsCoefficient <= 0f) return amount;
            var weapon = MMOCombatResolver.GetWeaponSnapshot(caster);
            return amount + weaponDpsCoefficient * (weapon.MinDamage + weapon.MaxDamage) * .5f / weapon.SpeedSeconds;
        }

        public int CalculateAmount(MMOCharacterIdentity caster)
        {
            MMOCharacterStats stats = caster != null ? caster.Stats : null;
            float amount = flatAmount;

            if (stats != null)
            {
                amount += amountSource switch
                {
                    MMOAbilityAmountSource.WeaponDamage => MMOCombatResolver.RollSwing(caster, coefficient),
                    MMOAbilityAmountSource.AttackPower => AttackPowerAmount(caster),
                    MMOAbilityAmountSource.BlockValue => MMOCombatResolver.GetBlockValue(caster),
                    MMOAbilityAmountSource.SpellPower => SpellPowerBonus(stats),
                    _ => 0f
                };
            }

            return Mathf.Max(0, Mathf.RoundToInt(amount));
        }

        public MMOAbilityAmountRange CalculateAmountRange(MMOCharacterIdentity caster)
        {
            MMOCharacterStats stats = caster != null ? caster.Stats : null;
            float minimum = flatAmount;
            float maximum = flatAmount;

            if (stats != null)
            {
                switch (amountSource)
                {
                    case MMOAbilityAmountSource.WeaponDamage:
                        return MMOCombatResolver.CalculateWeaponDamageRange(caster, this);
                    case MMOAbilityAmountSource.BlockValue:
                        minimum = maximum = CalculateAmount(caster);
                        break;
                    case MMOAbilityAmountSource.AttackPower:
                        minimum += AttackPowerAmount(caster);
                        maximum = minimum;
                        break;
                    case MMOAbilityAmountSource.SpellPower:
                        minimum += SpellPowerBonus(stats);
                        maximum = minimum;
                        break;
                }
            }

            return new MMOAbilityAmountRange(
                Mathf.Max(0, Mathf.RoundToInt(minimum)),
                Mathf.Max(0, Mathf.RoundToInt(maximum)));
        }

        public void Configure(
            MMOAbilityEffectType newEffectType,
            MMOAbilityAmountSource newAmountSource,
            MMODamageSchool newDamageSchool,
            float newFlatAmount,
            float newCoefficient,
            float newWeaponDpsCoefficient = 0f)
        {
            effectType = newEffectType;
            amountSource = newAmountSource;
            damageSchool = newDamageSchool;
            flatAmount = Mathf.Max(0f, newFlatAmount);
            coefficient = Mathf.Max(0f, newCoefficient);
            weaponDpsCoefficient = Mathf.Max(0f, newWeaponDpsCoefficient);
            meleeDamageFromMaximumManaPercent = 0f;
            preventsMovement = false;
            harmfulEffect = effectType == MMOAbilityEffectType.Damage || effectType == MMOAbilityEffectType.PeriodicDamage;
            stackLimit = 1;
        }

        public void ConfigureTemporaryStatModifier(
            float newDurationSeconds,
            int newAttackPowerBonus,
            float newAttackPowerMultiplier,
            float newAttackSpeedMultiplier,
            float newHealthRegenMultiplier)
        {
            ConfigureTemporaryStatModifier(
                newDurationSeconds,
                newAttackPowerBonus,
                newAttackPowerMultiplier,
                newAttackSpeedMultiplier,
                newHealthRegenMultiplier,
                1f,
                0f);
        }

        public void ConfigureTemporaryStatModifier(
            float newDurationSeconds,
            int newAttackPowerBonus,
            float newAttackPowerMultiplier,
            float newAttackSpeedMultiplier,
            float newHealthRegenMultiplier,
            float newManaRegenMultiplier,
            float newDamageTakenAsManaPercent)
        {
            ConfigureTemporaryStatModifier(
                newDurationSeconds,
                newAttackPowerBonus,
                newAttackPowerMultiplier,
                newAttackSpeedMultiplier,
                newHealthRegenMultiplier,
                newManaRegenMultiplier,
                newDamageTakenAsManaPercent,
                1f,
                false);
        }

        public void ConfigureTemporaryStatModifier(
            float newDurationSeconds,
            int newAttackPowerBonus,
            float newAttackPowerMultiplier,
            float newAttackSpeedMultiplier,
            float newHealthRegenMultiplier,
            float newManaRegenMultiplier,
            float newDamageTakenAsManaPercent,
            float newMovementSpeedMultiplier,
            bool newHarmfulEffect)
        {
            effectType = MMOAbilityEffectType.TemporaryStatModifier;
            amountSource = MMOAbilityAmountSource.Flat;
            damageSchool = MMODamageSchool.Physical;
            flatAmount = 0f;
            coefficient = 0f;
            durationSeconds = Mathf.Max(0.1f, newDurationSeconds);
            attackPowerBonus = Mathf.Max(0, newAttackPowerBonus);
            attackPowerMultiplier = Mathf.Max(0.1f, newAttackPowerMultiplier);
            attackSpeedMultiplier = Mathf.Max(0.1f, newAttackSpeedMultiplier);
            healthRegenMultiplier = Mathf.Max(0.1f, newHealthRegenMultiplier);
            manaRegenMultiplier = Mathf.Max(0.1f, newManaRegenMultiplier);
            damageTakenAsManaPercent = Mathf.Clamp01(newDamageTakenAsManaPercent);
            meleeDamageFromMaximumManaPercent = 0f;
            preventsMovement = false;
            movementSpeedMultiplier = Mathf.Max(0.1f, newMovementSpeedMultiplier);
            harmfulEffect = newHarmfulEffect;
            tickSeconds = 1f;
            stackLimit = 1;
        }

        public void ConfigurePeriodicHeal(MMOAbilityEffectDefinition heal, float duration, float interval)
        {
            Configure(MMOAbilityEffectType.Heal, heal.AmountSource, heal.DamageSchool, heal.FlatAmount, heal.Coefficient);
            durationSeconds = Mathf.Max(.1f, duration);
            tickSeconds = Mathf.Clamp(interval, .1f, durationSeconds);
        }

        public void ConfigureMoltenArmor()
        {
            ConfigureTemporaryStatModifier(1800f, 0, 1f, 1f, 1f);
            Configure(MMOAbilityEffectType.TemporaryStatModifier, MMOAbilityAmountSource.SpellPower, MMODamageSchool.Fire, 2f, .5f);
        }

        public void ConfigurePetrify()
        {
            ConfigureTemporaryStatModifier(20f, 0, 1f, 1f, 1f, 1f, 0f, 1f, true);
            effectType = MMOAbilityEffectType.Petrify;
            damageSchool = MMODamageSchool.Arcane;
            preventsMovement = true;
        }

        public void ConfigureWeaponEmpowerment(float newDurationSeconds, float newMaximumManaDamagePercent)
        {
            ConfigureTemporaryStatModifier(
                newDurationSeconds,
                0,
                1f,
                1f,
                1f,
                1f,
                0f,
                1f,
                false);
            meleeDamageFromMaximumManaPercent = Mathf.Clamp01(newMaximumManaDamagePercent);
        }

        public void ConfigureMovementPrevention(float newDurationSeconds)
        {
            ConfigureTemporaryStatModifier(
                newDurationSeconds,
                0,
                1f,
                1f,
                1f,
                1f,
                0f,
                1f,
                true);
            preventsMovement = true;
        }

        public void ConfigurePeriodicDamage(
            float newDurationSeconds,
            float newTickSeconds,
            MMOAbilityAmountSource newAmountSource,
            MMODamageSchool newDamageSchool,
            float newFlatAmount,
            float newCoefficient)
        {
            ConfigurePeriodicDamage(newDurationSeconds, newTickSeconds, newAmountSource, newDamageSchool, newFlatAmount, newCoefficient, 1);
        }

        public void ConfigurePeriodicDamage(
            float newDurationSeconds,
            float newTickSeconds,
            MMOAbilityAmountSource newAmountSource,
            MMODamageSchool newDamageSchool,
            float newFlatAmount,
            float newCoefficient,
            int newStackLimit,
            float newWeaponDpsCoefficient = 0f)
        {
            Configure(MMOAbilityEffectType.PeriodicDamage, newAmountSource, newDamageSchool, newFlatAmount, newCoefficient, newWeaponDpsCoefficient);
            durationSeconds = Mathf.Max(0.1f, newDurationSeconds);
            tickSeconds = Mathf.Max(0.1f, newTickSeconds);
            stackLimit = Mathf.Max(1, newStackLimit);
            harmfulEffect = true;
        }

        public void ConfigureCharge(
            float newSpeed,
            float newStopDistance,
            MMOAbilityAmountSource newAmountSource,
            MMODamageSchool newDamageSchool,
            float newFlatAmount,
            float newCoefficient)
        {
            ConfigureCharge(
                newSpeed,
                newStopDistance,
                newAmountSource,
                newDamageSchool,
                newFlatAmount,
                newCoefficient,
                chargeImpactDelaySeconds);
        }

        public void ConfigureCharge(
            float newSpeed,
            float newStopDistance,
            MMOAbilityAmountSource newAmountSource,
            MMODamageSchool newDamageSchool,
            float newFlatAmount,
            float newCoefficient,
            float newImpactDelaySeconds)
        {
            Configure(MMOAbilityEffectType.Charge, newAmountSource, newDamageSchool, newFlatAmount, newCoefficient);
            chargeSpeed = Mathf.Max(0.1f, newSpeed);
            chargeStopDistance = Mathf.Max(0.1f, newStopDistance);
            chargeImpactDelaySeconds = Mathf.Max(0f, newImpactDelaySeconds);
        }
    }

    public readonly struct MMOAbilityAmountRange
    {
        public MMOAbilityAmountRange(int minimum, int maximum)
        {
            Minimum = Mathf.Max(0, minimum);
            Maximum = Mathf.Max(Minimum, maximum);
        }

        public int Minimum { get; }
        public int Maximum { get; }
        public bool IsRange => Minimum != Maximum;
    }
}
