using System;
using System.Collections.Generic;
using System.IO;
using RPGClone.Quests;
using RPGClone.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTools
{
    // Authoring only: saved identities are consumed unchanged by editor and player builds.
    [InitializeOnLoad]
    public static class MMOWorldIdentityPreparation
    {
        private const string Request = "Library/DedicatedBuild/prepare-world-identities.flag";
        static MMOWorldIdentityPreparation() => EditorApplication.update += Check;

        private static void Check()
        {
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
            File.Delete(Request);
            try
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save/review the open scene before preparing world identities.");
                Scene scene = SceneManager.GetActiveScene();
                if (scene.path != "Assets/Scenes/OrcishStarterValley.unity")
                    scene = EditorSceneManager.OpenScene("Assets/Scenes/OrcishStarterValley.unity");
                if (scene.rootCount == 0) throw new InvalidOperationException("World scene has no root objects.");
                HashSet<string> identities = new();
                int changed = 0, count = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (MMOQuestWorldInteractable node in root.GetComponentsInChildren<MMOQuestWorldInteractable>(true))
                    {
                        count++;
                        if (!string.IsNullOrWhiteSpace(node.InstanceId) && identities.Add(node.InstanceId)) continue;
                        Undo.RecordObject(node, "Assign world object network identity");
                        string id = Guid.NewGuid().ToString("N");
                        node.ConfigureInstanceId(id);
                        identities.Add(id);
                        EditorUtility.SetDirty(node);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(node);
                        changed++;
                    }
                HashSet<string> enemyIds = new();
                int enemies = 0, changedEnemies = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (MMOEnemyController enemy in root.GetComponentsInChildren<MMOEnemyController>(true))
                    {
                        enemies++;
                        SerializedObject serialized = new(enemy);
                        SerializedProperty property = serialized.FindProperty("stableSpawnId");
                        if (Guid.TryParseExact(property.stringValue, "N", out _) && enemyIds.Add(property.stringValue)) continue;
                        Undo.RecordObject(enemy, "Assign enemy network identity");
                        property.stringValue = Guid.NewGuid().ToString("N");
                        enemyIds.Add(property.stringValue);
                        serialized.ApplyModifiedProperties();
                        PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
                        changedEnemies++;
                    }
                if (changed > 0 || changedEnemies > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("World scene could not be saved.");
                }
                if (!File.ReadAllText(scene.path).StartsWith("%YAML 1.1")) throw new InvalidOperationException("World scene serialization is invalid.");
                File.WriteAllText("Library/DedicatedBuild/world-identity-result.json", JsonUtility.ToJson(new Result
                    { succeeded = true, count = count, changed = changed, enemies = enemies, changedEnemies = changedEnemies, roots = scene.rootCount }, true));
            }
            catch (Exception exception)
            {
                File.WriteAllText("Library/DedicatedBuild/world-identity-result.json", JsonUtility.ToJson(new Result { error = exception.ToString() }, true));
            }
        }

        [Serializable] private sealed class Result { public bool succeeded; public int count; public int changed; public int enemies; public int changedEnemies; public int roots; public string error; }
    }
}
