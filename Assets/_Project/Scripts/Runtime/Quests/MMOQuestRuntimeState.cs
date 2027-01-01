using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace RPGClone.Quests
{
    [Serializable]
    public sealed class MMOQuestRuntimeState
    {
        [SerializeField] private MMOQuestDefinition quest;
        [SerializeField] private bool completed;
        [SerializeField] private bool tracked = true;
        [SerializeField] private List<int> objectiveProgress = new();

        // Never infer visited locations from an old numeric save. A partially
        // completed legacy objective keeps its counter until this attempt ends.
        [SerializeField] private List<string> creditedTargets = new();
        [SerializeField] private List<string> legacyCounters = new();
        public IReadOnlyList<string> CreditedTargets => creditedTargets;
        public IReadOnlyList<string> LegacyCounters => legacyCounters;

        public void RestoreProgress(List<string> ids, List<int> counts, List<string> credits, List<string> legacy)
        {
            creditedTargets = credits == null ? new List<string>() : new List<string>(credits);
            legacyCounters = legacy == null ? new List<string>() : new List<string>(legacy);
            bool oldFormat = ids == null || ids.Count == 0;
            for (int i = 0; i < quest.Objectives.Count; ++i)
            {
                var o = quest.Objectives[i];
                int slot = oldFormat ? i : ids.IndexOf(o.ObjectiveId);
                int value = counts != null && slot >= 0 && slot < counts.Count ? counts[slot] : 0;
                if (oldFormat && value > 0 && o.TargetRule != MMOQuestTargetRule.Any)
                    legacyCounters.Add(o.ObjectiveId);
                if (UsesChecklist(o))
                {
                    var seen = new HashSet<string>();
                    foreach (var site in o.Targets)
                        if (HasTarget(o, site.key)) seen.Add(site.key);
                    value = seen.Count;
                }
                SetProgress(i, value);
            }
        }

        public bool UsesChecklist(MMOQuestObjectiveDefinition o) =>
            o.TargetRule != MMOQuestTargetRule.Any && !legacyCounters.Contains(o.ObjectiveId);

        public bool HasTarget(MMOQuestObjectiveDefinition o, string key) =>
            creditedTargets.Contains(o.ObjectiveId + "/" + key);

        public string LastTargetLabel(int index)
        {
            var objective = quest.Objectives[index];
            if (!UsesChecklist(objective) || objective.TargetRule != MMOQuestTargetRule.AllNamed) return null;
            for (int i = creditedTargets.Count - 1; i >= 0; i--)
                foreach (var target in objective.Targets)
                    if (creditedTargets[i] == objective.ObjectiveId + "/" + target.key) return target.label;
            return null;
        }

        public bool NeedsTarget(int index, string instanceId)
        {
            var o = quest.Objectives[index];
            if (GetProgress(index) >= o.RequiredCount) return false;
            if (!UsesChecklist(o)) return true;
            foreach (var site in o.Targets)
                if (site.instanceId == instanceId) return !HasTarget(o, site.key);
            return false;
        }

        // Reopen the last pickup if its item was lost. Each named site grants one unit.
        internal int ReconcilePickups(MMOQuestObjectiveDefinition objective, int quantity)
        {
            string prefix = objective.ObjectiveId + "/";
            int kept = 0;
            for (int i = 0; i < creditedTargets.Count; ++i)
            {
                if (!creditedTargets[i].StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (kept < quantity) kept++;
                else creditedTargets.RemoveAt(i--);
            }
            return kept;
        }

        internal bool TryMarkTarget(int index, string instanceId)
        {
            var o = quest.Objectives[index];
            if (!NeedsTarget(index, instanceId)) return false;
            if (UsesChecklist(o))
            {
                var site = o.Targets.First(t => t.instanceId == instanceId);
                creditedTargets.Add(o.ObjectiveId + "/" + site.key);
            }
            return true;
        }

        public MMOQuestDefinition Quest => quest;
        public bool Completed => completed;
        public bool Tracked => tracked;
        public IReadOnlyList<int> ObjectiveProgress => objectiveProgress;

        public MMOQuestRuntimeState(MMOQuestDefinition quest)
        {
            this.quest = quest;
            EnsureProgressSlots();
        }

        public void SetTracked(bool value)
        {
            tracked = value;
        }

        public int GetProgress(int objectiveIndex)
        {
            EnsureProgressSlots();
            return objectiveIndex >= 0 && objectiveIndex < objectiveProgress.Count ? objectiveProgress[objectiveIndex] : 0;
        }

        public void SetProgress(int objectiveIndex, int value)
        {
            EnsureProgressSlots();
            if (objectiveIndex < 0 || objectiveIndex >= objectiveProgress.Count)
            {
                return;
            }

            int requiredCount = quest != null && objectiveIndex < quest.Objectives.Count
                ? quest.Objectives[objectiveIndex].RequiredCount
                : int.MaxValue;
            objectiveProgress[objectiveIndex] = Mathf.Clamp(value, 0, requiredCount);
        }

        public void AddProgress(int objectiveIndex, int value)
        {
            SetProgress(objectiveIndex, GetProgress(objectiveIndex) + Mathf.Max(0, value));
        }

        public void MarkCompleted()
        {
            completed = true;
            tracked = false;
        }

        public void EnsureProgressSlots()
        {
            objectiveProgress ??= new List<int>();
            int requiredSlots = quest != null ? quest.Objectives.Count : 0;
            while (objectiveProgress.Count < requiredSlots)
            {
                objectiveProgress.Add(0);
            }

            if (objectiveProgress.Count > requiredSlots)
            {
                objectiveProgress.RemoveRange(requiredSlots, objectiveProgress.Count - requiredSlots);
            }
        }
    }

    public readonly struct MMOQuestObjectiveProgressEvent
    {
        public MMOQuestObjectiveProgressEvent(
            MMOQuestDefinition quest,
            MMOQuestObjectiveDefinition objective,
            int objectiveIndex,
            int previousProgress,
            int currentProgress,
            int requiredCount, string targetLabel = null)
        {
            TargetLabel = targetLabel;
            Quest = quest;
            Objective = objective;
            ObjectiveIndex = objectiveIndex;
            PreviousProgress = previousProgress;
            CurrentProgress = currentProgress;
            RequiredCount = requiredCount;
        }

        public MMOQuestDefinition Quest { get; }
        public MMOQuestObjectiveDefinition Objective { get; }
        public int ObjectiveIndex { get; }
        public int PreviousProgress { get; }
        public int CurrentProgress { get; }
        public int RequiredCount { get; }
        public string TargetLabel { get; }
        public bool CompletedThisUpdate => PreviousProgress < RequiredCount && CurrentProgress >= RequiredCount;
    }
}
