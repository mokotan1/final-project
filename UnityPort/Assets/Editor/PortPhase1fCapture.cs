#if UNITY_EDITOR
using System.IO;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class PortPhase1fCapture
    {
        const string OutDir = "CaptureDevlog/phase1f";

        [MenuItem("CushionChallenge/Capture Phase1f MainMenu Screenshots")]
        public static void CaptureFromEditor()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", OutDir));
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) })
            {
                CaptureMainMenuTitle(size, $"menu_title_{size.x}x{size.y}.png");
                CaptureMainMenuModeSelect(size, $"mode_select_{size.x}x{size.y}.png");
            }

            Debug.Log($"Phase1f captures written to {OutDir}/");
        }

        static void CaptureMainMenuTitle(Vector2Int gameViewSize, string fileName)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Object.FindFirstObjectByType<GameMakerMainMenu>()?.TestShowTitleView();
            WriteCapture(gameViewSize, fileName);
        }

        static void CaptureMainMenuModeSelect(Vector2Int gameViewSize, string fileName)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            Object.FindFirstObjectByType<GameMakerMainMenu>()?.TestShowModeSelectView();
            WriteCapture(gameViewSize, fileName);
        }

        static void WriteCapture(Vector2Int size, string fileName)
        {
            var path = Path.Combine(Application.dataPath, "..", OutDir, fileName);
            var png = PortGameViewCapture.Capture(size);
            if (png == null || png.Length == 0)
            {
                Debug.LogError($"Phase1f capture failed for {fileName} at {size.x}x{size.y}");
                return;
            }

            File.WriteAllBytes(path, png);
        }
    }

    public static class PortPhase1CaptureHelper
    {
        public static byte[] CaptureGameView(Vector2Int size) => PortGameViewCapture.Capture(size);
    }
}
#endif
