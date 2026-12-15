using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTools
{
    /// <summary>Strips presentation from the build's scene copy, never the source scene.</summary>
    [BuildCallbackVersion(2)]
    public sealed class MMODedicatedSceneProcessor : IProcessSceneWithReport
    {
        public int callbackOrder => 100;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            System.Collections.Generic.HashSet<string> worldIds = new();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (RPGClone.Quests.MMOQuestWorldInteractable node in root.GetComponentsInChildren<RPGClone.Quests.MMOQuestWorldInteractable>(true))
                    if (string.IsNullOrWhiteSpace(node.InstanceId) || !worldIds.Add(node.InstanceId))
                        throw new BuildFailedException("Missing/duplicate world object instance ID. Prepare world identities before building.");
            System.Collections.Generic.HashSet<string> enemyIds = new();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (RPGClone.Enemies.MMOEnemyController enemy in root.GetComponentsInChildren<RPGClone.Enemies.MMOEnemyController>(true))
                    if (!System.Guid.TryParseExact(enemy.SpawnId, "N", out _) || !enemyIds.Add(enemy.SpawnId))
                        throw new BuildFailedException("Missing/duplicate persistent enemy ID. Prepare world identities before building.");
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
    }
}
