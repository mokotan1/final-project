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
            var png = PortPhase1CaptureHelper.CaptureGameView(size);
            if (png != null)
                File.WriteAllBytes(Path.Combine(Application.dataPath, "..", OutDir, fileName), png);
        }
    }

    public static class PortPhase1CaptureHelper
    {
        public static byte[] CaptureGameView(Vector2Int size)
        {
            var cam = Camera.main;
            if (cam == null)
                return null;

            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var saved = new (Canvas canvas, RenderMode mode, Camera worldCamera)[canvases.Length];
            for (var i = 0; i < canvases.Length; i++)
            {
                saved[i] = (canvases[i], canvases[i].renderMode, canvases[i].worldCamera);
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = cam;
                canvases[i].planeDistance = 100f;
            }

            var rt = new RenderTexture(size.x, size.y, 24);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            var png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            for (var i = 0; i < saved.Length; i++)
            {
                saved[i].canvas.renderMode = saved[i].mode;
                saved[i].canvas.worldCamera = saved[i].worldCamera;
            }

            return png;
        }
    }
}
#endif
