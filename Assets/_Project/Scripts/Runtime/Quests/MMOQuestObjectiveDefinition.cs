using System;
using System.Collections.Generic;
using RPGClone.Enemies;
using RPGClone.Inventory;
using UnityEngine;

namespace RPGClone.Quests
{
    [Serializable]
    public sealed class MMOQuestTarget
    {
        public string key;
        public string label;
        public string instanceId;
        public Vector3 position;
        [Min(1f)] public float radius = 6f;
        [Min(1f)] public float heightTolerance = 3f;

        public bool Contains(Vector3 point)
        {
            Vector3 delta = point - position;
            return Mathf.Abs(delta.y) <= heightTolerance && delta.x * delta.x + delta.z * delta.z <= radius * radius;
        }
    }

    [Serializable]
    public sealed class MMOQuestObjectiveDefinition
    {
        [SerializeField] private string objectiveId = "objective";
        [SerializeField] private MMOQuestObjectiveType objectiveType;
        [SerializeField] private string summary = "Complete the objective.";
        [SerializeField, Min(1)] private int requiredCount = 1;
        [SerializeField] private MMOItemDefinition requiredItem;
        [SerializeField] private MMOItemDefinition usableItem;
        [Tooltip("For kills, select any level of the target population. All levels and placements count.")]
        [SerializeField] private MMOEnemyDefinition requiredCreature;
        [SerializeField] private string requiredCreatureId;
        [SerializeField] private string requiredWorldObjectId;
        [SerializeField] private string requiredNpcId;
        [SerializeField] private MMOQuestPartyCreditBehavior partyCreditBehavior = MMOQuestPartyCreditBehavior.ActorOnly;
        [SerializeField] private bool consumeRequiredItemsOnTurnIn = true;
        [SerializeField] private List<MMOQuestObjectiveMapHint> mapHints = new();

        [SerializeField] private MMOQuestTargetRule targetRule;
        [SerializeField] private List<MMOQuestTarget> targets = new();
        [Tooltip("For mixed hunts, add one definition per additional population sharing the same counter.")]
        [SerializeField] private List<MMOEnemyDefinition> alternativeKillPopulations = new();

        [SerializeField] private bool requireEarlierObjectives;
        [SerializeField] private bool spendUsableItem;
        [SerializeField] private MMOItemDefinition actionReward;
        public bool RequireEarlierObjectives => requireEarlierObjectives;
        public bool SpendUsableItem => spendUsableItem;
        public MMOItemDefinition ActionReward => actionReward;

        public void ConfigureFieldAction(bool spendTool = false, MMOItemDefinition reward = null)
        {
            requireEarlierObjectives = true;
            spendUsableItem = spendTool;
            actionReward = reward;
        }

        public MMOQuestTargetRule TargetRule => targetRule;
        public IReadOnlyList<MMOQuestTarget> Targets => targets;
        public IReadOnlyList<MMOEnemyDefinition> AlternativeKillPopulations => alternativeKillPopulations;

        public bool MatchesKillPopulation(MMOEnemyDefinition candidate)
        {
            if (objectiveType != MMOQuestObjectiveType.KillCreature || !candidate
                || string.IsNullOrWhiteSpace(candidate.PopulationId)) return false;
            if (requiredCreature && requiredCreature.SharesPopulation(candidate)) return true;
            foreach (var alternative in alternativeKillPopulations)
                if (alternative && alternative.SharesPopulation(candidate)) return true;
            return false;
        }

        public bool MatchesLootSource(MMOEnemyController enemy, MMOQuestDefinition quest)
        {
            if (requiredItem == null || !string.IsNullOrWhiteSpace(requiredWorldObjectId)
                || enemy == null || enemy.Definition == null || enemy.Definition.LootTable == null)
                return false;

            if (requiredCreature != null)
            {
                if (!requiredCreature.SharesPopulation(enemy.Definition)) return false;
            }
            else if (!string.IsNullOrWhiteSpace(requiredCreatureId)
                && requiredCreatureId != enemy.name && requiredCreatureId != enemy.Definition.name)
                return false;

            foreach (var entry in enemy.Definition.LootTable.Entries)
            {
                if (entry != null && entry.Item == requiredItem && entry.DropChance > 0f
                    && entry.IncludesLevel(enemy.Definition.Level)
                    && (entry.RequiredQuest == null || entry.RequiredQuest == quest))
                    return true;
            }
            return false;
        }

