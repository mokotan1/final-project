#if UNITY_EDITOR
using System.IO;
using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    public static class PortPhase1Capture
    {
        const string OutDir = "CaptureDevlog/phase1";

        [MenuItem("CushionChallenge/Capture Phase1 GamePlay Screenshots")]
        public static void CaptureFromEditor()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", OutDir));
            Debug.Log("Use batch capture via -executeMethod CushionChallenge.Editor.PortPhase1Capture.BatchCapture");
        }

        public static void BatchCapture()
        {
            Directory.CreateDirectory(OutDir);
            CaptureMode(GameModeKind.StoryFiftyRound, "story");
            CaptureMode(GameModeKind.Endless, "endless");
            EditorApplication.Exit(0);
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
