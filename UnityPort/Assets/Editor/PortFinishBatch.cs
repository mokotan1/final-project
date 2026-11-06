using System;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class PortFinishBatch
    {
        public static void BuildAssets()
        {
            PortSettingsUiSetup.Build();
            PortGameplayUiSetup.BuildPrefab();
            var issues = PortUiSpriteReferenceValidator.CollectMissingSpriteReferences(out var scanned);
            if (issues.Count > 0) throw new InvalidOperationException(string.Join("\n", issues));
            Debug.Log("Phase 2 UI sprite validation OK: " + scanned);
        }
        public static void BuildPlayer()
        {
            BuildAssets();
            PortBuild.PerformBuild();
        }
    }
}
