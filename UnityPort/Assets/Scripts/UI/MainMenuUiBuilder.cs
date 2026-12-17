using System;
using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.UI
{
    public static class MainMenuUiBuilder
    {
        public const string MenuCanvasName = "MenuCanvas";
        public const string PrefabResourcesPath = "UI/MainMenuCanvas";

        public static bool HasMenuUi(Transform menuRoot) =>
            menuRoot != null && menuRoot.Find(MenuCanvasName) != null
            && menuRoot.Find(MenuCanvasName).GetComponent<GameMakerMainMenuView>() != null;

        public static void Build(Transform menuRoot, Action<GameModeKind> onModeSelected, Action onSettings)
        {
            _ = onModeSelected;
            _ = onSettings;
            if (HasMenuUi(menuRoot))
                return;

            var prefab = Resources.Load<GameObject>(PrefabResourcesPath);
            if (prefab == null)
            {
                Debug.LogError($"Missing Resources/{PrefabResourcesPath}. Run CushionChallenge/Build MainMenu uGUI Prefab in the Editor.");
                return;
            }

            var instance = UnityEngine.Object.Instantiate(prefab, menuRoot, false);
            instance.name = MenuCanvasName;
            if (menuRoot.GetComponent<GameMakerMainMenu>() == null)
                menuRoot.gameObject.AddComponent<GameMakerMainMenu>();
        }
    }
}
