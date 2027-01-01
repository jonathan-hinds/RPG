using System.Collections.Generic;
using RPGClone.Combat;
using RPGClone.Enemies;
using RPGClone.Inventory;
using RPGClone.Quests;
using UnityEngine;

namespace RPGClone.World
{
    public static class MMOQuestMapMarkerProvider
    {
        private static readonly Color ObjectiveColor = new(1f, 0.78f, 0.12f, 1f);
        private static readonly Color TurnInColor = new(1f, 0.92f, 0.24f, 1f);
        private static readonly Color CreatureAreaColor = new(0.95f, 0.22f, 0.14f, 1f);
        private static readonly Color WorldObjectColor = new(0.25f, 0.76f, 1f, 1f);
        private static readonly Color NpcColor = new(0.45f, 1f, 0.42f, 1f);

        public static List<MMOMapMarkerData> BuildQuestMarkers(MMOQuestLog questLog)
        {
            List<MMOMapMarkerData> markers = new();
            if (questLog == null)
            {
                return markers;
            }

            SceneQuestMarkerSources sources = SceneQuestMarkerSources.Capture();
            Dictionary<string, string> readyByNpc = new();
            foreach (MMOQuestRuntimeState state in questLog.ActiveQuests)
            {
                if (state == null || !state.Quest) continue;
                MMOQuestDefinition quest = state.Quest;
                if (questLog.IsReadyToTurnIn(state))
                {
                    string id = quest.TurnedInToNpcId;
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    readyByNpc.TryGetValue(id, out string titles);
                    readyByNpc[id] = AppendTitle(titles, quest);
                    continue;
                }

                if (!state.Tracked) continue;
                for (int i = 0; i < quest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                    if (objective == null || quest.IsTurnInConversation(objective) || state.GetProgress(i) >= objective.RequiredCount)
                    {
                        continue;
                    }

                    AddObjectiveMarkers(markers, sources, state, objective, i);
                }
            }

            // Tracking only controls field objectives. Match the NPC's dialogue
            // and group quests by action so multiple offers share one tooltip.
            foreach (var npc in sources.Npcs)
            {
                if (!npc || !npc.isActiveAndEnabled) continue;
                string available = null;
                foreach (var quest in npc.OfferedQuests)
                    if (questLog.CanAccept(quest))
                        available = AppendTitle(available, quest);

                if (available != null)
                    markers.Add(new MMOMapMarkerData($"available_{MarkerObjectId(npc)}", npc.DisplayName, available,
                        npc.transform.position, 0f, MMOMapMarkerType.QuestAvailable, ObjectiveColor, false));
                if (readyByNpc.TryGetValue(npc.NpcId, out string ready))
                    markers.Add(new MMOMapMarkerData($"turn_in_{MarkerObjectId(npc)}", npc.DisplayName, ready,
                        npc.transform.position, 0f, MMOMapMarkerType.QuestTurnIn, TurnInColor, false));
            }
            return markers;
        }

        private static string AppendTitle(string titles, MMOQuestDefinition quest) =>
            titles == null ? quest.DisplayName : titles + "\n" + quest.DisplayName;

