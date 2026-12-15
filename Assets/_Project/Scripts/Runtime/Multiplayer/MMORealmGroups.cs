using System;
using System.Collections.Generic;
using RPGClone.Services;
using UnityEngine;

namespace RPGClone.Multiplayer
{
    [Serializable] public sealed class MMORealmGroup
    {
        public string id;
        public string leader;
        public List<string> members = new();
    }
    [Serializable] public sealed class MMORealmGroupInvite
    {
        public string id;
        public string sender;
        public string recipient;
        public long expires;
    }
    [Serializable] public sealed class MMORealmGroupState
    {
        public List<MMORealmGroup> groups = new();
        public List<MMORealmGroupInvite> invitations = new();
    }

    public static class MMORealmGroups
    {
        private static MMORealmGroupState state = new();
        private static float nextExpiryCheck;
        public static event Action Changed;
        public static MMORealmGroupState State => state;
        public static MMORealmGroup Find(string characterId) => state.groups.Find(group => group.members.Contains(characterId));
        public static MMORealmGroupInvite PendingFor(string characterId) => state.invitations.Find(invite => invite.recipient == characterId);
        public static void Apply(MMORealmGroupState snapshot)
        {
            if (MMOGameplaySessionService.IsHostAuthority) return;
            state = snapshot ?? new();
            Changed?.Invoke();
        }

        public static void Reset()
        {
            state = new();
            nextExpiryCheck = 0;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntime()
        {
            state = new();
            nextExpiryCheck = 0;
            Changed = null;
        }

        public static bool Execute(MMORealmActor actor, MMORealmCommand command, out string failure)
        {
            failure = null;
            string id = actor.CharacterId;
            MMORealmGroup group = Find(id);
            switch (command.kind)
            {
                case "group.invite":
                    if (command.target == id || !Online(command.target)) { failure = "That player is unavailable."; return false; }
                    if (Find(command.target) != null) { failure = "That player is already in a group."; return false; }
                    if (group != null && (group.leader != id || group.members.Count >= 5)) { failure = "Only the leader of a group with room may invite players."; return false; }
                    if (PendingFor(command.target) != null) { failure = "That player already has a pending invitation."; return false; }
                    state.invitations.Add(new MMORealmGroupInvite { id = Guid.NewGuid().ToString("N"), sender = id, recipient = command.target, expires = DateTime.UtcNow.AddSeconds(30).Ticks });
                    break;
                case "group.respond":
                    MMORealmGroupInvite invite = state.invitations.Find(candidate => candidate.id == command.id && candidate.recipient == id);
                    if (invite == null || invite.expires <= DateTime.UtcNow.Ticks) return false;
                    state.invitations.Remove(invite);
                    if (!command.flag) break;
                    if (group != null || !Online(invite.sender)) return false;
                    group = Find(invite.sender);
                    if (group == null)
                    {
                        group = new MMORealmGroup { id = Guid.NewGuid().ToString("N"), leader = invite.sender, members = new List<string> { invite.sender } };
                        state.groups.Add(group);
                    }
                    if (group.leader != invite.sender || group.members.Count >= 5) { failure = "The group is no longer available."; MMORealmMessages.BroadcastGroups(); return false; }
                    group.members.Add(id);
                    break;
                case "group.leave":
                    if (group == null) return false;
                    RemoveMember(group, id);
                    break;
                case "group.kick":
                    if (group == null || group.leader != id || command.target == id || !group.members.Contains(command.target)) return false;
                    RemoveMember(group, command.target);
                    break;
                case "group.promote":
                    if (group == null || group.leader != id || !group.members.Contains(command.target)) return false;
                    group.leader = command.target;
                    break;
                case "group.sync": break;
                default: return false;
            }
            MMORealmMessages.BroadcastGroups();
            return true;
        }

        public static MMOPartySnapshot PartyFor(string characterId)
        {
            MMORealmGroup group = Find(characterId);
            MMOPartySnapshot result = new() { sessionId = MMORealmConfiguration.RealmId,
                partyId = group?.id ?? characterId, leaderCharacterId = group?.leader ?? characterId };
            List<string> members = group?.members ?? new List<string> { characterId };
            foreach (string memberId in members)
            {
                if (MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(memberId, out MMOPlayerParticipant participant))
                    result.members.Add(new MMOPartyMember(participant, result.leaderCharacterId == memberId));
            }
            return result;
        }

        public static void Disconnected(string id)
        {
            MMORealmGroup group = Find(id);
            if (group != null) RemoveMember(group, id);
            state.invitations.RemoveAll(invite => invite.sender == id || invite.recipient == id);
            MMORealmMessages.BroadcastGroups();
        }

        public static void Tick()
        {
            if (Time.unscaledTime < nextExpiryCheck) return;
            nextExpiryCheck = Time.unscaledTime + 1f;
            if (state.invitations.RemoveAll(invite => invite.expires <= DateTime.UtcNow.Ticks) > 0) MMORealmMessages.BroadcastGroups();
        }

        private static void RemoveMember(MMORealmGroup group, string id)
        {
            group.members.Remove(id);
            if (group.members.Count <= 1) state.groups.Remove(group);
            else if (group.leader == id) group.leader = group.members[0];
        }
        private static bool Online(string id) => !string.IsNullOrWhiteSpace(id)
            && MMOGameplaySessionService.Players.TryGetParticipantByCharacterId(id, out MMOPlayerParticipant participant) && participant.IsValid;
    }
}
