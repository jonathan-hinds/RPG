using RPGClone.Abilities;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Multiplayer;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Buffs
{
    public struct PetrifyResistance
    {
        private int tier;
        private float resetsAt;

        public float Resolve(float now, float baseDuration, float roll)
        {
            if (now >= resetsAt) tier = 0;
            if (tier > 0 && roll >= 1f - .25f * tier) return 0;
            float duration = baseDuration / (1 << tier);
            tier = Mathf.Min(3, tier + 1);
            Released(now + duration);
            return duration;
        }

        public void Released(float now) => resetsAt = now + 20f;
    }

    public sealed partial class MMOCharacterBuffController
    {
        public const string PetrifyId = "mage_petrify";
        public bool IsPetrified => PetrifySeconds > 0;
        internal float PetrifySeconds => FindBuff(PetrifyId)?.RemainingSeconds ?? 0f;

        private PetrifyResistance resistance;
        private int recoveryTicks;
        private uint lastPetrifyPose;
        private Vfx.PetrifyVfx stone;

        internal bool HeldBy(MMOCombatant source, MMOCombatant target = null) =>
            (!target || combatant == target) && FindBuff(PetrifyId)?.Source == source;

        // Resistance belongs to the recipient across all casters. Only a landed spell
        // advances the tier. Breaking early starts the recovery window immediately.
        internal void TryPetrify(MMOCombatant caster, MMOAbilityDefinition spell, MMOAbilityEffectDefinition effect, float roll)
        {
            EnsureReferences();
            if (!MMOGameplaySessionService.IsHostAuthority || !caster || !caster.IsAlive ||
                !combatant || !combatant.IsAlive || !Characters.MMOFactionRules.CanDamage(caster.Identity, identity)) return;
            float duration = resistance.Resolve(Time.time, effect.DurationSeconds, roll);
            if (duration <= 0)
            {
                combatant.NotifyMiss(caster, spell);
                return;
            }

            var previous = caster.PetrifiedTarget;
            if (previous && previous != this && previous.HeldBy(caster)) previous.RemoveBuff(PetrifyId);
            var application = MMOBuffApplication.FromAbility(spell, effect, caster);
            application.DurationSeconds = duration;
            recoveryTicks = 0;
            ApplyBuff(application);
            resistance.Released(Time.time + duration);
            caster.PetrifiedTarget = this;
            caster.EngageCombatWith(combatant);
            if (TryGetComponent(out MMOEnemyController enemy)) enemy.EngagePetrify(caster.Identity);
            if (TryGetComponent(out MMOAbilitySystem abilities)) abilities.InterruptForPetrify();
            if (TryGetComponent(out MMOAutoAttackController attacks)) attacks.StopAutoAttack();
            if (caster.TryGetComponent(out MMOAutoAttackController weapon)) weapon.StopAutoAttackAgainst(identity);
            if (TryGetComponent(out MMORealmActor actor)) actor.CompleteWorldInteraction();
        }

        private void ForgetPetrify(MMOActiveBuff buff)
        {
            if (buff.BuffId != PetrifyId) return;
            resistance.Released(Time.time);
            if (buff.Source && buff.Source.PetrifiedTarget == this) buff.Source.PetrifiedTarget = null;
        }

        private void TickPetrify()
        {
            var buff = FindBuff(PetrifyId);
            if (buff == null || !MMOGameplaySessionService.IsHostAuthority) return;
            if (!combatant || !combatant.IsAlive || !buff.Source || !buff.Source.IsAlive)
            {
                RemoveBuff(PetrifyId);
                return;
            }

            // Four ticks per second, with cumulative rounding for small health pools.
            int ticks = Mathf.FloorToInt((buff.DurationSeconds - buff.RemainingSeconds) * 4f);
            if (ticks <= recoveryTicks) return;
            int Gain(int max) => Mathf.RoundToInt(max * ticks / 20f) - Mathf.RoundToInt(max * recoveryTicks / 20f);
            identity.Health.SetCurrent(identity.Health.CurrentValue + Gain(identity.Health.MaxValue));
            identity.Mana.SetCurrent(identity.Mana.CurrentValue + Gain(identity.Mana.MaxValue));
            recoveryTicks = ticks;
        }

        // Called only on ordered snapshots from the realm. Never refresh from cast events.
        internal void ProjectPetrify(float seconds, uint pose = 0)
        {
            if (pose != 0 && pose <= lastPetrifyPose) return;
            lastPetrifyPose = pose;
            var current = FindBuff(PetrifyId);
            if (seconds <= 0)
            {
                if (current != null) RemoveBuff(PetrifyId);
                return;
            }
            if (current != null && Mathf.Abs(current.RemainingSeconds - seconds) < .2f) return;
            var spell = MMORealmContent.Current.FindAbility(PetrifyId);
            if (!spell) return;
            var application = MMOBuffApplication.FromAbility(spell, spell.Effects[0]);
            application.DurationSeconds = seconds;
            ApplyBuff(application);
            if (!stone) stone = gameObject.AddComponent<Vfx.PetrifyVfx>();
        }
    }
}
