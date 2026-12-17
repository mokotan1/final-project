using System;
using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.Core
{
    public static class PortDisplay
    {
        const string WidthKey = "display.width";
        const string HeightKey = "display.height";
        const string ModeKey = "display.mode";
        const string VSyncKey = "display.vsync";
        static readonly int[] PresetWidths = { 640, 800, 960, 1024, 1152, 1280, 1360, 1440, 1600, 1760, 1920, 2240, 2560, 3200, 3840, 5120 };

        // Screen.SetResolution is deferred until the end of the frame. Let the
        // caller read back the accepted choice immediately, then follow Alt+Enter.
        static int _requestedFrame = -1;
        static bool ReadPreferences => Application.isEditor || Time.frameCount == _requestedFrame;
        public static FullScreenMode Mode => ReadPreferences ? SavedMode : Normalize(Screen.fullScreenMode);
        public static Vector2Int Size => ReadPreferences ? Closest(SavedSize, Resolutions(Mode)) : CurrentSize;
        public static bool VSync => Application.isEditor ? SavedVSync : QualitySettings.vSyncCount > 0;

        static Vector2Int CurrentSize => new(Screen.width, Screen.height);
        static FullScreenMode SavedMode => Normalize((FullScreenMode)PlayerPrefs.GetInt(ModeKey, (int)Screen.fullScreenMode));
        static bool SavedVSync => PlayerPrefs.GetInt(VSyncKey, QualitySettings.vSyncCount) > 0;
        static Vector2Int SavedSize => new(
            PlayerPrefs.GetInt(WidthKey, Application.isEditor ? GameConstants.TargetWidth : Screen.width),
            PlayerPrefs.GetInt(HeightKey, Application.isEditor ? GameConstants.TargetHeight : Screen.height));

        static FullScreenMode Normalize(FullScreenMode mode) =>
            mode == FullScreenMode.Windowed || mode == FullScreenMode.ExclusiveFullScreen
                ? mode : FullScreenMode.FullScreenWindow;

        public static List<Vector2Int> Resolutions(FullScreenMode mode)
        {
            var desktop = Screen.currentResolution;
            int width = desktop.width, height = desktop.height;
#if !UNITY_EDITOR
            var display = Screen.mainWindowDisplayInfo;
            if (display.width > 0 && display.height > 0)
            {
                width = display.width;
                height = display.height;
            }
#endif
            if (width <= 0 || height <= 0)
            {
                width = GameConstants.TargetWidth;
                height = GameConstants.TargetHeight;
            }

            var sizes = new List<Vector2Int>();
            if (mode == FullScreenMode.ExclusiveFullScreen)
            {
                // Exclusive output must use a hardware mode. Collapse refresh rates.
                foreach (var resolution in Screen.resolutions)
                {
                    var size = new Vector2Int(resolution.width, resolution.height);
                    if (size.x > 0 && size.y > 0 && !sizes.Contains(size)) sizes.Add(size);
                }
                sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
                if (sizes.Count > 0) return sizes;
            }

            if (mode == FullScreenMode.Windowed)
            {
                // Leave room for the window frame and title bar inside the work area.
#if !UNITY_EDITOR
                if (display.workArea.width > 0 && display.workArea.height > 0)
                {
                    width = display.workArea.width;
                    height = display.workArea.height;
                }
#endif
                width = Mathf.Max(1, width - 24);
                height = Mathf.Max(1, height - 56);
            }

            // In borderless mode the desktop stays native. The preset sets the
            // game's rendering size. Keep the native option on non-16:9 displays.
            foreach (int w in PresetWidths)
            {
                int h = w * 9 / 16;
                if (w <= width && h <= height) sizes.Add(new Vector2Int(w, h));
            }
            var native = new Vector2Int(width, height);
            if (sizes.Count == 0 || (mode == FullScreenMode.FullScreenWindow && !sizes.Contains(native)))
                sizes.Add(native);
            return sizes;
        }

        public static Vector2Int Closest(Vector2Int requested, List<Vector2Int> choices)
        {
            var match = choices[0];
            float least = float.PositiveInfinity;
            foreach (var choice in choices)
            {
                float distance = ((Vector2)choice - (Vector2)requested).sqrMagnitude;
                if (distance < least) { match = choice; least = distance; }
            }
            return match;
        }

        public static void Apply(Vector2Int size, FullScreenMode mode, bool vsync)
        {
            mode = Normalize(mode);
            size = Closest(size, Resolutions(mode));
            PlayerPrefs.SetInt(WidthKey, size.x);
            PlayerPrefs.SetInt(HeightKey, size.y);
            PlayerPrefs.SetInt(ModeKey, (int)mode);
            PlayerPrefs.SetInt(VSyncKey, vsync ? 1 : 0);
            PlayerPrefs.Save();
            SetDisplay(size, mode, vsync);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Restore()
        {
            _requestedFrame = -1;
            if (!PlayerPrefs.HasKey(ModeKey) || Application.isBatchMode) return;
            // Explicit launch flags and screenshot fixtures own their display.
            foreach (var arg in Environment.GetCommandLineArgs())
                if (arg.StartsWith("-screen-", StringComparison.OrdinalIgnoreCase) ||
                    arg == "-window-mode" || arg == "-popupwindow" || arg == "-bartenderPreview" ||
                    arg == "-firstLaunchCapture" || arg == "-uiParityCapture" || arg == "-portFinishCapture")
                    return;

            var mode = SavedMode;
            SetDisplay(Closest(SavedSize, Resolutions(mode)), mode, SavedVSync);
        }

        static void SetDisplay(Vector2Int size, FullScreenMode mode, bool vsync)
        {
            if (!Application.isPlaying) return;
            QualitySettings.vSyncCount = vsync ? 1 : 0;
#if !UNITY_EDITOR
            if (Application.isBatchMode || (CurrentSize == size && Screen.fullScreenMode == mode)) return;
            _requestedFrame = Time.frameCount;
            Screen.SetResolution(size.x, size.y, mode);
#endif
        }
    }
}
