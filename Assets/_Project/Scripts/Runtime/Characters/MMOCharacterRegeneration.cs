using RPGClone.Combat;
using UnityEngine;

namespace RPGClone.Characters
{
    [RequireComponent(typeof(MMOCharacterIdentity))]
    [RequireComponent(typeof(MMOCombatant))]
    public sealed class MMOCharacterRegeneration : MonoBehaviour
    {
        private const float OutOfCombatDelaySeconds = 10f;
        [SerializeField, Min(0.1f)] private float tickSeconds = 1f;

        private MMOCharacterIdentity identity;
        private MMOCombatant combatant;
        private float nextRegenTime, nextManaPulse;
        private float nextAllowedRegenTime;

        private void Awake()
        {
            EnsureReferences();
        }

        private void OnEnable()
        {
            EnsureReferences();
            combatant.CombatStateChanged += OnCombatStateChanged;
        }

        private void OnDisable()
        {
            if (combatant != null)
            {
                combatant.CombatStateChanged -= OnCombatStateChanged;
            }
        }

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
            // Holding a target in stone is continuous combat, even without damage events.
            if (combatant.IsInCombat || (combatant.PetrifiedTarget && combatant.PetrifiedTarget.IsPetrified))
            {
                return;
            }
            if (!combatant.IsAlive || Time.time < nextAllowedRegenTime || Time.time < nextRegenTime)
            {
                return;
            }

            nextRegenTime = Time.time + tickSeconds;
            ApplyRegeneration();
        }

        private void ApplyRegeneration()
        {
            MMOCharacterStats stats = identity.Stats;
            if (stats == null)
            {
                return;
            }

            int healthAmount = Mathf.FloorToInt(stats.HealthRegenPerSecond * tickSeconds);
            int manaAmount = Mathf.FloorToInt(stats.ManaRegenPerSecond * tickSeconds);

            if (healthAmount > 0 && identity.Health.CurrentValue < identity.Health.MaxValue)
            {
                identity.Health.SetCurrent(identity.Health.CurrentValue + healthAmount);
            }

            if (manaAmount > 0 && identity.Mana.CurrentValue < identity.Mana.MaxValue)
            {
                identity.Mana.SetCurrent(identity.Mana.CurrentValue + manaAmount);
            }
        }

        private void OnCombatStateChanged(MMOCombatant source, bool inCombat)
        {
            if (!inCombat)
            {
                nextAllowedRegenTime = Time.time + OutOfCombatDelaySeconds;
            }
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
