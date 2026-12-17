#if UNITY_EDITOR
using System.IO;
using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class PortPhase1Capture
    {
        const string OutDir = "CaptureDevlog/phase1";
        const string OutDirLayout = "CaptureDevlog/phase1d";

        [MenuItem("CushionChallenge/Capture Phase1 GamePlay Screenshots")]
        public static void CaptureFromEditor()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", OutDir));
            Debug.Log("Use batch capture via -executeMethod CushionChallenge.Editor.PortPhase1Capture.BatchCapture");
        }

        [MenuItem("CushionChallenge/Capture Phase1d Layout Screenshots")]
        public static void CaptureLayoutFromEditor()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", OutDirLayout));
            CaptureLayoutScreens("editor");
        }

        public static void BatchCapture()
        {
            Directory.CreateDirectory(OutDir);
            CaptureMode(GameModeKind.StoryFiftyRound, "story");
            CaptureMode(GameModeKind.Endless, "endless");
            EditorApplication.Exit(0);
        }

        public static void BatchCaptureLayout()
        {
            Directory.CreateDirectory(OutDirLayout);
            CaptureLayoutScreens("batch");
            EditorApplication.Exit(0);
        }

        static void CaptureLayoutScreens(string labelPrefix)
        {
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) })
            {
                CaptureMainMenuTitle(size, $"{labelPrefix}_menu_title_{size.x}x{size.y}.png");
                CaptureMainMenuModeSelect(size, $"{labelPrefix}_mode_select_{size.x}x{size.y}.png");
                CaptureStoryHud(size, $"{labelPrefix}_story_hud_{size.x}x{size.y}.png");
            }
        }

        static void CaptureMainMenuTitle(Vector2Int gameViewSize, string fileName)
        {
            EditorSceneManagerOpen(PortScenes.MainMenu);
            Object.FindFirstObjectByType<GameMakerMainMenu>()?.TestShowTitleView();
            var png = CaptureGameView(gameViewSize);
            if (png != null)
                File.WriteAllBytes(Path.Combine(OutDirLayout, fileName), png);
        }

        static void CaptureMainMenuModeSelect(Vector2Int gameViewSize, string fileName)
        {
            EditorSceneManagerOpen(PortScenes.MainMenu);
            Object.FindFirstObjectByType<GameMakerMainMenu>()?.TestShowModeSelectView();
            var png = CaptureGameView(gameViewSize);
            if (png != null)
                File.WriteAllBytes(Path.Combine(OutDirLayout, fileName), png);
        }

        static void CaptureStoryHud(Vector2Int gameViewSize, string fileName)
        {
            SessionRequest.PendingMode = GameModeKind.StoryFiftyRound;
            SessionRequest.StoryIntroMatch = true;
            EditorSceneManagerOpen(PortScenes.GamePlay);
            var png = CaptureGameView(gameViewSize);
            if (png != null)
                File.WriteAllBytes(Path.Combine(OutDirLayout, fileName), png);
        }

        static void EditorSceneManagerOpen(string sceneName)
        {
            var path = $"Assets/Scenes/{sceneName}.unity";
            if (File.Exists(Path.Combine(Application.dataPath, "Scenes", sceneName + ".unity")))
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path);
        }

        static byte[] CaptureGameView(Vector2Int size)
        {
            var cam = Camera.main;
            if (cam == null)
                return null;
            var rt = new RenderTexture(size.x, size.y, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            var png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            return png;
        }

        static void CaptureMode(GameModeKind mode, string label)
        {
            SessionRequest.PendingMode = mode;
            SessionRequest.StoryIntroMatch = mode == GameModeKind.StoryFiftyRound;
            SessionRequest.EndlessSpawnSeed = 4242;
            UnityEngine.SceneManagement.SceneManager.LoadScene(PortScenes.GamePlay);
            var cam = Camera.main;
            if (cam != null)
            {
                cam.targetTexture = new RenderTexture(1280, 720, 24);
                cam.Render();
                WriteCam(cam, $"{OutDir}/gameplay_{label}_1280x720.png");
                cam.targetTexture = null;
            }
        }

        static void WriteCam(Camera cam, string path)
        {
            var rt = cam.targetTexture as RenderTexture;
            if (rt == null)
                return;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
        }
    }
}
#endif
