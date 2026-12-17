using System;
using System.IO;
using CushionChallenge.Bootstrap;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class BartenderPreviewBuild
    {
        public static void Build()
        {
            var destination = Path.Combine(Application.dataPath, "..", "Builds", "BartenderPreview");
            Directory.CreateDirectory(destination);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = PortScenes.BuildOrder,
                locationPathName = Path.Combine(destination, "CushionChallenge.exe"),
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = new[] { "BARTENDER_CAPTURE" }
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Preview build failed");
        }
    }
}
