using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace RPGClone.EditorTools
{
    [InitializeOnLoad]
    public static class MMORegressionTestRequests
    {
        private const string RequestPath = "Library/DedicatedBuild/run-regression-tests.flag";
        private static TestRunnerApi runner;
        static MMORegressionTestRequests() => EditorApplication.update += Check;
        private static void Check()
        {
            if (!File.Exists(RequestPath) || runner != null || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
            File.Delete(RequestPath);
            runner = ScriptableObject.CreateInstance<TestRunnerApi>();
            runner.RegisterCallbacks(new Results());
            runner.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }
        private sealed class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                TestRunnerApi.SaveResultToFile(result, "Library/DedicatedBuild/regression-results.xml");
                File.WriteAllText("Library/DedicatedBuild/regression-summary.txt", $"Passed: {result.PassCount}\nFailed: {result.FailCount}\nSkipped: {result.SkipCount}\n");
                Object.DestroyImmediate(runner);
                runner = null;
            }
        }
    }
}
