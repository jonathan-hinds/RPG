using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.EditorTools
{
    /// <summary>File-based build requests survive editor restarts and build-target reloads.</summary>
    [InitializeOnLoad]
    public static class MMODedicatedBuildRequests
    {
        private const string RequestPath = "Library/DedicatedBuild/request.json";
        private const string ResultPath = "Library/DedicatedBuild/result.json";
        private static bool busy;
        public static bool ServerBuildInProgress { get; private set; }
        private static double nextCheck;
        static MMODedicatedBuildRequests() => EditorApplication.update += Check;

        private static void Check()
        {
            if (busy || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode
                || EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 1;
            if (!File.Exists(RequestPath)) return;
            Request request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath));
            BuildTarget target = request.server ? BuildTarget.StandaloneLinux64 : BuildTarget.StandaloneWindows64;
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, target);
                return;
            }
            busy = true;
            File.Delete(RequestPath);
            try
            {
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Review unsaved scenes before building.");
                MMODedicatedBuilds.PrepareContent();
                const string world = RPGClone.Multiplayer.MMORealmConfiguration.WorldScenePath;
                string[] scenes = request.server ? new[] { world }
                    : new[] { "Assets/Scenes/CharacterSelection.unity", world };
                ServerBuildInProgress = request.server;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, target = target,
                    subtarget = (int)(request.server ? StandaloneBuildSubtarget.Server : StandaloneBuildSubtarget.Player),
                    locationPathName = request.outputPath,
                    options = BuildOptions.CompressWithLz4 | BuildOptions.StrictMode | (request.clean ? BuildOptions.CleanBuildCache : BuildOptions.None)
                });
                string errors = string.Join("\n", report.steps.SelectMany(step => step.messages)
                    .Where(message => message.type == LogType.Error || message.type == LogType.Exception).Select(message => message.content));
                File.WriteAllText(ResultPath, JsonUtility.ToJson(new Result { succeeded = report.summary.result == BuildResult.Succeeded,
                    outputPath = request.outputPath, bytes = report.summary.totalSize, errors = errors, completedUtc = DateTime.UtcNow.ToString("O") }, true));
            }
            catch (Exception exception)
            {
                File.WriteAllText(ResultPath, JsonUtility.ToJson(new Result { errors = exception.ToString(), completedUtc = DateTime.UtcNow.ToString("O") }, true));
            }
            finally { ServerBuildInProgress = false; busy = false; }
        }

        [Serializable] private sealed class Request { public bool server; public bool clean; public string outputPath; }
        [Serializable] private sealed class Result { public bool succeeded; public string outputPath; public ulong bytes; public string errors; public string completedUtc; }
    }
}
