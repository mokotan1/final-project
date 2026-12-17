using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>GMS GUI coordinates (1280×720, y-down) on a top-left anchored uGUI root.</summary>
    public static class GameMakerMenuUiRect
    {
        public const float Width = GameConstants.TargetWidth;
        public const float Height = GameConstants.TargetHeight;

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, x, y, w, h);
            return rt;
        }

        // GMS font_add takes points; Unity Text takes pixels (Windows 96 DPI / 72 points).
        public static int MenuFontSize(int gmsScale) => 16 * gmsScale;
    }
}
