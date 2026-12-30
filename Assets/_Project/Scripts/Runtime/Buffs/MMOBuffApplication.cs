using RPGClone.Abilities;
using RPGClone.Combat;
using UnityEngine;

namespace RPGClone.Buffs
{
    public sealed class MMOBuffApplication
    {
        public Inventory.MMOItemDefinition Meal;
        public Inventory.MMOItemDefinition Brew;
        public int ShieldPoints;
        public string BuffId;
        public string DisplayName;
        public string Description;
        public Sprite Icon;
        public float DurationSeconds;
        internal bool IsTotem;
        public bool BreakOnMovement;
        public bool IsHarmful;
        public int AttackPowerBonus;
        public float AttackPowerMultiplier = 1f;
        public float AttackSpeedMultiplier = 1f;
        public float HealthRegenMultiplier = 1f;
        public float ManaRegenMultiplier = 1f;
        public float MovementSpeedMultiplier = 1f;
        public float DamageTakenAsManaPercent;
        public float MeleeDamageFromMaximumManaPercent;
        public bool PreventsMovement;
        public int RestoreHealthTotal;
        public int RestoreManaTotal;
        public bool IsPeriodicHeal;
        public int PeriodicHealTotal;
        public int PeriodicDamageTotal;
        public float TickSeconds = 1f;
        public int MaxStacks = 1;
        public MMOCombatant Source;
        public MMOAbilityDefinition Ability;

        public static MMOBuffApplication FromAbility(MMOAbilityDefinition ability, MMOAbilityEffectDefinition effect, MMOCombatant source = null)
        {
            if (ability == null || effect == null)
            {
                return null;
            }

            return new MMOBuffApplication
            {
                BuffId = ability.AbilityId,
                DisplayName = ability.DisplayName,
                Description = effect.EffectType == MMOAbilityEffectType.Petrify
                    ? "Unable to move or act. Damage breaks Petrify."
                    : ability.AbilityId == "mage_frostbolt"
                    ? $"Movement speed reduced by {(1f - effect.MovementSpeedMultiplier) * 100f:0}%."
                    : ability.AbilityId == "bristleback_invader_thunderclap"
                        ? $"Attack and casting speed reduced by {(1f - effect.AttackSpeedMultiplier) * 100f:0}%."
                        : ability.Description,
                Icon = ability.Icon,
                DurationSeconds = effect.DurationSeconds,
                IsHarmful = effect.HarmfulEffect,
                AttackPowerBonus = effect.AttackPowerBonus,
                AttackPowerMultiplier = effect.AttackPowerMultiplier,
                AttackSpeedMultiplier = effect.AttackSpeedMultiplier,
                HealthRegenMultiplier = effect.HealthRegenMultiplier,
                ManaRegenMultiplier = effect.ManaRegenMultiplier,
                MovementSpeedMultiplier = effect.MovementSpeedMultiplier,
                DamageTakenAsManaPercent = effect.DamageTakenAsManaPercent,
                MeleeDamageFromMaximumManaPercent = effect.MeleeDamageFromMaximumManaPercent,
                PreventsMovement = effect.PreventsMovement,
                IsPeriodicHeal = effect.IsPeriodicHeal,
                PeriodicHealTotal = effect.IsPeriodicHeal && source ? effect.CalculateAmount(source.Identity) : 0,
                PeriodicDamageTotal = effect.EffectType == MMOAbilityEffectType.PeriodicDamage && source != null ? effect.CalculateAmount(source.Identity) : 0,
                TickSeconds = effect.TickSeconds,
                MaxStacks = effect.StackLimit,
                Source = source,
                Ability = ability
            };
        }
    }
}