        public void ConfigureTargets(MMOQuestTargetRule rule, IEnumerable<MMOQuestTarget> sites,
            MMOQuestPartyCreditBehavior party = MMOQuestPartyCreditBehavior.ActorOnly)
        {
            targetRule = rule;
            targets = new List<MMOQuestTarget>(sites);
            partyCreditBehavior = party;
            if (rule == MMOQuestTargetRule.AllNamed)
            {
                var keys = new HashSet<string>();
                foreach (var site in targets) keys.Add(site.key);
                requiredCount = keys.Count;
            }
        }

        public string ObjectiveId => string.IsNullOrWhiteSpace(objectiveId) ? summary : objectiveId;
        public MMOQuestObjectiveType ObjectiveType => objectiveType;
        public string Summary => string.IsNullOrWhiteSpace(summary) ? ObjectiveId : summary;
        public int RequiredCount => Mathf.Max(1, requiredCount);
        public MMOItemDefinition RequiredItem => requiredItem;
        public MMOItemDefinition UsableItem => usableItem;
        public MMOEnemyDefinition RequiredCreature => requiredCreature;
        public string RequiredCreatureId => requiredCreatureId;
        public string RequiredWorldObjectId => requiredWorldObjectId;
        public string RequiredNpcId => requiredNpcId;
        // Older kill objectives predate shared credit. Keep authored rules for non-kill interactions.
        public MMOQuestPartyCreditBehavior PartyCreditBehavior => objectiveType == MMOQuestObjectiveType.KillCreature
            ? MMOQuestPartyCreditBehavior.EligibleParty : partyCreditBehavior;
        public bool ConsumeRequiredItemsOnTurnIn => consumeRequiredItemsOnTurnIn;
        public IReadOnlyList<MMOQuestObjectiveMapHint> MapHints => mapHints;

        public void Configure(
            string newObjectiveId,
            MMOQuestObjectiveType newObjectiveType,
            string newSummary,
            int newRequiredCount,
            MMOItemDefinition newRequiredItem = null,
            MMOItemDefinition newUsableItem = null,
            MMOEnemyDefinition newRequiredCreature = null,
            string newRequiredCreatureId = "",
            string newRequiredWorldObjectId = "",
            string newRequiredNpcId = "",
            bool newConsumeRequiredItemsOnTurnIn = true,
            IEnumerable<MMOEnemyDefinition> newAlternativeKillPopulations = null)
        {
            objectiveId = string.IsNullOrWhiteSpace(newObjectiveId) ? newObjectiveId : newObjectiveId.Trim();
            objectiveType = newObjectiveType;
            summary = newSummary;
            requiredCount = Mathf.Max(1, newRequiredCount);
            requiredItem = newRequiredItem;
            usableItem = newUsableItem;
            requiredCreature = newRequiredCreature;
            alternativeKillPopulations = newAlternativeKillPopulations == null
                ? new() : new List<MMOEnemyDefinition>(newAlternativeKillPopulations);
            requiredCreatureId = newRequiredCreatureId;
            requiredWorldObjectId = newRequiredWorldObjectId;
            requiredNpcId = newRequiredNpcId;
            consumeRequiredItemsOnTurnIn = newConsumeRequiredItemsOnTurnIn;
        }

        public void SetMapHints(IEnumerable<MMOQuestObjectiveMapHint> newMapHints)
        {
            mapHints = newMapHints != null ? new List<MMOQuestObjectiveMapHint>(newMapHints) : new List<MMOQuestObjectiveMapHint>();
        }
    }
}
