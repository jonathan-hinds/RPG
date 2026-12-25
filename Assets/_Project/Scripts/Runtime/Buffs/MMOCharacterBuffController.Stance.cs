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
        private double stanceStarted;
        private long lastStanceSequence;
        internal MMOAbilityDefinition Stance { get; private set; }

        internal void SetStance(MMOAbilityDefinition next)
        {
            EnsureReferences();
            if (Stance)
            {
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
            if (MMOGameplaySessionService.IsHostAuthority && Unity.Netcode.NetworkManager.Singleton)
                stanceStarted = Unity.Netcode.NetworkManager.Singleton.ServerTime.Time;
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
            if (!Stance) return;
            state.stance = Stance.AbilityId;
            state.stanceStarted = stanceStarted;
        }

        internal void ProjectStance(MMOActivitySnapshot state)
        {
            if (!MMONetcodeSessionService.IsClientOnly || state.sequence <= lastStanceSequence) return;
            lastStanceSequence = state.sequence;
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
            // Late observers see the buff without replaying an old activation.
            float age = Mathf.Max(0, (float)(Unity.Netcode.NetworkManager.Singleton.ServerTime.Time - stanceStarted));
            Vfx.ProtectiveStanceVfx.Play(transform, age);
        }
    }
}
