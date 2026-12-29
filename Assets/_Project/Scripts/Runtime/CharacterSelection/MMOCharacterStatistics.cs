using System;
using RPGClone.Abilities;
using RPGClone.Combat;
using RPGClone.Quests;

namespace RPGClone.CharacterSelection
{
    // Only the admission and checkpoint use this type. Participant snapshots
    // keep the original character schema, including when statistics are zero.
    [Serializable]
    public sealed class MMORealmCharacterData : MMOCharacterSaveData
    {
        public MMOCharacterStatistics statistics;
        public Multiplayer.MMODeathWalk death;
        public long deathSavedAt;
    }

    [Serializable]
    public struct MMOCharacterStatistics : Unity.Netcode.INetworkSerializeByMemcpy
    {
        public double playedSeconds;
        public long accumulatedCopper;
        public int kills;
        public int killingBlows;
        public long damageDealt;
        public int highestHit;
        public int deaths;
        public int duels;
        public int duelsWon;
    }

    // Lives on the authoritative actor only. Checkpoints and private updates are
    // independent snapshots of the same session, never additions to the clock.
    public sealed class MMOStatisticsTracker
    {
        private MMOCharacterStatistics totals;
        private readonly MMOCombatant combatant;
        private readonly MMOCurrencyWallet wallet;
        private readonly double startedAt;
        private double? stoppedAt;
        private bool visible;
        private bool changed;

        public MMOStatisticsTracker(MMOCharacterStatistics saved, MMOCombatant combatant,
            MMOCurrencyWallet wallet, double now)
        {
            totals = saved;
            // Older saves have no record of money spent before tracking began.
            totals.accumulatedCopper = Math.Max(totals.accumulatedCopper, wallet.Copper);
            startedAt = now;
            this.combatant = combatant;
            this.wallet = wallet;
            combatant.DamageDealt += OnDamage;
            combatant.Died += OnDeath;
            wallet.CopperReceived += RecordCopper;
        }

        public MMOCharacterStatistics Capture(double now)
        {
            var snapshot = totals;
            snapshot.playedSeconds += Math.Max(0, (stoppedAt ?? now) - startedAt);
            return snapshot;
        }

        public void Stop(double now)
        {
            stoppedAt ??= now;
            combatant.DamageDealt -= OnDamage;
            combatant.Died -= OnDeath;
            wallet.CopperReceived -= RecordCopper;
        }

        public void SetVisible(bool open)
        {
            visible = open;
            changed = open;
        }

        public bool TryPublish(double now, out MMOCharacterStatistics snapshot)
        {
            snapshot = default;
            if (!visible || !changed) return false;
            snapshot = Capture(now);
            changed = false;
            return true;
        }

        private void OnDamage(MMOCombatant source, MMOCombatant target, MMOAbilityDefinition ability, int amount)
        {
            if (source == target || amount <= 0) return;
            totals.damageDealt += amount;
            totals.highestHit = Math.Max(totals.highestHit, amount);
            changed = true;
        }

        private void OnDeath(MMOCombatant target)
        {
            totals.deaths++;
            changed = true;
        }

        public void RecordCopper(int amount)
        {
            if (amount <= 0) return;
            totals.accumulatedCopper += amount;
            changed = true;
        }

        public void RecordKill(bool killingBlow)
        {
            totals.kills++;
            if (killingBlow) totals.killingBlows++;
            changed = true;
        }

        public void StartDuel()
        {
            totals.duels++;
            changed = true;
        }

        public void WinDuel()
        {
            totals.duelsWon++;
            changed = true;
        }
    }
}
