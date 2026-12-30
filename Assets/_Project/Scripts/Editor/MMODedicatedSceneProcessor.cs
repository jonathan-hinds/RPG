using System.Collections.Generic;
using System.Linq;
using RPGClone.Multiplayer;
using RPGClone.Quests;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTools
{
    /// <summary>Strips presentation from the build's scene copy, never the source scene.</summary>
    [BuildCallbackVersion(3)]
    public sealed class MMODedicatedSceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            Dictionary<string, string> worldIds = new();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (RPGClone.Quests.MMOQuestWorldInteractable node in root.GetComponentsInChildren<RPGClone.Quests.MMOQuestWorldInteractable>(true))
                    if (string.IsNullOrWhiteSpace(node.InstanceId) || !worldIds.TryAdd(node.InstanceId, node.WorldObjectId))
                        throw new BuildFailedException("Missing/duplicate world object instance ID. Prepare world identities before building.");
            HashSet<string> enemyIds = new();
            HashSet<string> populations = new();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (RPGClone.Enemies.MMOEnemyController enemy in root.GetComponentsInChildren<RPGClone.Enemies.MMOEnemyController>(true))
                {
                    if (!System.Guid.TryParseExact(enemy.SpawnId, "N", out _) || !enemyIds.Add(enemy.SpawnId))
                        throw new BuildFailedException("Missing/duplicate persistent enemy ID. Prepare world identities before building.");
                    if (enemy.Definition && !string.IsNullOrWhiteSpace(enemy.Definition.PopulationId))
                        populations.Add(enemy.Definition.PopulationId);
                }
            if (scene.name == "Experimental_ClassicInspiredWorld")
                ValidateQuestTargets(scene, worldIds, populations);
            if (report == null || report.summary.platform != BuildTarget.StandaloneLinux64
                || report.summary.GetSubtarget<StandaloneBuildSubtarget>() != StandaloneBuildSubtarget.Server) return;
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                    if (canvas != null) Object.DestroyImmediate(canvas.gameObject);
                if (root == null) continue;
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (component == null) continue;
                    string scope = component.GetType().Namespace ?? string.Empty;
                    if (scope == "RPGClone.UI" || scope == "RPGClone.Vfx") Object.DestroyImmediate(component);
                    else if (component is RPGClone.Characters.MMOCharacterAppearanceVisuals
                        || component is RPGClone.Characters.MMONpcVisualAuthoring
                        || component is RPGClone.Player.MMOPlayerEquipmentVisuals) component.enabled = false;
                }
                foreach (Camera camera in root.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
                foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(listener);
                foreach (NavMeshAgent agent in root.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
            }
        }

        [MenuItem("Tools/RPG Clone/Dedicated/Validate World Quests")]
        private static void ValidateCurrentWorld()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "Experimental_ClassicInspiredWorld")
                throw new BuildFailedException("Open Experimental_ClassicInspiredWorld first.");
            new MMODedicatedSceneProcessor().OnProcessScene(scene, null);
            Debug.Log("World quests validated against realm content and scene identities.");
        }

        private static void ValidateQuestTargets(Scene scene, Dictionary<string, string> worldIds, HashSet<string> populations)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MMOQuestCatalog>("Assets/_Project/Configs/Quests/Starter_Quest_Catalog.asset");
            var realm = AssetDatabase.LoadAssetAtPath<MMORealmContent>("Assets/Resources/RPGClone/Realm/Content.asset");
            if (!catalog || !realm) throw new BuildFailedException("Prepare the realm quest catalog before building.");
            var givers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MMOQuestNpc>(true)).ToList();
            var questIds = new HashSet<string>();
            foreach (var quest in catalog.Quests)
            {
                if (!quest || !questIds.Add(quest.QuestId) || !realm.quests.Contains(quest))
                    throw new BuildFailedException($"Missing, duplicate or unpackaged quest in starter catalog: {quest}");
                if (!givers.Any(n => n.NpcId == quest.OfferedByNpcId && n.OfferedQuests.Contains(quest))
                    || !givers.Any(n => n.NpcId == quest.TurnedInToNpcId))
                    throw new BuildFailedException($"{quest.name} needs an offer and a turn-in NPC.");
                var objectiveIds = new HashSet<string>();
                foreach (var objective in quest.Objectives)
                {
                    string context = quest.QuestId + "/" + objective.ObjectiveId;
                    if (!objectiveIds.Add(objective.ObjectiveId))
                        throw new BuildFailedException($"Duplicate objective {context}.");
                    if (objective.ObjectiveType == MMOQuestObjectiveType.KillCreature)
                    {
                        var seen = new HashSet<string>();
                        foreach (var target in objective.AlternativeKillPopulations.Prepend(objective.RequiredCreature))
                            if (!target || !populations.Contains(target.PopulationId) || !seen.Add(target.PopulationId))
                                throw new BuildFailedException($"Missing, unplaced or duplicate kill population for {context}.");
                    }
                    if (objective.TargetRule == MMOQuestTargetRule.Any) continue;
                    var keys = new HashSet<string>();
                    var instances = new HashSet<string>();
                    foreach (var target in objective.Targets)
                    {
                        if (string.IsNullOrWhiteSpace(target.key) || string.IsNullOrWhiteSpace(target.instanceId)
                            || !instances.Add(target.instanceId))
                            throw new BuildFailedException($"Missing key or duplicate instance in {context}.");
                        keys.Add(target.key);
                        if (objective.ObjectiveType == MMOQuestObjectiveType.Discover)
                        {
                            if (target.radius <= 0 || target.heightTolerance <= 0)
                                throw new BuildFailedException($"Empty discovery area for {context}.");
                        }
                        else if (!worldIds.TryGetValue(target.instanceId, out var category) || category != objective.RequiredWorldObjectId)
                            throw new BuildFailedException($"Missing or mismatched site {target.label} for {context}.");
                    }
                    if (keys.Count < objective.RequiredCount ||
                        (objective.TargetRule == MMOQuestTargetRule.AllNamed && keys.Count != objective.RequiredCount))
                        throw new BuildFailedException($"Incorrect target count for {context}.");
                }
            }
        }
    }
}
