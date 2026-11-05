using System;
using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Legacy uGUI builder — menu is drawn by <see cref="GameMakerMainMenu"/> (obj_menu Draw_64).</summary>
    public static class MainMenuUiBuilder
    {
        public const string MenuCanvasName = "MenuCanvas";

        public static bool HasMenuUi(Transform menuRoot) =>
            menuRoot != null && menuRoot.GetComponent<GameMakerMainMenu>() != null;

        public static void Build(Transform menuRoot, Action<GameModeKind> onModeSelected, Action onSettings)
        {
            if (menuRoot.GetComponent<GameMakerMainMenu>() == null)
                menuRoot.gameObject.AddComponent<GameMakerMainMenu>();
            _ = onModeSelected;
            _ = onSettings;
        }
    }
}
