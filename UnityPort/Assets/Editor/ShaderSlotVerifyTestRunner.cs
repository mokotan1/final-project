#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class ShaderSlotVerifyTestRunner
    {
        const string OutDir = @"D:\final_project\docs\devlog\2026-11-10-shader-slot-verify\tests";
        static TestRunnerApi _api;

        [MenuItem("CushionChallenge/Shader Slot Verify/Run Focused EditMode Tests")]
        public static void RunFocusedEditMode() =>
            Run("EditMode-focused", TestMode.EditMode, new[]
            {
                "BallScrollMathTests",
                "ScoreGainSlotAudioTests"
            });

        [MenuItem("CushionChallenge/Shader Slot Verify/Run Full EditMode Suite")]
        public static void RunFullEditMode() =>
            Run("EditMode-full", TestMode.EditMode, null);

        [MenuItem("CushionChallenge/Shader Slot Verify/Run Full PlayMode Suite")]
        public static void RunFullPlayMode() =>
            Run("PlayMode-full", TestMode.PlayMode, null);

        [MenuItem("CushionChallenge/Shader Slot Verify/Build Windows Player")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory(OutDir);
            var log = Path.Combine(OutDir, "build.log");
            try
            {
                PortBuild.PerformBuild();
                File.WriteAllText(log, "BuildResult=Succeeded\n" + DateTime.UtcNow.ToString("o") + "\n");
                Debug.Log("ShaderSlotVerify BuildWindows Succeeded");
            }
            catch (Exception ex)
            {
                File.WriteAllText(log, "BuildResult=Failed\n" + ex + "\n");
                Debug.LogError(ex);
            }
        }

        public static void Run(string label, TestMode mode, string[] groupNames)
        {
            Directory.CreateDirectory(OutDir);
            SessionState.SetString("ShaderSlotVerifyTest.Label", label);
            SessionState.SetString("ShaderSlotVerifyTest.Xml", Path.Combine(OutDir, label + ".xml"));
            SessionState.SetString("ShaderSlotVerifyTest.Log", Path.Combine(OutDir, label + ".log"));
            File.WriteAllText(Path.Combine(OutDir, label + ".log"),
                "ShaderSlotVerifyTestRunner " + label + " " + DateTime.UtcNow.ToString("o") + "\n");
            EnsureCallbacks();
            var filter = new Filter { testMode = mode };
            if (groupNames != null && groupNames.Length > 0)
                filter.groupNames = groupNames;
            _api.Execute(new ExecutionSettings(filter));
        }

        [InitializeOnLoadMethod]
        static void EnsureCallbacks()
        {
            if (_api != null)
                return;
            _api = ScriptableObject.CreateInstance<TestRunnerApi>();
            _api.RegisterCallbacks(new Callbacks());
        }

        sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) =>
                Append($"RunStarted count={testsToRun.TestCaseCount}");

            public void RunFinished(ITestResultAdaptor result)
            {
                Append($"RunFinished result={result.ResultState} pass={result.PassCount} fail={result.FailCount} skip={result.SkipCount}");
                try
                {
                    var xml = SessionState.GetString("ShaderSlotVerifyTest.Xml", Path.Combine(OutDir, "last.xml"));
                    File.WriteAllText(xml,
                        $"<test-run result=\"{result.ResultState}\" total=\"{result.PassCount + result.FailCount + result.SkipCount}\" passed=\"{result.PassCount}\" failed=\"{result.FailCount}\" skipped=\"{result.SkipCount}\" />\n");
                    Debug.Log($"ShaderSlotVerifyTestRunner finished: {result.ResultState} P={result.PassCount} F={result.FailCount} S={result.SkipCount}");
                }
                catch (Exception ex)
                {
                    Debug.LogError(ex);
                }
            }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren)
                    Append($"{result.ResultState}: {result.Name} — {result.Message}");
            }

            static void Append(string line)
            {
                var path = SessionState.GetString("ShaderSlotVerifyTest.Log", Path.Combine(OutDir, "last.log"));
                File.AppendAllText(path, line + "\n");
            }
        }
    }
}
#endif
