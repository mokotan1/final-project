#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.Editor
{
    public static class PortUiSpriteReferenceValidator
    {
        static readonly string[] UiPrefabGlobRoots =
        {
            "Assets/Prefabs/UI",
            "Assets/Resources/UI"
        };

        [MenuItem("CushionChallenge/Validate UI Prefab Sprites")]
        public static void ValidateFromMenu()
        {
            var issues = CollectMissingSpriteReferences(out var scanned);
            if (issues.Count == 0)
            {
                Debug.Log($"UI sprite validation OK ({scanned} graphic(s) scanned).");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"UI sprite validation failed: {issues.Count} missing sprite reference(s):");
            foreach (var line in issues)
                sb.AppendLine("  " + line);
            Debug.LogError(sb.ToString());
        }

        [InitializeOnLoadMethod]
        static void RegisterHooks()
        {
            EditorSceneManager.sceneOpened += (_, _) => ValidateIfMainMenu();
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode)
                    ValidateIfMainMenu();
            };
        }

        static void ValidateIfMainMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("MainMenu.unity", System.StringComparison.OrdinalIgnoreCase))
                return;
            ValidateFromMenu();
        }

        public static List<string> CollectMissingSpriteReferences(out int scanned)
        {
            scanned = 0;
            var issues = new List<string>();
            var paths = new HashSet<string>();
            foreach (var root in UiPrefabGlobRoots)
            {
                if (!AssetDatabase.IsValidFolder(root))
                    continue;
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { root }))
                    paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            foreach (var path in paths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var image in root.GetComponentsInChildren<Image>(true))
                    {
                        scanned++;
                        if (image.sprite == null && image.enabled)
                            issues.Add($"{path} :: Image '{GetPath(root.transform, image.transform)}'");
                    }

                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        scanned++;
                        if (sr.sprite == null && sr.enabled)
                            issues.Add($"{path} :: SpriteRenderer '{GetPath(root.transform, sr.transform)}'");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return issues;
        }

        static string GetPath(Transform root, Transform node)
        {
            var stack = new Stack<string>();
            for (var t = node; t != null && t != root.parent; t = t.parent)
                stack.Push(t.name);
            return string.Join("/", stack);
        }
    }
}
#endif
