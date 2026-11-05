#if UNITY_EDITOR
using System.Reflection;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    /// <summary>Capture menu/game UI matching Game view layout (overlay or PlayModeView RT).</summary>
    public static class PortGameViewCapture
    {
        static readonly System.Type PlayModeViewType =
            typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.PlayModeView");

        public static byte[] Capture(Vector2Int size)
        {
            GameMakerMenuScreenSize.SetCaptureSize(size.x, size.y);
            try
            {
                RefreshMenuLayouts();
                var fromView = CaptureFromPlayModeView(size);
                if (fromView != null)
                    return fromView;
                return CaptureViaMainCamera(size);
            }
            finally
            {
                GameMakerMenuScreenSize.ClearCaptureSize();
            }
        }

        static void RefreshMenuLayouts()
        {
            foreach (var layout in Object.FindObjectsByType<GameMakerMenuGuiRootLayout>(FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                layout.Apply();
            foreach (var ext in Object.FindObjectsByType<GameMakerMenuExtImage>(FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                ext.ApplyLayout();
            Canvas.ForceUpdateCanvases();
        }

        static byte[] CaptureFromPlayModeView(Vector2Int size)
        {
            if (PlayModeViewType == null)
                return null;
            var gameView = GetMainPlayModeView() ?? OpenGameView();
            if (gameView == null)
                return null;

            var previousSize = GetTargetSize(gameView);
            SetTargetSize(gameView, new Vector2(size.x, size.y));
            try
            {
                RefreshMenuLayouts();
                for (var i = 0; i < 3; i++)
                {
                    EditorApplication.QueuePlayerLoopUpdate();
                    RepaintGameView(gameView);
                }

                var rt = GetViewRenderTexture(gameView);
                byte[] png = null;
                if (rt != null)
                    png = ReadRenderTexture(rt, size);
                if (png == null)
                    png = CaptureViaRenderView(gameView, size);
                return png;
            }
            finally
            {
                if (previousSize.HasValue)
                    SetTargetSize(gameView, previousSize.Value);
            }
        }

        static byte[] CaptureViaMainCamera(Vector2Int size)
        {
            var cam = Camera.main;
            if (cam == null)
                return null;

            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var saved = new (Canvas canvas, RenderMode mode, Camera worldCamera, float planeDistance)[canvases.Length];
            for (var i = 0; i < canvases.Length; i++)
            {
                saved[i] = (canvases[i], canvases[i].renderMode, canvases[i].worldCamera, canvases[i].planeDistance);
                canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[i].worldCamera = cam;
                canvases[i].planeDistance = 100f;
            }

            RefreshMenuLayouts();
            var rt = new RenderTexture(size.x, size.y, 24);
            var prevTarget = cam.targetTexture;
            var prevRect = cam.rect;
            var prevClear = cam.clearFlags;
            var prevBg = cam.backgroundColor;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var png = ReadRenderTexture(rt, size);
            cam.targetTexture = prevTarget;
            cam.rect = prevRect;
            cam.clearFlags = prevClear;
            cam.backgroundColor = prevBg;
            Object.DestroyImmediate(rt);

            for (var i = 0; i < saved.Length; i++)
            {
                saved[i].canvas.renderMode = saved[i].mode;
                saved[i].canvas.worldCamera = saved[i].worldCamera;
                saved[i].canvas.planeDistance = saved[i].planeDistance;
            }

            return png;
        }

        static EditorWindow OpenGameView()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            return GetMainPlayModeView();
        }

        static EditorWindow GetMainPlayModeView()
        {
            var method = PlayModeViewType?.GetMethod("GetMainPlayModeView",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            return method?.Invoke(null, null) as EditorWindow;
        }

        static Vector2? GetTargetSize(EditorWindow gameView)
        {
            var prop = PlayModeViewType.GetProperty("targetSize", BindingFlags.NonPublic | BindingFlags.Instance)
                       ?? PlayModeViewType.GetProperty("viewSize", BindingFlags.NonPublic | BindingFlags.Instance);
            return prop?.GetValue(gameView) as Vector2?;
        }

        static void SetTargetSize(EditorWindow gameView, Vector2 size)
        {
            var prop = PlayModeViewType.GetProperty("targetSize", BindingFlags.NonPublic | BindingFlags.Instance)
                       ?? PlayModeViewType.GetProperty("viewSize", BindingFlags.NonPublic | BindingFlags.Instance);
            prop?.SetValue(gameView, size);
            gameView.Repaint();
        }

        static void RepaintGameView(EditorWindow gameView)
        {
            gameView.Repaint();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        static RenderTexture GetViewRenderTexture(EditorWindow gameView)
        {
            var prop = PlayModeViewType.GetProperty("renderTexture", BindingFlags.NonPublic | BindingFlags.Instance);
            return prop?.GetValue(gameView) as RenderTexture;
        }

        static byte[] CaptureViaRenderView(EditorWindow gameView, Vector2Int size)
        {
            var method = PlayModeViewType.GetMethod("RenderView",
                BindingFlags.NonPublic | BindingFlags.Instance, null,
                new[] { typeof(bool), typeof(bool) }, null);
            method?.Invoke(gameView, new object[] { true, false });
            var rt = GetViewRenderTexture(gameView);
            return rt != null ? ReadRenderTexture(rt, size) : null;
        }

        static byte[] ReadRenderTexture(RenderTexture rt, Vector2Int size)
        {
            var readW = Mathf.Min(size.x, rt.width);
            var readH = Mathf.Min(size.y, rt.height);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(readW, readH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, readW, readH), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }
    }
}
#endif
