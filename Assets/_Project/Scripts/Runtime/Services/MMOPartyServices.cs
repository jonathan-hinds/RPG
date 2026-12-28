using System;
using System.Collections.Generic;
using RPGClone.Characters;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.Services
{
    [Serializable]
    public sealed class MMOPartyMember
    {
        public string participantId;
        public string characterId;
        public string displayName;
        public bool isLeader;
        public bool isLocal;
        public bool isConnected = true;

        public MMOPartyMember()
        {
        }

        public MMOPartyMember(MMOPlayerParticipant participant, bool leader)
        {
            participantId = participant.ParticipantId;
            characterId = participant.CharacterId;
            displayName = participant.Identity != null ? participant.Identity.DisplayName : participant.CharacterId;
            isLeader = leader;
            isLocal = participant.IsLocal;
            isConnected = participant.IsValid;
        }
    }

    [Serializable]
    public sealed class MMOPartySnapshot
    {
        public string sessionId;
        public string partyId;
        public string leaderCharacterId;
        public List<MMOPartyMember> members = new();

        public bool ContainsCharacter(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return false;
            }

            foreach (MMOPartyMember member in members)
            {
                if (member != null && member.characterId == characterId)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public sealed class MMOPartyService
    {
        private const int DefaultMaxPartySize = 5;

        public int MaxPartySize { get; set; } = DefaultMaxPartySize;

        public event Action Changed
        {
            add => RPGClone.Multiplayer.MMORealmGroups.Changed += value;
            remove => RPGClone.Multiplayer.MMORealmGroups.Changed -= value;
        }

        public MMOPartySnapshot GetCurrentParty() => GetPartyFor(MMOGameplaySessionService.LocalPlayer.CharacterId);

        public MMOPartySnapshot GetPartyFor(string characterId) => RPGClone.Multiplayer.MMORealmGroups.PartyFor(characterId);

        public bool ArePartyMembers(string firstCharacterId, string secondCharacterId)
        {
            if (string.IsNullOrWhiteSpace(firstCharacterId) || string.IsNullOrWhiteSpace(secondCharacterId)) return false;
            MMOPartySnapshot party = GetPartyFor(firstCharacterId);
            return party.ContainsCharacter(firstCharacterId) && party.ContainsCharacter(secondCharacterId);
        }
    }

    [Serializable]
    public sealed class MMORewardEligibilitySettings
    {
        [SerializeField, Min(1f)] private float partyCreditRadius = 80f;
        [SerializeField, Min(1f)] private float partyLootRadius = 80f;
        [SerializeField, Min(1f)] private float partyExperienceRadius = 80f;
        [SerializeField] private bool requireAlive = true;

        public float PartyCreditRadius => Mathf.Max(1f, partyCreditRadius);
        public float PartyLootRadius => Mathf.Max(1f, partyLootRadius);
        public float PartyExperienceRadius => Mathf.Max(1f, partyExperienceRadius);
        public bool RequireAlive => requireAlive;
    }

    public static class MMOPartyEligibilityService
    {
        public static bool IsEligibleForSharedEvent(
            MMOPlayerParticipant participant,
            Vector3 eventPosition,
            float range,
            bool requireAlive)
        {
            if (!participant.IsValid || string.IsNullOrWhiteSpace(MMOGameplaySessionService.SessionId))
            {
                return false;
            }

            GameObject participantObject = participant.GameObject;
            if (participantObject == null || !participantObject.activeInHierarchy)
            {
                return false;
            }

            if (range > 0f && participant.Transform != null)
            {
                float sqrRange = range * range;
                if ((participant.Transform.position - eventPosition).sqrMagnitude > sqrRange)
                {
                    return false;
                }
            }

            if (!requireAlive)
            {
                return true;
            }

            MMOCombatant combatant = participantObject.GetComponent<MMOCombatant>();
            return combatant == null || combatant.IsAlive;
        }
    }

    public static class MMORewardEligibilityService
    {
        public static List<MMOPlayerParticipant> GetEligiblePartyMembers(
            MMOPlayerParticipant eventSource,
            Vector3 eventPosition,
            float range,
            bool requireAlive = true,
            bool fallbackToSource = true)
        {
            List<MMOPlayerParticipant> eligible = new();
            MMOPartySnapshot party = MMOGameplaySessionService.Party.GetPartyFor(eventSource.CharacterId);
            foreach (MMOPlayerParticipant participant in MMOGameplaySessionService.Players.Participants)
            {
                if (!participant.IsValid || !party.ContainsCharacter(participant.CharacterId))
                {
                    continue;
                }

                if (MMOPartyEligibilityService.IsEligibleForSharedEvent(participant, eventPosition, range, requireAlive))
                {
                    eligible.Add(participant);
                }
            }

            if (fallbackToSource && eligible.Count == 0 && eventSource.IsValid)
                eligible.Add(eventSource);

            return eligible;
        }
    }

    public static class MMOPartyExperienceRewardService
    {
        public static void AwardEnemyExperience(
            MMOEnemyDefinition enemyDefinition,
            MMOPlayerParticipant sourceParticipant,
            Vector3 eventPosition,
            float range)
        {
            if (enemyDefinition == null || !MMOGameplaySessionService.IsHostAuthority)
            {
                return;
            }

            List<MMOPlayerParticipant> recipients = MMORewardEligibilityService.GetEligiblePartyMembers(
                sourceParticipant, eventPosition, range, fallbackToSource: false);
            if (recipients.Count == 0)
            {
                return;
            }

            foreach (MMOPlayerParticipant recipient in recipients)
            {
                if (!recipient.IsValid)
                {
                    continue;
                }

                int baseExperience = MMOExperienceScaling.CalculateMobExperience(enemyDefinition, recipient.Identity);
                int adjustedExperience = CalculatePartyExperience(baseExperience, recipients.Count);
                if (adjustedExperience <= 0)
                {
                    continue;
                }

                // Dedicated actors own the save even though no player is local to the server.
                var experience = recipient.GameObject.GetComponent<MMOExperienceComponent>();
                if (!experience) continue;
                experience.AddExperience(adjustedExperience);

                RPGClone.Multiplayer.MMOSharedSessionState.PublishExperienceRewardEvent(
                    MMOGameplaySessionService.SessionId,
                    recipient.CharacterId,
                    enemyDefinition.name,
                    adjustedExperience,
                    recipient.CharacterId);
            }
        }

        public static int CalculatePartyExperience(int baseExperience, int eligibleCount)
        {
            if (baseExperience <= 0)
            {
                return 0;
            }

            int count = Mathf.Max(1, eligibleCount);
            if (count == 1)
            {
                return baseExperience;
            }

            // Simple WoW-inspired approximation: split XP, then add a modest group bonus.
            float groupBonus = 1f + Mathf.Min(0.4f, (count - 1) * 0.1f);
            return Mathf.Max(1, Mathf.RoundToInt(baseExperience * groupBonus / count));
        }
    }

    public static class MMOPartyQuestCreditService
    {
        public static void AwardKillCredit(
            MMOEnemyDefinition enemyDefinition,
            string creatureId,
            string enemySpawnId,
            MMOPlayerParticipant sourceParticipant,
            Vector3 eventPosition,
            float range)
        {
            if (!MMOGameplaySessionService.IsHostAuthority)
            {
                return;
            }

            List<MMOPlayerParticipant> recipients = MMORewardEligibilityService.GetEligiblePartyMembers(
                sourceParticipant, eventPosition, range, fallbackToSource: false);
            foreach (MMOPlayerParticipant recipient in recipients)
            {
                bool isPartyCredit = recipient.CharacterId != sourceParticipant.CharacterId;
                if (recipient.GameObject.TryGetComponent(out Multiplayer.MMORealmActor actor))
                    actor.Statistics.RecordKill(!isPartyCredit);
                var questLog = recipient.GameObject.GetComponent<MMOQuestLog>();
                if (!questLog || !questLog.RecordCreatureKilled(enemyDefinition, creatureId, isPartyCredit, enemySpawnId))
                    continue;

                RPGClone.Multiplayer.MMOSharedSessionState.PublishQuestKillCreditEvent(
                    MMOGameplaySessionService.SessionId,
                    recipient.CharacterId,
                    enemySpawnId,
                    enemyDefinition != null ? enemyDefinition.name : string.Empty,
                    creatureId,
                    isPartyCredit,
                    recipient.CharacterId);
            }
        }
    }
}
