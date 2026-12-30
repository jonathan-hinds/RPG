using System;
using System.Collections.Generic;
using RPGClone.Abilities;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Buffs
{
    [Serializable]
    public sealed class MMOBrewTimers
    {
        [Serializable]
        public struct Effect
        {
            public string itemId;
            public float seconds;
            public int shield;
        }

        public float potion, elixir;
        public List<Effect> effects = new();
    }

    public sealed partial class MMOCharacterBuffController
    {
        private const string GuardianShieldId = "guardian_spirit_shield";
        private const int ShieldCapacity = 10;
        private const float ShieldDuration = 8f;
        private float potionReady, elixirReady;
        private long brewSequence;

        public float RemainingCooldown(MMOItemDefinition item)
        {
            if (!item || !item.IsBrew) return 0;
            float ready = item.ConsumableType == MMOConsumableType.Potion ? potionReady : elixirReady;
            return Mathf.Max(0, ready - Time.time);
        }

        public bool CanDrinkBrew(MMOItemDefinition item, out string failure)
        {
            EnsureReferences();
            if (!item || !item.IsBrew || identity.Health.CurrentValue <= 0)
                failure = "Cannot use that item.";
            else if (RemainingCooldown(item) > 0)
                failure = "That item is still on cooldown.";
            else if (item.BrewEffect == MMOBrewEffect.None &&
                     !(item.RestoreHealthAmount > 0 && identity.Health.CurrentValue < identity.Health.MaxValue) &&
                     !(item.RestoreManaAmount > 0 && identity.Mana.CurrentValue < identity.Mana.MaxValue))
                failure = item.RestoreHealthAmount == 0 ? "You do not need mana." :
                    item.RestoreManaAmount == 0 ? "You are already at full health." : "Your health and mana are full.";
            else
            {
                failure = null;
                return true;
            }
            return false;
        }

        internal bool TryDrinkBrew(MMOInventoryContainer bags, int index, MMOItemDefinition item, out string failure)
        {
            failure = "That item is unavailable.";
            if (!MMOGameplaySessionService.IsHostAuthority || !bags || bags.gameObject != gameObject) return false;
            var slot = bags.GetSlot(index);
            if (slot == null || slot.IsEmpty || slot.Item != item || !CanDrinkBrew(item, out failure)) return false;

            using (bags.BeginUpdate())
            {
                bags.SetSlot(index, slot.Quantity == 1 ? null : item, slot.Quantity - 1);
                if (item.ConsumableType == MMOConsumableType.Potion) potionReady = Time.time + item.CooldownSeconds;
                else elixirReady = Time.time + item.CooldownSeconds;
                if (item.RestoreHealthAmount > 0) identity.Health.SetCurrent(identity.Health.CurrentValue + item.RestoreHealthAmount);
                if (item.RestoreManaAmount > 0) identity.Mana.SetCurrent(identity.Mana.CurrentValue + item.RestoreManaAmount);
                if (item.BrewEffect != MMOBrewEffect.None) ApplyBrew(item, item.ConsumeDurationSeconds);
            }
            return true;
        }

        public int MeleeRetaliationDamage => (FindBuff("brew_Thorns") is { IsExpired: false } ? 2 : 0) + TotemThorns;

        public void ApplyGuardianShieldFrom(MMOCharacterBuffController healer, MMOAbilityDefinition spell)
        {
            if (!healer || !spell || spell.IsChanneled) return;
            var elixir = healer.FindBuff("brew_GuardianSpirit");
            if (elixir == null || elixir.IsExpired || !elixir.Brew) return;
            ApplyBrew(elixir.Brew, ShieldDuration, ShieldCapacity);
        }

        public int AbsorbGuardianDamage(int incoming)
        {
            if (incoming <= 0) return 0;
            var shield = FindBuff(GuardianShieldId);
            if (shield == null || shield.IsExpired) return 0;
            int absorbed = Mathf.Min(incoming, shield.ShieldPoints);
            shield.ShieldPoints -= absorbed;
            if (shield.ShieldPoints == 0) RemoveBuff(GuardianShieldId);
            else BuffsChanged?.Invoke(this);
            return absorbed;
        }

        // The healer's elixir and the recipient's shield can coexist on a self-heal.
        private static string BrewId(MMOItemDefinition item, int shield) =>
            shield > 0 ? GuardianShieldId : "brew_" + item.BrewEffect;

        private void ApplyBrew(MMOItemDefinition item, float seconds, int shield = 0)
        {
            ApplyBuff(new MMOBuffApplication
            {
                BuffId = BrewId(item, shield), Brew = item, ShieldPoints = shield,
                DisplayName = shield > 0 ? "Guardian Spirit" : item.DisplayName,
                Icon = item.Icon, Description = item.BrewDescription, DurationSeconds = seconds,
                TickSeconds = 5f
            });
        }

        public MMOBrewTimers CaptureBrews()
        {
            MMOBrewTimers timers = null;
            foreach (var buff in activeBuffs)
            {
                if (!buff.Brew || buff.IsExpired || identity.Health.CurrentValue <= 0) continue;
                timers ??= new();
                timers.effects.Add(new() { itemId = buff.Brew.ItemId, seconds = buff.RemainingSeconds, shield = buff.ShieldPoints });
            }
            if (timers == null && potionReady <= Time.time && elixirReady <= Time.time) return null;
            timers ??= new();
            timers.potion = Mathf.Max(0, potionReady - Time.time);
            timers.elixir = Mathf.Max(0, elixirReady - Time.time);
            return timers;
        }

        public void ProjectBrews(MMOActivitySnapshot snapshot, float age)
        {
            if (snapshot.sequence <= brewSequence) return;
            brewSequence = snapshot.sequence;
            RestoreBrews(snapshot.brews, age);
        }

        internal void RestoreBrews(MMOBrewTimers timers, float age)
        {
            potionReady = Time.time + Mathf.Max(0, (timers?.potion ?? 0) - age);
            elixirReady = Time.time + Mathf.Max(0, (timers?.elixir ?? 0) - age);
            for (int i = activeBuffs.Count - 1; i >= 0; --i)
            {
                var buff = activeBuffs[i];
                if (!buff.Brew) continue;
                bool present = false;
                if (timers?.effects != null)
                    foreach (var effect in timers.effects)
                        if (effect.itemId == buff.Brew.ItemId && effect.seconds > age &&
                            (effect.shield > 0) == (buff.ShieldPoints > 0)) { present = true; break; }
                if (!present) RemoveBuff(buff.BuffId);
            }
            if (timers?.effects == null) return;
            foreach (var effect in timers.effects)
            {
                float seconds = effect.seconds - age;
                if (seconds <= 0) continue;
                var item = MMOItemCatalog.FindLoadedById(effect.itemId);
                if (!item || !item.IsBrew || item.BrewEffect == MMOBrewEffect.None) continue;
                if (effect.shield < 0 || (effect.shield > 0 && item.BrewEffect != MMOBrewEffect.GuardianSpirit)) continue;
                var current = FindBuff(BrewId(item, effect.shield));
                if (current?.Brew == item && current.ShieldPoints == effect.shield &&
                    Mathf.Abs(current.RemainingSeconds - seconds) < .25f) continue;
                float limit = effect.shield > 0 ? ShieldDuration : item.ConsumeDurationSeconds;
                ApplyBrew(item, Mathf.Min(limit, seconds), Mathf.Min(ShieldCapacity, effect.shield));
            }
        }
    }
}
