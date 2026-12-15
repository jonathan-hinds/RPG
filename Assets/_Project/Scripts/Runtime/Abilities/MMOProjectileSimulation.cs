using System;
using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Abilities
{
    /// <summary>Renderer-free realm simulation; launch and impact remain server-owned.</summary>
    public sealed class MMOProjectileSimulation : MonoBehaviour
    {
        private static MMOProjectileSimulation instance;
        private readonly List<Entry> flights = new();
        public static int ActiveCount => instance != null ? instance.flights.Count : 0;
        public static void Launch(MMOAbilitySystem owner, MMOAbilityDefinition ability, MMOCharacterIdentity target, Action onImpact)
        {
            if (!MMOGameplaySessionService.IsHostAuthority || owner == null || target == null || !ability.Projectile.Enabled) return;
            if (instance == null)
            {
                GameObject root = new("Realm Projectile Simulation");
                DontDestroyOnLoad(root);
                instance = root.AddComponent<MMOProjectileSimulation>();
            }
            instance.flights.Add(new Entry { owner = owner, target = target, ability = ability, updatedAt = Time.time,
                flight = new MMOProjectileFlight(ability.Projectile, ability.Projectile.Origin(owner.transform), ability.Projectile.Target(target.transform), onImpact) });
        }
        private void LateUpdate()
        {
            if (!MMOGameplaySessionService.IsHostAuthority) { flights.Clear(); return; }
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Entry entry = flights[i];
                if (entry.owner == null || !entry.owner.gameObject.activeInHierarchy || entry.target == null || !entry.target.gameObject.activeInHierarchy
                    || !entry.target.TryGetComponent(out MMOCombatant target) || !target.IsAlive)
                { flights.RemoveAt(i); continue; }
                float delta = Time.time - entry.updatedAt;
                entry.updatedAt = Time.time;
                if (entry.flight.Advance(entry.ability.Projectile.Target(entry.target.transform), delta) != MMOProjectileResult.Flying) flights.RemoveAt(i);
            }
        }
        private void OnDisable() => flights.Clear();
        private sealed class Entry
        {
            public MMOAbilitySystem owner;
            public MMOCharacterIdentity target;
            public MMOAbilityDefinition ability;
            public MMOProjectileFlight flight;
            public float updatedAt;
        }
    }
}
