using RPGClone.Abilities;
using RPGClone.Buffs;
using RPGClone.PlayerInteraction;
using RPGClone.Services;
using Unity.Netcode;

namespace RPGClone.Multiplayer
{
    public sealed partial class MMORealmActor
    {
        private TotemPole pole;
        private readonly TotemMotion motion = new();
        private bool poleChanged;

        internal void SummonTotem(int index)
        {
            double now = NetworkManager.Singleton.ServerTime.Time;
            if (pole.order == 0) motion.Reset(transform.position, now);
            pole.Summon(index, now);
            poleChanged = true;
            RefreshTotems();
        }

        internal void AdvancePole(double now)
        {
            if (pole.order != 0 && combatant.IsAlive &&
                motion.Step(ref pole, transform.position, transform.eulerAngles.y, now))
                poleChanged = true;
        }

        public static bool GrantsPartyTotems(string owner, string recipient)
        {
            if (owner == recipient) return true;
            if (MMORealmGroups.Find(owner)?.members.Contains(recipient) != true) return false;
            foreach (var duel in MMOPlayerInteractionState.DuelSessions)
                if (duel.status is MMODuelSessionStatus.Countdown or MMODuelSessionStatus.Active &&
                    duel.Includes(owner) && duel.Includes(recipient)) return false;
            return true;
        }

        internal void RefreshTotems()
        {
            int personal = 0, planted = 0;
            if (combatant.IsAlive && death.phase == MMOLifePhase.Living)
            {
                if (pole.planted) planted = pole.Mask;
                else personal = pole.Mask;
                var group = MMORealmGroups.Find(CharacterId);
                if (group != null)
                {
                    foreach (string other in group.members)
                    {
                        if (other == CharacterId ||
                            !MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(other, out var member) ||
                            !member.Identity || !member.Identity.TryGetComponent(out MMORealmActor source) ||
                            !source.pole.planted || !source.combatant.IsAlive || !GrantsPartyTotems(other, CharacterId)) continue;
                        planted |= source.pole.Mask;
                    }
                }
            }
            int effects = MMOCharacterBuffController.CombineTotems(personal, planted);
            if (!poleChanged && buffs.TotemEffects == effects) return;
            buffs.SetTotems(effects);
            poleChanged = false;
            nextPublish = 0;
        }
    }
}
