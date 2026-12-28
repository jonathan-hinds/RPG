using RPGClone.Abilities;
using RPGClone.Crafting;
using RPGClone.Inventory;
using RPGClone.Multiplayer;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Buffs
{
    public sealed partial class MMOCharacterBuffController
    {
        private MMOCharacterEquipment stanceEquipment;
        private double stanceStarted, stanceReady, reprisalUntil;

        // Server time is shared with the presentation clock, even across delayed snapshots.
        private static double Now => Unity.Netcode.NetworkManager.Singleton &&
            Unity.Netcode.NetworkManager.Singleton.IsListening
            ? Unity.Netcode.NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;
        // Unequipping drops all defenses immediately. It cannot free an early two-hander
        // swap from the PvP damage penalty before the original switch lock would expire.
        private double pvpPenaltyUntil;
        internal bool EarlyShieldExit => Now < pvpPenaltyUntil;
        internal float SwitchRemaining => Mathf.Max(0f, (float)(stanceReady - Now));
        internal bool ReprisalReady => Stance && Now < reprisalUntil;
        internal void RecordBlock()
        {
            if (Stance) reprisalUntil = Now + 5;
        }
        internal void ConsumeReprisal() => reprisalUntil = 0;
        private long lastStanceSequence;
        internal MMOAbilityDefinition Stance { get; private set; }

        internal void SetStance(MMOAbilityDefinition next)
        {
            if (!next && !Stance) return;
            EnsureReferences();
            if (MMOGameplaySessionService.IsHostAuthority)
            {
                pvpPenaltyUntil = !next && combatant.IsAlive ? stanceReady : 0;
                stanceReady = Now + (next ? next : Stance).CooldownSeconds;
            }
            if (Stance)
            {
                ConsumeReprisal();
                RemoveBuff(MMOAbilityDefinition.BraceId);
                if (stanceEquipment) stanceEquipment.Changed -= ShieldChanged;
                RemoveBuff(Stance.AbilityId);
            }
            Stance = next;
            if (!next) return;
            stanceEquipment = GetComponent<MMOCharacterEquipment>();
            if (stanceEquipment) stanceEquipment.Changed += ShieldChanged;
            ApplyBuff(new MMOBuffApplication
            {
                BuffId = next.AbilityId, Ability = next, Source = combatant,
                DisplayName = next.DisplayName, Description = next.Description, Icon = next.Icon
            });
            if (MMOGameplaySessionService.IsHostAuthority) stanceStarted = Now;
        }

        private void ShieldChanged(MMOCharacterEquipment equipment)
        {
            // A client can temporarily clear its equipment while projecting a new snapshot.
            var shield = equipment.GetEquippedItem(MMOEquipmentSlotType.OffHand);
            if (MMOGameplaySessionService.IsHostAuthority && (!shield || !shield.IsShield))
                SetStance(null);
            else
                RecalculateRuntimeModifiers();
        }

        internal void CaptureStance(MMOActivitySnapshot state)
        {
            state.stanceReady = stanceReady;
            state.reprisalUntil = reprisalUntil;
            if (!Stance) return;
            state.stance = Stance.AbilityId;
            state.stanceStarted = stanceStarted;
        }

        internal void ProjectStance(MMOActivitySnapshot state)
        {
            if (!MMONetcodeSessionService.IsClientOnly || state.sequence <= lastStanceSequence) return;
            lastStanceSequence = state.sequence;
            stanceReady = state.stanceReady;
            reprisalUntil = state.reprisalUntil;
            if (string.IsNullOrEmpty(state.stance))
            {
                if (Stance) SetStance(null);
                return;
            }
            if (Stance && Stance.AbilityId == state.stance && stanceStarted == state.stanceStarted) return;
            var next = MMORealmContent.Current.FindAbility(state.stance);
            if (!next || !next.IsStance) return;
            SetStance(next);
            stanceStarted = state.stanceStarted;
            reprisalUntil = state.reprisalUntil;
            // Late observers see the buff without replaying an old activation.
            float age = Mathf.Max(0, (float)(Unity.Netcode.NetworkManager.Singleton.ServerTime.Time - stanceStarted));
            Vfx.ProtectiveStanceVfx.Play(transform, age);
        }
    }
}
