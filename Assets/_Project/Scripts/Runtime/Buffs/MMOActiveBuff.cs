using UnityEngine;

namespace RPGClone.Buffs
{
    public sealed class MMOActiveBuff
    {
        private readonly float startedAt;
        private float tickWindowStartedAt;
        private float expiresAt;
        private float nextTickAt;
        private int restoredHealth;
        private int restoredMana;
        private int healingTicks;
        private int periodicHealTotal;
        private int appliedPeriodicDamage;
        private readonly int periodicDamagePerStackTotal;

        public Inventory.MMOItemDefinition Meal { get; }
        public Inventory.MMOItemDefinition Brew { get; }
        public bool Served { get; internal set; }
        public bool CanGrantWellFed(float elapsed) => BuffId == "consumable_food" &&
            !Served && Meal && Meal.WellFedBonus > 0 && elapsed >= 10f;
        public string BuffId { get; }
        public string DisplayName { get; }
        private readonly string description;
        public int ShieldPoints { get; internal set; }
        public string Description => ShieldPoints > 0 ? $"Absorbs up to {ShieldPoints} more damage." : description;
        public Sprite Icon { get; }
        public float DurationSeconds { get; }
        public bool BreakOnMovement { get; }
        public bool IsHarmful { get; }
        public int AttackPowerBonus { get; }
        public float AttackPowerMultiplier { get; }
        public float AttackSpeedMultiplier { get; }
        public float HealthRegenMultiplier { get; }
        public float ManaRegenMultiplier { get; }
        public float MovementSpeedMultiplier { get; }
        public float DamageTakenAsManaPercent { get; }
        public float MeleeDamageFromMaximumManaPercent { get; }
        public bool PreventsMovement { get; }
        public int RestoreHealthTotal { get; }
        public int RestoreManaTotal { get; }
        public bool IsPeriodicHeal { get; }
        public int PeriodicDamageTotal => periodicDamagePerStackTotal * StackCount;
        public float TickSeconds { get; }
        public int MaxStacks { get; }
        public int StackCount { get; private set; }
        public RPGClone.Combat.MMOCombatant Source { get; private set; }
        public RPGClone.Abilities.MMOAbilityDefinition Ability { get; private set; }

        public float RemainingSeconds => Mathf.Max(0f, expiresAt - Time.time);
        public float NormalizedRemaining => DurationSeconds <= 0f ? 0f : Mathf.Clamp01(RemainingSeconds / DurationSeconds);
        public bool IsExpired => DurationSeconds > 0f && Time.time >= expiresAt;
        public bool IsNearExpiry => DurationSeconds > 0f && RemainingSeconds <= Mathf.Min(5f, DurationSeconds * 0.25f);
        public bool HasPeriodicEffect => RestoreHealthTotal > 0 || RestoreManaTotal > 0 || PeriodicDamageTotal > 0;
        public bool IsTickReady => HasPeriodicEffect && Time.time >= nextTickAt;

        public MMOActiveBuff(MMOBuffApplication application)
        {
            Meal = application.Meal;
            Brew = application.Brew;
            BuffId = string.IsNullOrWhiteSpace(application.BuffId) ? "buff" : application.BuffId;
            DisplayName = string.IsNullOrWhiteSpace(application.DisplayName) ? BuffId : application.DisplayName;
            description = application.Description;
            ShieldPoints = application.ShieldPoints;
            Icon = application.Icon;
            DurationSeconds = application.IsTotem || (application.Ability && application.Ability.IsStance) ? 0f : Mathf.Max(0.1f, application.DurationSeconds);
            BreakOnMovement = application.BreakOnMovement;
            IsHarmful = application.IsHarmful;
            AttackPowerBonus = Mathf.Max(0, application.AttackPowerBonus);
            AttackPowerMultiplier = Mathf.Max(0.1f, application.AttackPowerMultiplier);
            AttackSpeedMultiplier = Mathf.Max(0.1f, application.AttackSpeedMultiplier);
            HealthRegenMultiplier = Mathf.Max(0.1f, application.HealthRegenMultiplier);
            ManaRegenMultiplier = Mathf.Max(0.1f, application.ManaRegenMultiplier);
            MovementSpeedMultiplier = Mathf.Max(0.1f, application.MovementSpeedMultiplier);
            DamageTakenAsManaPercent = Mathf.Clamp01(application.DamageTakenAsManaPercent);
            MeleeDamageFromMaximumManaPercent = Mathf.Clamp01(application.MeleeDamageFromMaximumManaPercent);
            PreventsMovement = application.PreventsMovement;
            RestoreHealthTotal = Mathf.Max(0, application.RestoreHealthTotal);
            IsPeriodicHeal = application.IsPeriodicHeal;
            periodicHealTotal = application.PeriodicHealTotal;
            RestoreManaTotal = Mathf.Max(0, application.RestoreManaTotal);
            periodicDamagePerStackTotal = Mathf.Max(0, application.PeriodicDamageTotal);
            TickSeconds = Mathf.Max(0.1f, application.TickSeconds);
            MaxStacks = Mathf.Max(1, application.MaxStacks);
            StackCount = 1;
            Source = application.Source;
            Ability = application.Ability;
            startedAt = Time.time;
            tickWindowStartedAt = startedAt;
            expiresAt = startedAt + DurationSeconds;
            nextTickAt = startedAt + TickSeconds;
        }

