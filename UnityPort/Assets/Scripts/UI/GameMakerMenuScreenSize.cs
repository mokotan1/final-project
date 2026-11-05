using System.Reflection;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Screen size for menu layout (Game view in Editor, <see cref="Screen"/> in play mode).</summary>
    public static class GameMakerMenuScreenSize
    {
        static int? _captureWidth;
        static int? _captureHeight;

        public static void SetCaptureSize(int width, int height)
        {
            _captureWidth = width;
            _captureHeight = height;
        }

        public static void ClearCaptureSize()
        {
            _captureWidth = null;
            _captureHeight = null;
        }

        public static void Get(out int width, out int height)
        {
            if (_captureWidth.HasValue && _captureHeight.HasValue)
            {
                width = _captureWidth.Value;
                height = _captureHeight.Value;
                return;
            }

#if UNITY_EDITOR
            if (TryGetGameViewPixelSize(out width, out height))
                return;
#endif
            width = Screen.width;
            height = Screen.height;
        }

#if UNITY_EDITOR
        public static bool TryGetGameViewPixelSize(out int width, out int height)
        {
            width = 0;
            height = 0;
            var playModeViewType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.PlayModeView");
            if (playModeViewType == null)
                return false;
            var getMain = playModeViewType.GetMethod("GetMainPlayModeView",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var view = getMain?.Invoke(null, null);
            if (view == null)
                return false;
            var prop = playModeViewType.GetProperty("targetSize",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop?.GetValue(view) is not Vector2 size)
                return false;
            width = Mathf.Max(1, Mathf.RoundToInt(size.x));
            height = Mathf.Max(1, Mathf.RoundToInt(size.y));
            return true;
        }
#endif
    }
}
