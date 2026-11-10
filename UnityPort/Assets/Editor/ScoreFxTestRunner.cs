#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class ScoreFxTestRunner
    {
        const string OutDir = @"D:\final_project\docs\devlog\2026-11-10-score-fx-timing\tests";
        static TestRunnerApi _api;

        [MenuItem("CushionChallenge/Score FX/Run Focused EditMode Tests")]
        public static void RunFocusedEditMode() =>
            Run("EditMode-focused", TestMode.EditMode, new[]
            {
                "GameplayUiFxStoreTests",
                "ScoreGainSlotAudioTests"
            });

        [MenuItem("CushionChallenge/Score FX/Run Full EditMode Suite")]
        public static void RunFullEditMode() =>
            Run("EditMode-full", TestMode.EditMode, null);

        [MenuItem("CushionChallenge/Score FX/Run Full PlayMode Suite")]
        public static void RunFullPlayMode() =>
            Run("PlayMode-full", TestMode.PlayMode, null);

        [MenuItem("CushionChallenge/Score FX/Build Windows Player")]
        public static void BuildWindows()
        {
            Directory.CreateDirectory(OutDir);
            var log = Path.Combine(OutDir, "build.log");
            try
            {
                PortBuild.PerformBuild();
                File.WriteAllText(log, "BuildResult=Succeeded\n" + DateTime.UtcNow.ToString("o") + "\n");
                Debug.Log("ScoreFx BuildWindows Succeeded");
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
            SessionState.SetString("ScoreFxTest.Label", label);
            SessionState.SetString("ScoreFxTest.Xml", Path.Combine(OutDir, label + ".xml"));
            SessionState.SetString("ScoreFxTest.Log", Path.Combine(OutDir, label + ".log"));
            File.WriteAllText(Path.Combine(OutDir, label + ".log"),
                "ScoreFxTestRunner " + label + " " + DateTime.UtcNow.ToString("o") + "\n");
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
                    var xml = SessionState.GetString("ScoreFxTest.Xml", Path.Combine(OutDir, "last.xml"));
                    File.WriteAllText(xml,
                        $"<test-run result=\"{result.ResultState}\" total=\"{result.PassCount + result.FailCount + result.SkipCount}\" passed=\"{result.PassCount}\" failed=\"{result.FailCount}\" skipped=\"{result.SkipCount}\" />\n");
                    Debug.Log($"ScoreFxTestRunner finished: {result.ResultState} P={result.PassCount} F={result.FailCount} S={result.SkipCount}");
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
                var path = SessionState.GetString("ScoreFxTest.Log", Path.Combine(OutDir, "last.log"));
                File.AppendAllText(path, line + "\n");
            }
        }
    }
}
#endif
