using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>scr_ui_pixel_text + ui_text_fit_px (OnGUI).</summary>
    public static class GameMakerPixelTextGui
    {
        static GUIStyle _center;
        static GUIStyle _left;

        static GUIStyle CenterStyle(bool bold, int fontSize)
        {
            _center ??= new GUIStyle { alignment = TextAnchor.UpperLeft };
            _center.font = bold ? GameUiFonts.Bold : GameUiFonts.Body;
            _center.fontSize = fontSize;
            _center.normal.textColor = Color.white;
            return _center;
        }

        static GUIStyle LeftStyle(bool bold, int fontSize)
        {
            _left ??= new GUIStyle { alignment = TextAnchor.UpperLeft };
            _left.font = bold ? GameUiFonts.Bold : GameUiFonts.Body;
            _left.fontSize = fontSize;
            _left.normal.textColor = Color.white;
            return _left;
        }

        public static float TextWidth(string text, int baseFontSize = 11)
        {
            var style = LeftStyle(false, baseFontSize);
            return style.CalcSize(new GUIContent(text)).x;
        }

        public static void DrawFit(float x, float y, string text, float maxWidth, float scale, Color color, bool bold = false)
        {
            var width = Mathf.Max(1f, TextWidth(text));
            var fit = Mathf.Min(scale, Mathf.Max(1f, Mathf.Floor(maxWidth / width)));
            DrawScaled(x, y, text, fit, color, bold);
        }

        public static void DrawScaled(float x, float y, string text, float scale, Color color, bool bold = false,
            TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var fontSize = Mathf.RoundToInt(11f * scale);
            var style = anchor == TextAnchor.MiddleCenter ? CenterStyle(bold, fontSize) : LeftStyle(bold, fontSize);
            style.alignment = anchor;
            var prev = GUI.color;
            GUI.color = color;
            if (anchor == TextAnchor.MiddleCenter)
            {
                var size = style.CalcSize(new GUIContent(text));
                GUI.Label(new Rect(x - size.x * 0.5f, y - size.y * 0.5f, size.x, size.y), text, style);
            }
            else
                GUI.Label(new Rect(x, y, 1200f, 40f), text, style);
            GUI.color = prev;
        }

        public static void DrawMenuTextCentered(float x, float y, string text, int scale, Color color, bool bold = false) =>
            DrawScaled(x, y, text, scale, color, bold, TextAnchor.MiddleCenter);

        public static void DrawSolidRect(float left, float top, float right, float bottom, Color color)
        {
            var prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(left, top, right - left, bottom - top), Texture2D.whiteTexture);
            GUI.color = prev;
        }

        public static void DrawRoundRect(float left, float top, float right, float bottom, Color fill, bool outlineOnly)
        {
            if (!outlineOnly)
                DrawSolidRect(left, top, right, bottom, fill);
            DrawOutlineRect(left, top, right, bottom, fill);
        }

        public static void DrawOutlineRect(float left, float top, float right, float bottom, Color color)
        {
            var w = right - left;
            var h = bottom - top;
            const float t = 2f;
            DrawSolidRect(left, top, right, top + t, color);
            DrawSolidRect(left, bottom - t, right, bottom, color);
            DrawSolidRect(left, top, left + t, bottom, color);
            DrawSolidRect(right - t, top, right, bottom, color);
            if (w > 2f * t && h > 2f * t)
            {
                // corner rounding approximation (GMS draw_roundrect)
            }
        }

        public static void DrawLine(float x0, float y0, float x1, float y1, float width, Color color)
        {
            var dx = x1 - x0;
            var dy = y1 - y0;
            var len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f)
                return;
            var angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            var prev = GUI.color;
            GUI.color = color;
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, new Vector2(x0, y0));
            GUI.DrawTexture(new Rect(x0, y0 - width * 0.5f, len, width), Texture2D.whiteTexture);
            GUI.matrix = matrix;
            GUI.color = prev;
        }
    }
}
