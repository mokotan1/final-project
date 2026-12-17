using CushionChallenge.Bootstrap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CushionChallenge.Editor
{
    // Play from the same entry point as the player without replacing the scene being edited.
    static class EditorGameStart
    {
        const string MenuPath = "CushionChallenge/Play From Title";
        const string Preference = "CushionChallenge.PlayFromTitle.";

        [InitializeOnLoadMethod]
        static void Register()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += RestorePreference;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) RestorePreference();
            };
        }

        static void RestorePreference()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                Apply(EditorPrefs.GetBool(Preference + Application.dataPath, true));
        }

        [MenuItem(MenuPath, false, 1)]
        static void Toggle()
        {
            bool enabled = !EditorPrefs.GetBool(Preference + Application.dataPath, true);
            EditorPrefs.SetBool(Preference + Application.dataPath, enabled);
            Apply(enabled);
        }

        [MenuItem(MenuPath, true)]
        static bool ValidateToggle() => !EditorApplication.isPlayingOrWillChangePlaymode;

        static void Apply(bool fromTitle)
        {
            var boot = AssetDatabase.LoadAssetAtPath<SceneAsset>(PortScenes.BuildOrder[0]);
            if (fromTitle)
            {
                if (boot != null) EditorSceneManager.playModeStartScene = boot;
                else Debug.LogWarning("Boot scene unavailable. Play will use the current scene.");
            }
            else if (EditorSceneManager.playModeStartScene == boot)
                EditorSceneManager.playModeStartScene = null;
            Menu.SetChecked(MenuPath, fromTitle && boot != null);
        }
    }
}