        // A refresh extends the same timeline, including when a second healer takes over.
        internal void RefreshHealing(MMOBuffApplication application)
        {
            Source = application.Source;
            periodicHealTotal = application.PeriodicHealTotal;
            tickWindowStartedAt = Time.time;
            expiresAt = tickWindowStartedAt + DurationSeconds;
        }

        // Work from whole intervals to avoid frame drift and distribute rounding across
        // each cycle. A late frame can collect more than one due interval, never future ones.
        public int ConsumePeriodicHealing(float elapsed)
        {
            // Bound catch-up by the last refresh, even when a frame spans expiry.
            float activeWindow = DurationSeconds + (tickWindowStartedAt - startedAt);
            int due = Mathf.FloorToInt(Mathf.Min(elapsed, activeWindow) / TickSeconds);
            if (due <= healingTicks || periodicHealTotal <= 0) return 0;
            int cycle = Mathf.Max(1, Mathf.RoundToInt(DurationSeconds / TickSeconds));
            int Cumulative(int ticks) => ticks / cycle * periodicHealTotal
                + Mathf.RoundToInt((ticks % cycle) * periodicHealTotal / (float)cycle);
            int amount = Cumulative(due) - Cumulative(healingTicks);
            healingTicks = due;
            return amount;
        }

        internal int ConsumeDueHealing() =>
            ConsumePeriodicHealing(IsExpired ? float.PositiveInfinity : Time.time - startedAt);

        public void RefreshStack(MMOBuffApplication application)
        {
            if (application == null)
            {
                return;
            }

            StackCount = Mathf.Min(MaxStacks, StackCount + 1);
            Source = application.Source;
            Ability = application.Ability;
            tickWindowStartedAt = Time.time;
            expiresAt = Time.time + DurationSeconds;
            nextTickAt = Time.time + TickSeconds;
            appliedPeriodicDamage = 0;
        }

        // Count complete intervals only, including the final interval on expiry.
        public int ConsumeRegeneration(float elapsed)
        {
            int total = 2 * Mathf.FloorToInt(Mathf.Clamp(elapsed, 0, DurationSeconds) / TickSeconds);
            int amount = Mathf.Max(0, total - restoredHealth);
            restoredHealth += amount;
            return amount;
        }

        public int ConsumeHealthTick()
        {
            return ConsumeTickAmount(RestoreHealthTotal, ref restoredHealth);
        }

        public int ConsumeManaTick()
        {
            return ConsumeTickAmount(RestoreManaTotal, ref restoredMana);
        }

        public int ConsumeDamageTick()
        {
            return ConsumeTickAmount(PeriodicDamageTotal, ref appliedPeriodicDamage);
        }

        public void ScheduleNextTick()
        {
            nextTickAt = Time.time + TickSeconds;
        }

        private int ConsumeTickAmount(int totalAmount, ref int restoredAmount)
        {
            if (totalAmount <= 0)
            {
                return 0;
            }

            float elapsedAfterTick = Mathf.Clamp(Time.time - tickWindowStartedAt + TickSeconds, 0f, DurationSeconds);
            int expectedTotal = Mathf.RoundToInt(totalAmount * (elapsedAfterTick / DurationSeconds));
            int tickAmount = Mathf.Max(0, expectedTotal - restoredAmount);
            restoredAmount += tickAmount;
            return tickAmount;
        }
    }
}
