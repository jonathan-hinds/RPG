using System;
using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Player;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Buffs
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    public sealed partial class MMOCharacterBuffController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float stationarySpeedThreshold = 0.05f;

        private readonly List<MMOActiveBuff> activeBuffs = new();
        private MMOCharacterIdentity identity;
        private MMOCombatant combatant;
        private MMOPlayerMotor motor;

        public event Action<MMOCharacterBuffController> BuffsChanged;
        public event Action<MMOCharacterBuffController> BuffsUpdated;
        public event Action<MMOCharacterBuffController, int> DamageAbsorbedAsMana;
        public IReadOnlyList<MMOActiveBuff> ActiveBuffs => activeBuffs;
        public bool IsEatingOrDrinking => FindBuff("consumable_food") != null || FindBuff("consumable_water") != null;
        public bool IsMovementPrevented
        {
            get
            {
                foreach (MMOActiveBuff buff in activeBuffs)
                {
                    if (buff.PreventsMovement && !buff.IsExpired)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private void Awake()
        {
            EnsureReferences();
        }

        private void Update()
        {
            EnsureReferences();
            // Settle due heals before expiry removes the last interval.
            if (activeBuffs.Count > 0 && Services.MMOGameplaySessionService.IsHostAuthority && combatant && combatant.IsAlive)
            {
                pendingTicks.Clear();
                foreach (var buff in activeBuffs)
                    if (buff.IsPeriodicHeal) pendingTicks.Add(buff);
                foreach (var buff in pendingTicks)
                    if (activeBuffs.Contains(buff)) TickHealing(buff);
            }
            bool changed = RemoveExpiredOrBrokenBuffs();
            if (Services.MMOGameplaySessionService.IsHostAuthority)
            {
                if (Stance && identity.Health.CurrentValue <= 0) SetStance(null);
                var food = FindBuff("consumable_food");
                if (food != null && food.CanGrantWellFed(food.DurationSeconds - food.RemainingSeconds))
                {
                    food.Served = true;
                    ApplyBuff(WellFed(food.Meal, 900f));
                }
            }
            TickPetrify();
            TickPeriodicBuffs();
            if (changed)
            {
                RecalculateRuntimeModifiers();
                BuffsChanged?.Invoke(this);
            }

            if (activeBuffs.Count > 0)
            {
                BuffsUpdated?.Invoke(this);
            }
        }

        private void TickHealing(MMOActiveBuff buff)
        {
            int amount = buff.ConsumeDueHealing();
            if (amount > 0) combatant.ApplyHeal(buff.Source, buff.Ability, amount, periodic: true);
        }

        public MMOActiveBuff ApplyBuff(MMOBuffApplication application)
        {
            if (application == null)
            {
                return null;
            }

            EnsureReferences();
            string buffId = string.IsNullOrWhiteSpace(application.BuffId) ? application.DisplayName : application.BuffId;
            MMOActiveBuff existingBuff = FindBuff(buffId);
            if (application.IsPeriodicHeal)
            {
                if (existingBuff != null && Services.MMOGameplaySessionService.IsHostAuthority && combatant && combatant.IsAlive)
                    TickHealing(existingBuff);
                if (buffId == MMOAbilityDefinition.CleansingRainId)
                    Vfx.CleansingRainVfx.Play(transform);
                if (existingBuff != null && !existingBuff.IsExpired)
                {
                    existingBuff.RefreshHealing(application);
                    BuffsChanged?.Invoke(this);
                    return existingBuff;
                }
            }
            if (existingBuff != null && application.MaxStacks > 1)
            {
                existingBuff.RefreshStack(application);
                RecalculateRuntimeModifiers();
                BuffsChanged?.Invoke(this);
                return existingBuff;
            }

            // Replace the previous ward before publishing one stat and UI change.
            if (buffId == MMOAbilityDefinition.MoltenArmorId) RemoveBuff(MMOAbilityDefinition.MageArmorId, false);
            if (buffId == MMOAbilityDefinition.MageArmorId) RemoveBuff(MMOAbilityDefinition.MoltenArmorId, false);
            RemoveBuff(buffId, false);
            MMOActiveBuff buff = new(application);
            activeBuffs.Add(buff);
            RecalculateRuntimeModifiers();
            BuffsChanged?.Invoke(this);
            return buff;
        }

        public bool ApplyTemporaryModifiers(MMOAbilityDefinition ability, MMOCombatant source)
        {
            if (ability == null)
            {
                return false;
            }

            bool applied = false;
            foreach (MMOAbilityEffectDefinition effect in ability.Effects)
            {
                if (effect == null || effect.EffectType != MMOAbilityEffectType.TemporaryStatModifier)
                {
                    continue;
                }

                ApplyBuff(MMOBuffApplication.FromAbility(ability, effect, source));
                applied = true;
            }

            if (applied && ability.AbilityId == MMOAbilityDefinition.MoltenArmorId && Application.isPlaying &&
                !Multiplayer.MMORealmConfiguration.IsServerProcess)
                Vfx.MoltenArmorVfx.Play(transform);
            return applied;
        }

        public bool ApplyReplicatedBuffs(MMOAbilityDefinition ability, MMOCombatant source)
        {
            bool applied = ApplyTemporaryModifiers(ability, source);
            if (!ability || ability.IsChanneled)
            {
                return applied;
            }

            foreach (var effect in ability.Effects)
            {
                if (effect == null || (!effect.IsPeriodicHeal && effect.EffectType != MMOAbilityEffectType.PeriodicDamage))
                {
                    continue;
                }

                // Keep the source for removal and stacking, but only the realm calculates and ticks periodic effects.
                var application = MMOBuffApplication.FromAbility(ability, effect);
                application.Source = source;
                ApplyBuff(application);
                applied = true;
            }

            return applied;
        }

        public void RemoveBuff(string buffId)
        {
            if (RemoveBuff(buffId, true))
            {
                RecalculateRuntimeModifiers();
                BuffsChanged?.Invoke(this);
            }
        }

        public MMOActiveBuff FindBuff(string buffId)
        {
            if (string.IsNullOrWhiteSpace(buffId))
            {
                return null;
            }

            foreach (MMOActiveBuff buff in activeBuffs)
            {
                if (buff.BuffId == buffId)
                {
                    return buff;
                }
            }

            return null;
        }

        public int AbsorbDamageAsMana(int incomingDamage)
        {
            if (incomingDamage <= 0 || identity == null || identity.Mana.MaxValue <= 0)
            {
                return 0;
            }

            float absorbPercent = 0f;
            foreach (MMOActiveBuff buff in activeBuffs)
            {
                absorbPercent += buff.DamageTakenAsManaPercent;
            }

            int absorbed = Mathf.Clamp(Mathf.RoundToInt(incomingDamage * Mathf.Clamp01(absorbPercent)), 0, incomingDamage);
            if (absorbed <= 0)
            {
                return 0;
            }

            identity.Mana.SetCurrent(identity.Mana.CurrentValue + absorbed);
            DamageAbsorbedAsMana?.Invoke(this, absorbed);
            return absorbed;
        }

        public int RemoveHarmfulEffectsFrom(MMOCombatant source)
        {
            int removed = 0;
            for (int i = activeBuffs.Count - 1; i >= 0; i--)
            {
                MMOActiveBuff buff = activeBuffs[i];
                if (!buff.IsHarmful || buff.Source != source)
                {
                    continue;
                }

                ForgetPetrify(activeBuffs[i]);
                activeBuffs.RemoveAt(i);
                removed++;
            }

            if (removed > 0)
            {
                RecalculateRuntimeModifiers();
                BuffsChanged?.Invoke(this);
            }

            return removed;
        }

        public void NotifyReplicatedDamageAbsorbedAsMana(int absorbedAmount)
        {
            if (absorbedAmount > 0)
            {
                DamageAbsorbedAsMana?.Invoke(this, absorbedAmount);
            }
        }

        // At 240 mana this gives 4 bonus DPS, before per-swing rounding.
        public const float EmpowerReferenceSeconds = 6f;

        public int CalculateMeleeAttackBonusDamage()
        {
            if (identity == null)
            {
                EnsureReferences();
            }

            if (identity == null || identity.Mana.MaxValue <= 0)
            {
                return 0;
            }

            float maximumManaPercent = 0f;
            foreach (MMOActiveBuff buff in activeBuffs)
            {
                maximumManaPercent += buff.MeleeDamageFromMaximumManaPercent;
            }

            if (maximumManaPercent <= 0f) return 0;
            // Base speed keeps damage per second comparable. Haste still grants extra attacks.
            float speed = MMOCombatResolver.GetWeaponSnapshot(identity).SpeedSeconds;
            return Mathf.RoundToInt(identity.Mana.MaxValue * maximumManaPercent * speed / EmpowerReferenceSeconds);
        }

        private bool RemoveBuff(string buffId, bool stopAfterFirst)
        {
            bool removed = false;
            for (int i = activeBuffs.Count - 1; i >= 0; i--)
            {
                if (activeBuffs[i].BuffId != buffId)
                {
                    continue;
                }

                ForgetPetrify(activeBuffs[i]);
                activeBuffs.RemoveAt(i);
                removed = true;
                if (stopAfterFirst)
                {
                    break;
                }
            }

            return removed;
        }

        private bool RemoveExpiredOrBrokenBuffs()
        {
            bool moving = IsMoving();
            bool changed = false;
            for (int i = activeBuffs.Count - 1; i >= 0; i--)
            {
                MMOActiveBuff buff = activeBuffs[i];
                bool leftGround = motor != null && !motor.IsGrounded
                    && (buff.BuffId == "consumable_food" || buff.BuffId == "consumable_water");
                if (buff.Brew && Services.MMOGameplaySessionService.IsHostAuthority &&
                    identity.Health.CurrentValue > 0 && buff.Brew.BrewEffect == Inventory.MMOBrewEffect.Regeneration)
                {
                    int heal = buff.ConsumeRegeneration(buff.DurationSeconds - buff.RemainingSeconds);
                    if (heal > 0) identity.Health.SetCurrent(identity.Health.CurrentValue + heal);
                }
                bool interrupted = (buff.IsPeriodicHeal || buff.Brew) && identity.Health.CurrentValue <= 0 || buff.Meal && combatant &&
                    (!combatant.IsAlive || (buff.BuffId == "consumable_food" || buff.BuffId == "consumable_water") && combatant.IsInCombat);
                if (!buff.IsExpired && !interrupted && !leftGround && (!buff.BreakOnMovement || !moving))
                {
                    continue;
                }

                ForgetPetrify(activeBuffs[i]);
                activeBuffs.RemoveAt(i);
                changed = true;
            }

            return changed;
        }

        private static MMOBuffApplication WellFed(Inventory.MMOItemDefinition meal, float duration) => new()
        {
            BuffId = "well_fed", DisplayName = "Well Fed", Meal = meal, Icon = meal.Icon,
            Description = $"{meal.MealBonusText}.",
            DurationSeconds = duration
        };

        public void CaptureMeals(Crafting.MMOActivitySnapshot state)
        {
            var food = FindBuff("consumable_food");
            var bonus = FindBuff("well_fed");
            state.food = food?.Meal?.ItemId;
            state.eatingSeconds = food?.RemainingSeconds ?? 0;
            state.wellFed = bonus?.Meal?.ItemId;
            state.wellFedSeconds = bonus?.RemainingSeconds ?? 0;
        }

        public void ProjectMeals(Crafting.MMOActivitySnapshot state)
        {
            ProjectMeal("consumable_food", state.food, state.eatingSeconds);
            ProjectMeal("well_fed", state.wellFed, state.wellFedSeconds);
        }

        private void ProjectMeal(string key, string itemId, float seconds)
        {
            var current = FindBuff(key);
            if (seconds <= 0 || string.IsNullOrEmpty(itemId))
            {
                if (current != null) RemoveBuff(key);
                return;
            }
            if (current?.Meal?.ItemId == itemId && Mathf.Abs(current.RemainingSeconds - seconds) < 1f) return;
            var item = Inventory.MMOItemCatalog.FindLoadedById(itemId);
            if (!item) return;
            // Replicate the icon and timer. Healing ticks run on the realm only.
            ApplyBuff(key == "well_fed" ? WellFed(item, seconds) : new MMOBuffApplication
            {
                BuffId = key, DisplayName = item.DisplayName, Meal = item, Icon = item.Icon,
                Description = $"Eating. Restores {item.RestoreHealthAmount} health over {item.ConsumeDurationSeconds:0} sec." + item.WellFedText,
                DurationSeconds = seconds
            });
        }

        private readonly List<MMOActiveBuff> pendingTicks = new();

        private void TickPeriodicBuffs()
        {
            if (RPGClone.Multiplayer.MMONetcodeSessionService.IsClientOnly) return;
            // Damage can remove Petrify (or end a duel) during this iteration.
            if (activeBuffs.Count == 0) return;
            pendingTicks.Clear();
            foreach (var active in activeBuffs)
                if (active.IsTickReady) pendingTicks.Add(active);
            foreach (MMOActiveBuff buff in pendingTicks)
            {
                if (!activeBuffs.Contains(buff) || !buff.IsTickReady)
                {
                    continue;
                }

                int healthAmount = buff.ConsumeHealthTick();
                int manaAmount = buff.ConsumeManaTick();
                int damageAmount = buff.ConsumeDamageTick();
                if (healthAmount > 0 && identity.Health.CurrentValue > 0)
                {
                    identity.Health.SetCurrent(identity.Health.CurrentValue + healthAmount);
                }

                if (manaAmount > 0)
                {
                    identity.Mana.SetCurrent(identity.Mana.CurrentValue + manaAmount);
                }

                if (damageAmount > 0 && combatant != null)
                {
                    combatant.ApplyDamage(buff.Source, buff.Ability, damageAmount, periodic: true);
                }

                buff.ScheduleNextTick();
            }
        }

        private void RecalculateRuntimeModifiers()
        {
            if (identity == null || identity.Stats == null)
            {
                return;
            }

            int attackPowerBonus = 0;
            float attackPowerMultiplier = 1f;
            float attackSpeedMultiplier = 1f;
            float castingSpeed = 1f;
            float healthRegenMultiplier = 1f;
            float manaRegenMultiplier = 1f;
            float movementSpeedMultiplier = 1f;
            int armor = 0, healing = 0, spellPower = 0;
            float threat = 0f, speed = 0f, haste = 0f;

            foreach (MMOActiveBuff buff in activeBuffs)
            {
                if (buff.Brew)
                {
                    switch (buff.Brew.BrewEffect)
                    {
                        case MMOBrewEffect.Armor: armor = 50; break;
                        case MMOBrewEffect.Healing: healing = 10; break;
                        case MMOBrewEffect.SpellPower: spellPower = MMOItemDefinition.StarflareBonus; break;
                        case MMOBrewEffect.Threat: threat = .1f; break;
                        case MMOBrewEffect.Speed: speed = MMOItemDefinition.GalestrideBonus; break;
                        case MMOBrewEffect.Quickening: haste = .15f; break;
                    }
                }
                attackPowerBonus += buff.AttackPowerBonus;
                attackPowerMultiplier *= buff.AttackPowerMultiplier;
                attackSpeedMultiplier *= buff.AttackSpeedMultiplier;
                if (buff.BuffId == "bristleback_invader_thunderclap")
                    castingSpeed *= buff.AttackSpeedMultiplier;
                healthRegenMultiplier *= buff.HealthRegenMultiplier;
                manaRegenMultiplier *= buff.ManaRegenMultiplier;
                movementSpeedMultiplier *= buff.MovementSpeedMultiplier;
            }

            if (FindBuff(MMOAbilityDefinition.MoltenArmorId) is { IsExpired: false })
                armor += MMOAbilityDefinition.MoltenArmorBonus;
            identity.Stats.protectiveStance = FindBuff(MMOAbilityDefinition.ProtectiveStanceId) != null;
            identity.Stats.braced = identity.Stats.protectiveStance && FindBuff(MMOAbilityDefinition.BraceId) != null;
            if (identity.Stats.protectiveStance && TryGetComponent(out MMOCharacterEquipment equipment))
            {
                var shield = equipment.GetEquippedItem(MMOEquipmentSlotType.OffHand);
                if (shield && shield.IsShield) armor += shield.StatBonuses.BaseArmor;
            }
            ApplyTotemStats(ref armor, ref haste, ref speed);
            identity.SetBuffBonuses(armor, healing, spellPower, threat, speed, haste);
            identity.SetWellFed(FindBuff("well_fed")?.Meal);
            identity.Stats.castingSpeedDebuff = castingSpeed;
            identity.Stats.SetRuntimeModifiers(attackPowerBonus, attackPowerMultiplier, attackSpeedMultiplier, healthRegenMultiplier, manaRegenMultiplier, movementSpeedMultiplier);
        }

        private bool IsMoving()
        {
            return motor != null && motor.CurrentPlanarSpeed > stationarySpeedThreshold;
        }

        private void EnsureReferences()
        {
            if (identity == null)
            {
                identity = GetComponent<MMOCharacterIdentity>();
                identity.NotifyBuffControllerReady(this);
            }

            if (combatant == null)
            {
                combatant = GetComponent<MMOCombatant>();
            }

            if (motor == null)
            {
                motor = GetComponent<MMOPlayerMotor>();
            }
        }
    }
}
