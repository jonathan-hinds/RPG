using RPGClone.Combat;
using UnityEngine;

namespace RPGClone.Characters
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    [RequireComponent(typeof(MMOCombatant))]
    public sealed class MMOCharacterRegeneration : MonoBehaviour
    {
        public const float ManaDelaySeconds = 5f;
        [SerializeField, Min(0.1f)] private float tickSeconds = 1f;

        private MMOCharacterIdentity identity;
        private MMOCombatant combatant;
        private float nextRegenTime, nextManaPulse, manaResumesAt;
        private const float HealthPulseSeconds = 2f;
        private float healthFraction, manaFraction, healthElapsed;

        public void RecordManaSpend() => manaResumesAt = Time.time + ManaDelaySeconds;

        private void Update()
        {
            if (RPGClone.Multiplayer.MMONetcodeSessionService.IsClientOnly) return;
            EnsureReferences();
            if (!identity || !combatant) return;
            int pulse = identity.Stats?.ManaPerFive ?? 0;
            if (!combatant.IsAlive || pulse <= 0) nextManaPulse = 0;
            else if (nextManaPulse == 0) nextManaPulse = Time.time + 5f;
            else if (Time.time >= nextManaPulse)
            {
                nextManaPulse += 5f;
                if (identity.Mana.CurrentValue < identity.Mana.MaxValue)
                    identity.Mana.SetCurrent(identity.Mana.CurrentValue + pulse);
            }
            if (!combatant.IsAlive || combatant.IsInCombat || combatant.IsPetrified
                || identity.Health.CurrentValue >= identity.Health.MaxValue) healthElapsed = 0;
            if (!combatant.IsAlive || Time.time < nextRegenTime) return;
            nextRegenTime = Time.time + tickSeconds;
            if (identity.Health.CurrentValue == identity.Health.MaxValue && identity.Mana.CurrentValue == identity.Mana.MaxValue)
            {
                healthFraction = manaFraction = 0f;
                return;
            }
            Regenerate(Time.time);
        }

        private void Regenerate(float now)
        {
            // The combatant already owns combat exit, including death, leash and disengage.
            if (combatant.IsPetrified || (combatant.PetrifiedTarget && combatant.PetrifiedTarget.IsPetrified)) return;
            var stats = identity.Stats;
            if (stats == null) return;
            if (!combatant.IsInCombat && identity.Health.CurrentValue < identity.Health.MaxValue)
            {
                healthElapsed += tickSeconds;
                if (healthElapsed >= HealthPulseSeconds)
                {
                    Restore(identity.Health, stats.HealthRegenPerSecond * healthElapsed, ref healthFraction);
                    healthElapsed = 0;
                }
            }
            else healthElapsed = 0;

            // A wand or melee finish allows mana recovery. NPC casters retain finite combat pools.
            if (now >= manaResumesAt && (!combatant.IsInCombat || identity.Faction == MMOEntityFaction.Player))
                Restore(identity.Mana, stats.ManaRegenPerSecond * tickSeconds, ref manaFraction);
        }

        private static void Restore(MMOCharacterResource resource, float amount, ref float fraction)
        {
            if (resource.CurrentValue >= resource.MaxValue)
            {
                fraction = 0f;
                return;
            }
            fraction += amount;
            int whole = Mathf.FloorToInt(fraction);
            fraction -= whole;
            if (whole > 0) resource.SetCurrent(resource.CurrentValue + whole);
        }

        private void EnsureReferences()
        {
            if (identity == null)
            {
                identity = GetComponent<MMOCharacterIdentity>();
            }

            if (combatant == null)
            {
                combatant = GetComponent<MMOCombatant>();
            }
        }
    }
}