        private static void AddObjectiveMarkers(List<MMOMapMarkerData> markers, SceneQuestMarkerSources sources, MMOQuestRuntimeState state, MMOQuestObjectiveDefinition objective, int objectiveIndex)
        {
            var quest = state.Quest;
            int added = 0;
            switch (objective.ObjectiveType)
            {
                case MMOQuestObjectiveType.Discover:
                    foreach (var site in objective.Targets)
                    {
                        if (!state.NeedsTarget(objectiveIndex, site.instanceId)) continue;
                        markers.Add(new MMOMapMarkerData($"{quest.QuestId}_{objective.ObjectiveId}_{site.key}",
                            site.label, quest.DisplayName, site.position, site.radius,
                            MMOMapMarkerType.QuestCreatureArea, WorldObjectColor, false));
                        added++;
                    }
                    break;
                case MMOQuestObjectiveType.SpeakToNpc:
                    added += AddNpcMarker(markers, sources, objective.RequiredNpcId, $"{quest.QuestId}_{objective.ObjectiveId}_{objectiveIndex}_npc", quest.DisplayName, objective.Summary, MMOMapMarkerType.QuestNpc, NpcColor);
                    break;
                case MMOQuestObjectiveType.KillCreature:
                    added += AddCreatureMarkers(markers, sources, quest, objective, objectiveIndex, MMOMapMarkerType.QuestCreatureArea);
                    break;
                case MMOQuestObjectiveType.CollectQuestItem:
                    if (!string.IsNullOrWhiteSpace(objective.RequiredWorldObjectId))
                    {
                        added += AddWorldObjectMarkers(markers, sources, state, objective, objectiveIndex);
                    }
                    else if (objective.RequiredCreature != null || !string.IsNullOrWhiteSpace(objective.RequiredCreatureId))
                    {
                        added += AddCreatureMarkers(markers, sources, quest, objective, objectiveIndex, MMOMapMarkerType.QuestCreatureArea);
                    }
                    else if (objective.RequiredItem != null)
                    {
                        added += AddLootSourceMarkers(markers, sources, quest, objective, objectiveIndex);
                    }
                    break;
                case MMOQuestObjectiveType.Interact:
                case MMOQuestObjectiveType.UseItemOnWorldObject:
                    added += AddWorldObjectMarkers(markers, sources, state, objective, objectiveIndex);
                    break;
                case MMOQuestObjectiveType.CollectItem:
                    if (objective.RequiredCreature != null || !string.IsNullOrWhiteSpace(objective.RequiredCreatureId))
                    {
                        added += AddCreatureMarkers(markers, sources, quest, objective, objectiveIndex, MMOMapMarkerType.QuestCreatureArea);
                    }
                    else if (objective.RequiredItem != null)
                    {
                        added += AddLootSourceMarkers(markers, sources, quest, objective, objectiveIndex);
                    }
                    break;
            }

            if (added == 0 && objective.MapHints.Count > 0)
            {
                AddExplicitHintPoints(markers, quest, objective, objectiveIndex);
            }
        }

        private static void AddExplicitHintPoints(List<MMOMapMarkerData> markers, MMOQuestDefinition quest, MMOQuestObjectiveDefinition objective, int objectiveIndex)
        {
            foreach (MMOQuestObjectiveMapHint hint in objective.MapHints)
            {
                if (hint == null)
                {
                    continue;
                }

                Color color = ColorForType(hint.MarkerType);
                markers.Add(new MMOMapMarkerData(
                    $"{quest.QuestId}_{objective.ObjectiveId}_{objectiveIndex}_{hint.MarkerId}",
                    string.IsNullOrWhiteSpace(hint.Label) ? objective.Summary : hint.Label,
                    quest.DisplayName,
                    hint.WorldPosition,
                    0f,
                    hint.MarkerType,
                    color,
                    false));
            }
        }

        private static int AddNpcMarker(List<MMOMapMarkerData> markers, SceneQuestMarkerSources sources, string npcId, string markerId, string label, string detail, MMOMapMarkerType markerType, Color color)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                return 0;
            }

            int added = 0;
            foreach (MMOQuestNpc npc in sources.Npcs)
            {
                if (npc != null && npc.isActiveAndEnabled && npc.NpcId == npcId)
                {
                    markers.Add(new MMOMapMarkerData($"{markerId}_{MarkerObjectId(npc)}", label, detail, npc.transform.position, 0f, markerType, color, false));
                    added++;
                }
            }

