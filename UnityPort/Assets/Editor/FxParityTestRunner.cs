#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class FxParityTestRunner
    {
        const string OutDir = @"D:\final_project\docs\devlog\2026-11-09-fx-parity\tests";
        static TestRunnerApi _api;

        [MenuItem("CushionChallenge/Run FX Parity EditMode Tests")]
        public static void RunEditMode() =>
            Run("EditMode-fx", TestMode.EditMode, new[]
            {
                "CueAimGuideParityTests",
                "CushionHitPresentationTests"
            });

        [MenuItem("CushionChallenge/Run FX Parity PlayMode Tests")]
        public static void RunPlayMode() =>
            Run("PlayMode-fx", TestMode.PlayMode, new[]
            {
                "CueAimGuideVisibilityTests"
            });

        public static void Run(string label, TestMode mode, string[] groupNames)
        {
            Directory.CreateDirectory(OutDir);
            SessionState.SetString("FxParityTest.Label", label);
            SessionState.SetString("FxParityTest.Xml", Path.Combine(OutDir, label + ".xml"));
            SessionState.SetString("FxParityTest.Log", Path.Combine(OutDir, label + ".log"));
            File.WriteAllText(Path.Combine(OutDir, label + ".log"),
                "FxParityTestRunner " + label + " " + DateTime.UtcNow.ToString("o") + "\n");
            EnsureCallbacks();
            var filter = new Filter
            {
                testMode = mode,
                groupNames = groupNames
            };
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
                    var xml = SessionState.GetString("FxParityTest.Xml", Path.Combine(OutDir, "last.xml"));
                    File.WriteAllText(xml,
                        $"<test-run result=\"{result.ResultState}\" total=\"{result.PassCount + result.FailCount + result.SkipCount}\" passed=\"{result.PassCount}\" failed=\"{result.FailCount}\" skipped=\"{result.SkipCount}\" />\n");
                    Debug.Log($"FxParityTestRunner finished: {result.ResultState} P={result.PassCount} F={result.FailCount} S={result.SkipCount}");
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
                var path = SessionState.GetString("FxParityTest.Log", Path.Combine(OutDir, "last.log"));
                File.AppendAllText(path, line + "\n");
            }
        }
    }
}
#endif
