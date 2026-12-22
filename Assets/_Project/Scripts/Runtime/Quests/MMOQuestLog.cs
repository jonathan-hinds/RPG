using System;
using System.Collections.Generic;
using System.Linq;
using RPGClone.Characters;
using RPGClone.Enemies;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Quests
{
    [RequireComponent(typeof(MMOInventoryContainer))]
    public sealed class MMOQuestLog : MonoBehaviour
    {
        [SerializeField] private MMOQuestCatalog questCatalog;
        [SerializeField] private List<MMOQuestRuntimeState> activeQuests = new();
        [SerializeField] private List<MMOQuestDefinition> completedQuests = new();
        [SerializeField] private MMOItemDefinition pendingUsableItem;

        private MMOInventoryContainer inventory;
        private MMOCharacterIdentity identity;
        private MMOCurrencyWallet wallet;
        private MMOExperienceComponent experience;

        public event Action<MMOQuestLog> Changed;
        public event Action<MMOQuestObjectiveProgressEvent> ObjectiveProgressed;
        public MMOQuestCatalog QuestCatalog => questCatalog;
        public IReadOnlyList<MMOQuestRuntimeState> ActiveQuests => activeQuests;
        public IReadOnlyList<MMOQuestDefinition> CompletedQuests => completedQuests;
        public MMOItemDefinition PendingUsableItem => pendingUsableItem;
        public int PlayerLevel
        {
            get
            {
                ResolveReferences();
                return identity != null ? identity.Level : 1;
            }
        }

        private void Awake()
        {
            ResolveReferences();
            RefreshCollectionObjectives(false);
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (inventory != null)
            {
                inventory.Changed -= OnInventoryChanged;
                inventory.Changed += OnInventoryChanged;
            }
        }

        private void OnDisable()
        {
            if (inventory != null)
            {
                inventory.Changed -= OnInventoryChanged;
            }
        }

        public void Configure(MMOQuestCatalog newQuestCatalog)
        {
            questCatalog = newQuestCatalog;
            RefreshCollectionObjectives(false);
            Changed?.Invoke(this);
        }

        public void RestoreState(IEnumerable<MMOQuestRuntimeState> restoredActiveQuests, IEnumerable<MMOQuestDefinition> restoredCompletedQuests, MMOItemDefinition restoredPendingUsableItem, bool notifyProgress = false)
        {
            List<MMOQuestRuntimeState> previous = activeQuests;
            activeQuests = restoredActiveQuests != null ? new List<MMOQuestRuntimeState>(restoredActiveQuests) : new List<MMOQuestRuntimeState>();
            completedQuests = restoredCompletedQuests != null ? new List<MMOQuestDefinition>(restoredCompletedQuests) : new List<MMOQuestDefinition>();
            pendingUsableItem = restoredPendingUsableItem;
            RefreshCollectionObjectives(false);
            if (notifyProgress)
                foreach (MMOQuestRuntimeState current in activeQuests)
                {
                    MMOQuestRuntimeState old = previous.Find(candidate => candidate.Quest != null && current.Quest != null && candidate.Quest.QuestId == current.Quest.QuestId);
                    if (old == null) continue;
                    for (int i = 0; i < current.Quest.Objectives.Count; i++)
                        if (current.GetProgress(i) > old.GetProgress(i))
                            ObjectiveProgressed?.Invoke(new MMOQuestObjectiveProgressEvent(current.Quest, current.Quest.Objectives[i], i,
                                old.GetProgress(i), current.GetProgress(i), current.Quest.Objectives[i].RequiredCount, current.LastTargetLabel(i)));
                }
            Changed?.Invoke(this);
        }

        public MMOQuestState GetQuestState(MMOQuestDefinition quest)
        {
            if (quest == null)
            {
                return MMOQuestState.Unavailable;
            }

            MMOQuestRuntimeState activeState = FindActiveState(quest);
            if (activeState != null)
            {
                return IsReadyToTurnIn(activeState) ? MMOQuestState.ReadyToTurnIn : MMOQuestState.Accepted;
            }

            if (IsCompleted(quest))
            {
                return MMOQuestState.Completed;
            }

            return CanAccept(quest) ? MMOQuestState.Available : MMOQuestState.Unavailable;
        }

        public bool CanAccept(MMOQuestDefinition quest)
        {
            if (quest == null || FindActiveState(quest) != null || IsCompleted(quest))
            {
                return false;
            }

            ResolveReferences();
            int level = identity != null ? identity.Level : 1;
            if (level < quest.MinimumLevel)
            {
                return false;
            }

            foreach (MMOQuestDefinition prerequisite in quest.PrerequisiteQuests)
            {
                if (prerequisite != null && !IsCompleted(prerequisite))
                {
                    return false;
                }
            }

            return true;
        }

        public bool TryAccept(MMOQuestDefinition quest) => TryAccept(quest, out _);

        internal bool TryAccept(MMOQuestDefinition quest, out string failure)
        {
            failure = null;
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                return CanAccept(quest) && RPGClone.Multiplayer.MMORealmCommands.Send("quest.accept", quest.QuestId);
            if (!CanAccept(quest))
            {
                return false;
            }

            ResolveReferences();
            if (quest.StartItems.Count > 0 && !CanReceive(quest.StartItems, null))
            {
                failure = "Make room in your bags for the quest items.";
                return false;
            }
            MMOQuestRuntimeState state = new(quest);
            activeQuests.Add(state);
            GrantStartItems(quest);
            RefreshCollectionObjective(state, true);
            Changed?.Invoke(this);
            return true;
        }

        public bool TryComplete(MMOQuestDefinition quest, MMOItemDefinition chosenReward = null) =>
            TryComplete(quest, chosenReward, out _);

        internal bool TryComplete(MMOQuestDefinition quest, MMOItemDefinition chosenReward, out string failure)
        {
            failure = null;
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                return quest != null && RPGClone.Multiplayer.MMORealmCommands.Send("quest.complete", quest.QuestId, choice: chosenReward != null ? chosenReward.ItemId : null);
            MMOQuestRuntimeState state = FindActiveState(quest);
            if (state == null || !IsReadyToTurnIn(state))
            {
                return false;
            }

            ResolveReferences();
            if (HasChoiceRewards(quest.Rewards)
                ? chosenReward == null || !quest.Rewards.ChoicesFor(this).Contains(chosenReward)
                : chosenReward != null)
            {
                failure = "Select a reward offered by this quest.";
                return false;
            }

            if (quest.Rewards != null && !CanReceive(quest.Rewards.GuaranteedItems, chosenReward))
            {
                failure = "Make room in your bags for the quest reward.";
                return false;
            }
            if (!ConsumeTurnInItems(quest))
            {
                return false;
            }

            GrantRewards(quest, chosenReward);
            state.MarkCompleted();
            activeQuests.Remove(state);
            if (!completedQuests.Contains(quest))
            {
                completedQuests.Add(quest);
            }

            RemoveCompletedQuestItems(quest);
            if (pendingUsableItem != null && !HasOpenUseObjectiveForItem(pendingUsableItem))
            {
                pendingUsableItem = null;
            }

            Changed?.Invoke(this);
            return true;
        }

        public void SetTracked(MMOQuestDefinition quest, bool tracked)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
            {
                if (quest != null) RPGClone.Multiplayer.MMORealmCommands.Send("quest.track", quest.QuestId, flag: tracked);
                return;
            }
            MMOQuestRuntimeState state = FindActiveState(quest);
            if (state == null)
            {
                return;
            }

            state.SetTracked(tracked);
            Changed?.Invoke(this);
        }

        public bool NeedsQuestItem(MMOQuestDefinition quest, MMOItemDefinition item)
        {
            if (quest == null || item == null)
            {
                return false;
            }

            MMOQuestRuntimeState state = FindActiveState(quest);
            if (state == null)
            {
                return false;
            }

            for (int i = 0; i < quest.Objectives.Count; i++)
            {
                MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                if (IsCollectObjective(objective) && objective.RequiredItem == item && state.GetProgress(i) < objective.RequiredCount)
                {
                    return true;
                }
            }

            return false;
        }

        public bool NeedsWorldItem(string worldObjectId, MMOItemDefinition item)
        {
            if (string.IsNullOrWhiteSpace(worldObjectId) || item == null)
            {
                return false;
            }

            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest == null)
                {
                    continue;
                }

                for (int i = 0; i < quest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                    if (objective.ObjectiveType == MMOQuestObjectiveType.CollectQuestItem
                        && objective.RequiredItem == item
                        && objective.RequiredWorldObjectId == worldObjectId
                        && state.GetProgress(i) < objective.RequiredCount)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool TryLootWorldItem(string worldObjectId, MMOItemDefinition item, int quantity)
        {
            if (!NeedsWorldItem(worldObjectId, item))
            {
                return false;
            }

            ResolveReferences();
            if (inventory == null || !inventory.CanAddItem(item, Mathf.Max(1, quantity))
                || !inventory.TryAddItem(item, Mathf.Max(1, quantity), out int remaining) || remaining > 0)
            {
                return false;
            }

            RefreshCollectionObjectives(true);
            Changed?.Invoke(this);
            return true;
        }

        public bool CanBeginUseQuestItem(MMOItemDefinition item)
        {
            return item != null && HasOpenUseObjectiveForItem(item);
        }

        public bool TryBeginUseQuestItem(MMOItemDefinition item)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                return item != null && RPGClone.Multiplayer.MMORealmCommands.Send("quest.item", item.ItemId);
            if (!CanBeginUseQuestItem(item))
            {
                return false;
            }

            pendingUsableItem = item;
            Changed?.Invoke(this);
            return true;
        }

        public bool CanUsePendingItemOnWorldObject(string worldObjectId, string instanceId = null) =>
            FindAction(worldObjectId, instanceId, false, out _, out _);

        public bool TryUsePendingItemOnWorldObject(string worldObjectId, string instanceId = null)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
                return !string.IsNullOrWhiteSpace(instanceId) && RPGClone.Multiplayer.MMORealmCommands.Send("world.use", instanceId);
            return TryRecordAction(worldObjectId, instanceId, false, out _);
        }

        internal bool TryRecordAction(string category, string instance, bool shared, out bool shareCredit)
        {
            shareCredit = false;
            if (!FindAction(category, instance, shared, out var state, out int index)) return false;
            var o = state.Quest.Objectives[index];
            if (!state.TryMarkTarget(index, instance)) return false;
            shareCredit = o.PartyCreditBehavior == MMOQuestPartyCreditBehavior.EligibleParty;
            if (o.ObjectiveType == MMOQuestObjectiveType.UseItemOnWorldObject && pendingUsableItem == o.UsableItem)
                pendingUsableItem = null;
            SetObjectiveProgress(state, index, state.GetProgress(index) + 1, true);
            Changed?.Invoke(this);
            return true;
        }

        // Called by the realm actor with its authoritative position.
        internal void CheckDiscoveries(Vector3 position)
        {
            bool changed = false;
            foreach (var state in activeQuests)
            {
                for (int i = 0; i < state.Quest.Objectives.Count; i++)
                {
                    var o = state.Quest.Objectives[i];
                    if (o.ObjectiveType != MMOQuestObjectiveType.Discover || state.GetProgress(i) >= o.RequiredCount) continue;
                    foreach (var site in o.Targets)
                    {
                        if (!site.Contains(position) || !state.TryMarkTarget(i, site.instanceId)) continue;
                        SetObjectiveProgress(state, i, state.GetProgress(i) + 1, true);
                        changed = true;
                    }
                }
            }
            if (changed) Changed?.Invoke(this);
        }

        public bool HasIncompleteKillObjective(MMOEnemyDefinition creatureDefinition, string creatureId, string spawnId = null)
        {
            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest == null)
                {
                    continue;
                }

                for (int i = 0; i < quest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                    if (objective.ObjectiveType != MMOQuestObjectiveType.KillCreature || state.GetProgress(i) >= objective.RequiredCount)
                    {
                        continue;
                    }

                    if (objective.IsScopedKill ? objective.IncludesSpawn(spawnId) : MatchesCreatureObjective(objective, creatureDefinition, creatureId))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool RecordCreatureKilled(MMOEnemyDefinition creatureDefinition, string creatureId)
        {
            return RecordCreatureKilled(creatureDefinition, creatureId, false);
        }

        public bool RecordCreatureKilled(
            MMOEnemyDefinition creatureDefinition,
            string creatureId,
            bool isPartyCredit, string spawnId = null)
        {
            bool changed = false;
            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest == null)
                {
                    continue;
                }

                for (int i = 0; i < quest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                    if (objective.ObjectiveType != MMOQuestObjectiveType.KillCreature
                        || state.GetProgress(i) >= objective.RequiredCount
                        || (isPartyCredit && objective.PartyCreditBehavior != MMOQuestPartyCreditBehavior.EligibleParty))
                    {
                        continue;
                    }

                    if (objective.IsScopedKill ? objective.IncludesSpawn(spawnId) : MatchesCreatureObjective(objective, creatureDefinition, creatureId))
                    {
                        SetObjectiveProgress(state, i, state.GetProgress(i) + 1, true);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Changed?.Invoke(this);
            }

            return changed;
        }

        public void RecordSpeakToNpc(string npcId)
        {
            if (RPGClone.Multiplayer.MMORealmCommands.ShouldRoute(this))
            {
                RPGClone.Multiplayer.MMORealmCommands.Send("quest.speak", npcId);
                return;
            }
            if (string.IsNullOrWhiteSpace(npcId))
            {
                return;
            }

            bool changed = false;
            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest == null)
                {
                    continue;
                }

                for (int i = 0; i < quest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                    if (objective.ObjectiveType == MMOQuestObjectiveType.SpeakToNpc
                        && objective.RequiredNpcId == npcId
                        && state.GetProgress(i) < objective.RequiredCount)
                    {
                        SetObjectiveProgress(state, i, objective.RequiredCount, true);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                Changed?.Invoke(this);
            }
        }

        public bool HasAvailableQuestForNpc(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId) || questCatalog == null)
            {
                return false;
            }

            foreach (MMOQuestDefinition quest in questCatalog.Quests)
            {
                if (quest != null && quest.OfferedByNpcId == npcId && CanAccept(quest))
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasReadyTurnInForNpc(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                return false;
            }

            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest != null && quest.TurnedInToNpcId == npcId && IsReadyToTurnIn(state))
                {
                    return true;
                }
            }

            return false;
        }

        public List<MMOQuestDefinition> GetAvailableQuestsForNpc(string npcId)
        {
            List<MMOQuestDefinition> quests = new();
            if (questCatalog == null)
            {
                return quests;
            }

            foreach (MMOQuestDefinition quest in questCatalog.Quests)
            {
                if (quest != null && quest.OfferedByNpcId == npcId && CanAccept(quest))
                {
                    quests.Add(quest);
                }
            }

            return quests;
        }

        public List<MMOQuestDefinition> GetTurnInQuestsForNpc(string npcId)
        {
            List<MMOQuestDefinition> quests = new();
            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest != null && quest.TurnedInToNpcId == npcId && IsReadyToTurnIn(state))
                {
                    quests.Add(quest);
                }
            }

            return quests;
        }

        public int GetExperienceReward(MMOQuestDefinition quest)
        {
            if (quest == null || quest.Rewards == null)
            {
                return 0;
            }

            return MMOExperienceScaling.CalculateQuestExperience(quest.Rewards.Experience, PlayerLevel, quest.QuestLevel);
        }

        public MMOQuestRuntimeState FindActiveState(MMOQuestDefinition quest)
        {
            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                if (state != null && state.Quest == quest)
                {
                    return state;
                }
            }

            return null;
        }

        public bool IsReadyToTurnIn(MMOQuestRuntimeState state)
        {
            if (state == null || state.Quest == null)
            {
                return false;
            }

            RefreshCollectionObjective(state, false);
            for (int i = 0; i < state.Quest.Objectives.Count; i++)
            {
                if (state.GetProgress(i) < state.Quest.Objectives[i].RequiredCount)
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsCompleted(MMOQuestDefinition quest)
        {
            return quest != null && completedQuests.Contains(quest);
        }

        private void ResolveReferences()
        {
            if (inventory == null)
            {
                inventory = GetComponent<MMOInventoryContainer>();
            }

            if (identity == null)
            {
                identity = GetComponent<MMOCharacterIdentity>();
            }

            if (wallet == null)
            {
                wallet = GetComponent<MMOCurrencyWallet>();
            }

            if (experience == null)
            {
                experience = GetComponent<MMOExperienceComponent>();
            }
        }

        private void OnInventoryChanged()
        {
            if (RPGClone.Multiplayer.MMORealmCommands.IsProjecting) return;
            RefreshCollectionObjectives(true);
            Changed?.Invoke(this);
        }

        private void RefreshCollectionObjectives(bool notifyProgress)
        {
            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                RefreshCollectionObjective(state, notifyProgress);
            }
        }

        private void RefreshCollectionObjective(MMOQuestRuntimeState state, bool notifyProgress)
        {
            if (state == null || state.Quest == null)
            {
                return;
            }

            ResolveReferences();
            for (int i = 0; i < state.Quest.Objectives.Count; i++)
            {
                MMOQuestObjectiveDefinition objective = state.Quest.Objectives[i];
                if (IsCollectObjective(objective) && objective.RequiredItem != null)
                {
                    int count = inventory != null ? inventory.CountItem(objective.RequiredItem) : 0;
                    SetObjectiveProgress(state, i, Mathf.Min(count, objective.RequiredCount), notifyProgress);
                }
            }
        }

        private void SetObjectiveProgress(MMOQuestRuntimeState state, int objectiveIndex, int value, bool notifyProgress)
        {
            if (state == null || state.Quest == null || objectiveIndex < 0 || objectiveIndex >= state.Quest.Objectives.Count)
            {
                return;
            }

            MMOQuestObjectiveDefinition objective = state.Quest.Objectives[objectiveIndex];
            int previousProgress = state.GetProgress(objectiveIndex);
            state.SetProgress(objectiveIndex, value);
            int currentProgress = state.GetProgress(objectiveIndex);
            if (!notifyProgress || currentProgress <= previousProgress)
            {
                return;
            }

            ObjectiveProgressed?.Invoke(new MMOQuestObjectiveProgressEvent(
                state.Quest,
                objective,
                objectiveIndex,
                previousProgress,
                currentProgress,
                objective.RequiredCount,
                state.LastTargetLabel(objectiveIndex)));
        }

        private static bool IsCollectObjective(MMOQuestObjectiveDefinition objective)
        {
            return objective != null
                && (objective.ObjectiveType == MMOQuestObjectiveType.CollectItem
                    || objective.ObjectiveType == MMOQuestObjectiveType.CollectQuestItem);
        }

        private static bool MatchesCreatureObjective(MMOQuestObjectiveDefinition objective, MMOEnemyDefinition creatureDefinition, string creatureId)
        {
            if (objective == null)
            {
                return false;
            }

            bool matchesDefinition = objective.RequiredCreature != null && objective.RequiredCreature == creatureDefinition;
            bool matchesId = !string.IsNullOrWhiteSpace(objective.RequiredCreatureId) && objective.RequiredCreatureId == creatureId;
            bool matchesDefinitionName = creatureDefinition != null
                && !string.IsNullOrWhiteSpace(objective.RequiredCreatureId)
                && objective.RequiredCreatureId == creatureDefinition.name;
            return matchesDefinition || matchesId || matchesDefinitionName;
        }

        private bool ConsumeTurnInItems(MMOQuestDefinition quest)
        {
            ResolveReferences();
            if (inventory == null || quest == null)
            {
                return false;
            }

            foreach (MMOQuestObjectiveDefinition objective in quest.Objectives)
            {
                if (!IsCollectObjective(objective) || !objective.ConsumeRequiredItemsOnTurnIn || objective.RequiredItem == null)
                {
                    continue;
                }

                if (inventory.CountItem(objective.RequiredItem) < objective.RequiredCount)
                {
                    return false;
                }
            }

            foreach (MMOQuestObjectiveDefinition objective in quest.Objectives)
            {
                if (IsCollectObjective(objective) && objective.ConsumeRequiredItemsOnTurnIn && objective.RequiredItem != null)
                {
                    inventory.TryRemoveItem(objective.RequiredItem, objective.RequiredCount);
                }
            }

            return true;
        }

        private void RemoveCompletedQuestItems(MMOQuestDefinition quest)
        {
            ResolveReferences();
            if (inventory == null || quest == null)
            {
                return;
            }

            List<MMOItemDefinition> cleanupItems = new();
            foreach (MMOItemStack stack in quest.StartItems)
            {
                AddQuestCleanupItem(cleanupItems, stack != null ? stack.Item : null, true);
            }

            foreach (MMOQuestObjectiveDefinition objective in quest.Objectives)
            {
                if (objective == null)
                {
                    continue;
                }

                AddQuestCleanupItem(cleanupItems, objective.UsableItem, objective.ObjectiveType == MMOQuestObjectiveType.UseItemOnWorldObject);
                AddQuestCleanupItem(cleanupItems, objective.RequiredItem, objective.ObjectiveType == MMOQuestObjectiveType.CollectQuestItem || objective.ObjectiveType == MMOQuestObjectiveType.Interact);
            }

            foreach (MMOItemDefinition item in cleanupItems)
            {
                if (item == null || IsItemNeededByActiveQuest(item))
                {
                    continue;
                }

                int quantity = inventory.CountItem(item);
                if (quantity > 0)
                {
                    inventory.TryRemoveItem(item, quantity);
                }

                if (pendingUsableItem == item)
                {
                    pendingUsableItem = null;
                }
            }
        }

        private static void AddQuestCleanupItem(List<MMOItemDefinition> cleanupItems, MMOItemDefinition item, bool objectiveOwnsItem)
        {
            if (item == null || cleanupItems.Contains(item))
            {
                return;
            }

            if (objectiveOwnsItem || item.ItemType == MMOItemType.Quest)
            {
                cleanupItems.Add(item);
            }
        }

        private bool IsItemNeededByActiveQuest(MMOItemDefinition item)
        {
            if (item == null)
            {
                return false;
            }

            foreach (MMOQuestRuntimeState activeState in activeQuests)
            {
                MMOQuestDefinition activeQuest = activeState.Quest;
                if (activeQuest == null)
                {
                    continue;
                }

                for (int i = 0; i < activeQuest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = activeQuest.Objectives[i];
                    if (objective == null || activeState.GetProgress(i) >= objective.RequiredCount)
                    {
                        continue;
                    }

                    if (objective.RequiredItem == item || objective.UsableItem == item)
                    {
                        return true;
                    }
                }

                foreach (MMOItemStack stack in activeQuest.StartItems)
                {
                    if (stack != null && stack.Item == item)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CanReceive(IReadOnlyList<MMOItemStack> stacks, MMOItemDefinition choice)
        {
            var items = new List<MMOItemDefinition>();
            foreach (var stack in stacks)
                if (stack != null && !stack.IsEmpty)
                    for (int n = 0; n < stack.Quantity; n++) items.Add(stack.Item);
            if (choice != null) items.Add(choice);
            return items.Count == 0 || (inventory != null && inventory.CanAddItems(items));
        }

        private void GrantStartItems(MMOQuestDefinition quest)
        {
            ResolveReferences();
            if (inventory == null || quest == null)
            {
                return;
            }

            foreach (MMOItemStack stack in quest.StartItems)
            {
                if (stack != null && !stack.IsEmpty)
                {
                    inventory.TryAddStack(stack, out _);
                }
            }
        }

        private void GrantRewards(MMOQuestDefinition quest, MMOItemDefinition chosenReward)
        {
            ResolveReferences();
            MMOQuestRewardDefinition rewards = quest.Rewards;
            if (rewards == null)
            {
                return;
            }

            if (rewards.Experience > 0)
            {
                int scaledExperience = MMOExperienceScaling.CalculateQuestExperience(rewards.Experience, PlayerLevel, quest.QuestLevel);
                experience?.AddExperience(scaledExperience);
            }

            if (rewards.MoneyCopper > 0)
            {
                wallet?.AddCopper(rewards.MoneyCopper);
            }

            if (inventory != null)
            {
                foreach (MMOItemStack stack in rewards.GuaranteedItems)
                {
                    if (stack != null && !stack.IsEmpty)
                    {
                        inventory.TryAddStack(stack, out _);
                    }
                }

                MMOItemDefinition selectedChoice = ChooseRewardItem(rewards, chosenReward);
                if (selectedChoice != null)
                {
                    inventory.TryAddItem(selectedChoice, 1, out _);
                }
            }
        }

        private MMOItemDefinition ChooseRewardItem(MMOQuestRewardDefinition rewards, MMOItemDefinition chosenReward)
        {
            if (rewards.ChoiceItems.Count == 0)
            {
                return null;
            }

            if (chosenReward != null && rewards.ChoicesFor(this).Contains(chosenReward))
            {
                return chosenReward;
            }

            return null;
        }

        private static bool HasChoiceRewards(MMOQuestRewardDefinition rewards)
        {
            if (rewards == null)
            {
                return false;
            }

            foreach (MMOItemDefinition item in rewards.ChoiceItems)
            {
                if (item != null)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasOpenUseObjectiveForItem(MMOItemDefinition item)
        {
            if (item == null)
            {
                return false;
            }

            foreach (MMOQuestRuntimeState state in activeQuests)
            {
                MMOQuestDefinition quest = state.Quest;
                if (quest == null)
                {
                    continue;
                }

                for (int i = 0; i < quest.Objectives.Count; i++)
                {
                    MMOQuestObjectiveDefinition objective = quest.Objectives[i];
                    if (objective.ObjectiveType == MMOQuestObjectiveType.UseItemOnWorldObject
                        && objective.UsableItem == item
                        && state.GetProgress(i) < objective.RequiredCount)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool FindAction(string category, string instance, bool shared, out MMOQuestRuntimeState state, out int objectiveIndex)
        {
            foreach (var active in activeQuests)
            {
                for (int i = 0; i < active.Quest.Objectives.Count; i++)
                {
                    var o = active.Quest.Objectives[i];
                    if (o.RequiredWorldObjectId != category || !active.NeedsTarget(i, instance)) continue;
                    if (shared && o.PartyCreditBehavior != MMOQuestPartyCreditBehavior.EligibleParty) continue;
                    if (o.ObjectiveType == MMOQuestObjectiveType.UseItemOnWorldObject)
                    {
                        if (!o.UsableItem || (!shared && pendingUsableItem != o.UsableItem)) continue;
                        ResolveReferences();
                        if (!inventory || inventory.CountItem(o.UsableItem) == 0) continue;
                    }
                    else if (o.ObjectiveType != MMOQuestObjectiveType.Interact) continue;
                    state = active;
                    objectiveIndex = i;
                    return true;
                }
            }
            state = null;
            objectiveIndex = -1;
            return false;
        }
    }
}
