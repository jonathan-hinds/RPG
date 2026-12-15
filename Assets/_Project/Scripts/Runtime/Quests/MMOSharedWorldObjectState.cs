using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGClone.Quests
{
    [Serializable]
    public sealed class MMOSharedWorldObjectSnapshot
    {
        public string sessionId;
        public string worldObjectId;
        public bool available = true;
        public float respawnRemainingSeconds;
        public long updatedUtcTicks;
    }

    [Serializable]
    public sealed class MMOSharedWorldObjectInteractionRequest
    {
        public string requestId;
        public string sessionId;
        public string worldObjectId;
        public string actorCharacterId;
        public long requestedUtcTicks;
        public bool processed;

        public static MMOSharedWorldObjectInteractionRequest Create(string sessionId, string worldObjectId, string actorCharacterId)
        {
            return new MMOSharedWorldObjectInteractionRequest
            {
                requestId = Guid.NewGuid().ToString("N"),
                sessionId = sessionId ?? string.Empty,
                worldObjectId = worldObjectId ?? string.Empty,
                actorCharacterId = actorCharacterId ?? string.Empty,
                requestedUtcTicks = DateTime.UtcNow.Ticks
            };
        }
    }

    public static class MMOSharedWorldObjectStateService
    {
        private static readonly Dictionary<string, MMOQuestWorldInteractable> InteractablesById = new();

        public static IReadOnlyCollection<MMOQuestWorldInteractable> ActiveInteractables => InteractablesById.Values;

        public static void Register(MMOQuestWorldInteractable interactable)
        {
            if (interactable == null || string.IsNullOrWhiteSpace(interactable.InstanceId))
            {
                return;
            }

            if (InteractablesById.TryGetValue(interactable.InstanceId, out MMOQuestWorldInteractable existing) && existing != null && existing != interactable)
                throw new InvalidOperationException($"Duplicate world instance identity: {interactable.InstanceId}");
            InteractablesById[interactable.InstanceId] = interactable;
        }

        public static void Unregister(MMOQuestWorldInteractable interactable)
        {
            if (interactable == null || string.IsNullOrWhiteSpace(interactable.InstanceId))
            {
                return;
            }

            if (InteractablesById.TryGetValue(interactable.InstanceId, out MMOQuestWorldInteractable registered)
                && registered == interactable)
            {
                InteractablesById.Remove(interactable.InstanceId);
            }
        }

        public static bool TryGetInteractable(string worldObjectId, out MMOQuestWorldInteractable interactable)
        {
            if (!string.IsNullOrWhiteSpace(worldObjectId)
                && InteractablesById.TryGetValue(worldObjectId, out interactable)
                && interactable != null)
            {
                return true;
            }

            interactable = null;
            return false;
        }
    }
}