            return added;
        }

        private static int AddCreatureMarkers(List<MMOMapMarkerData> markers, SceneQuestMarkerSources sources, MMOQuestDefinition quest, MMOQuestObjectiveDefinition objective, int objectiveIndex, MMOMapMarkerType markerType)
        {
            int added = 0;
            foreach (MMOEnemyController enemy in sources.Enemies)
            {
                if (!IsTrackableEnemy(enemy)) continue;
                bool matches = objective.ObjectiveType == MMOQuestObjectiveType.KillCreature
                    ? objective.MatchesKillPopulation(enemy.Definition)
                    : objective.MatchesLootSource(enemy, quest);
                if (!matches) continue;

                markers.Add(new MMOMapMarkerData(
                    $"{quest.QuestId}_{objective.ObjectiveId}_{objectiveIndex}_creature_{MarkerObjectId(enemy)}",
                    objective.Summary,
                    quest.DisplayName,
                    enemy.transform.position,
                    0f,
                    markerType,
                    CreatureAreaColor,
                    false));
                added++;
            }

            return added;
        }

        private static int AddWorldObjectMarkers(List<MMOMapMarkerData> markers, SceneQuestMarkerSources sources, MMOQuestRuntimeState state, MMOQuestObjectiveDefinition objective, int objectiveIndex)
        {
            var quest = state.Quest;
            if (string.IsNullOrWhiteSpace(objective.RequiredWorldObjectId))
            {
                return 0;
            }

            int added = 0;
            foreach (MMOQuestWorldInteractable interactable in sources.WorldInteractables)
            {
                if (interactable != null && interactable.isActiveAndEnabled && interactable.WorldObjectId == objective.RequiredWorldObjectId
                    && state.NeedsTarget(objectiveIndex, interactable.InstanceId))
                {
                    markers.Add(new MMOMapMarkerData(
                        $"{quest.QuestId}_{objective.ObjectiveId}_{objectiveIndex}_object_{MarkerObjectId(interactable)}",
                        state.UsesChecklist(objective) ? interactable.DisplayName : objective.Summary,
                        quest.DisplayName,
                        interactable.transform.position,
                        0f,
                        MMOMapMarkerType.QuestWorldObject,
                        WorldObjectColor,
                        false));
                    added++;
                }
            }

            return added;
        }

        private static int AddLootSourceMarkers(List<MMOMapMarkerData> markers, SceneQuestMarkerSources sources, MMOQuestDefinition quest, MMOQuestObjectiveDefinition objective, int objectiveIndex)
        {
            MMOItemDefinition requiredItem = objective.RequiredItem;
            if (requiredItem == null)
            {
                return 0;
            }

            int added = 0;
            foreach (MMOQuestWorldInteractable interactable in sources.WorldInteractables)
            {
                if (interactable != null && interactable.isActiveAndEnabled && interactable.LootItem == requiredItem)
                {
                    markers.Add(new MMOMapMarkerData(
                        $"{quest.QuestId}_{objective.ObjectiveId}_{objectiveIndex}_loot_object_{MarkerObjectId(interactable)}",
                        objective.Summary,
                        quest.DisplayName,
                        interactable.transform.position,
                        0f,
                        MMOMapMarkerType.QuestWorldObject,
                        WorldObjectColor,
                        false));
                    added++;
                }
            }

            foreach (MMOEnemyController enemy in sources.Enemies)
            {
                if (IsTrackableEnemy(enemy) && objective.MatchesLootSource(enemy, quest))
                {
                    markers.Add(new MMOMapMarkerData(
                        $"{quest.QuestId}_{objective.ObjectiveId}_{objectiveIndex}_loot_creature_{MarkerObjectId(enemy)}",
                        objective.Summary,
                        quest.DisplayName,
                        enemy.transform.position,
                        0f,
                        MMOMapMarkerType.QuestCreatureArea,
                        CreatureAreaColor,
                        false));
                    added++;
                }
            }

            return added;
        }

        private static bool IsTrackableEnemy(MMOEnemyController enemy)
        {
            if (enemy == null || !enemy.isActiveAndEnabled || !enemy.gameObject.activeInHierarchy)
            {
                return false;
            }

            MMOCombatant combatant = enemy.GetComponent<MMOCombatant>();
            if (combatant != null && !combatant.IsAlive)
            {
                return false;
            }

            return true;
        }

        private static Color ColorForType(MMOMapMarkerType markerType)
        {
            return markerType switch
            {
                MMOMapMarkerType.QuestTurnIn => TurnInColor,
                MMOMapMarkerType.QuestNpc => NpcColor,
                MMOMapMarkerType.QuestCreatureArea => CreatureAreaColor,
                MMOMapMarkerType.QuestWorldObject => WorldObjectColor,
                _ => ObjectiveColor
            };
        }

        private static int MarkerObjectId(Object target)
        {
            return target != null ? target.GetHashCode() : 0;
        }

        private sealed class SceneQuestMarkerSources
        {
            public MMOQuestNpc[] Npcs { get; private set; }
            public MMOEnemyController[] Enemies { get; private set; }
            public MMOQuestWorldInteractable[] WorldInteractables { get; private set; }

            public static SceneQuestMarkerSources Capture()
            {
                return new SceneQuestMarkerSources
                {
                    Npcs = UnityEngine.Object.FindObjectsByType<MMOQuestNpc>(FindObjectsInactive.Exclude),
                    Enemies = UnityEngine.Object.FindObjectsByType<MMOEnemyController>(FindObjectsInactive.Exclude),
                    WorldInteractables = UnityEngine.Object.FindObjectsByType<MMOQuestWorldInteractable>(FindObjectsInactive.Exclude)
                };
            }
        }
    }
}
