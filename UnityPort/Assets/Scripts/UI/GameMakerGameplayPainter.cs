using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Updates existing prefab children only; no GameObjects or sprites are created at runtime.</summary>
    public sealed class GameMakerGameplayPainter
    {
        readonly GameMakerGameplayCanvasView _view;
        GameMakerGameplayCanvasView.Layer _layer;
        readonly TextGenerator _measure = new();
        public GameMakerGameplayPainter(GameMakerGameplayCanvasView view) => _view = view;
        public void Layer(GameplayCanvasLayer id) => _layer = _view.layers[(int)id];

        public float TextWidth(string text, int baseFontSize = 11, bool bold = false)
            => PixelWidth(text, FontPixels(1f, baseFontSize), bold);

        // GMS font_add takes points; the Windows runner rasterizes at 96 DPI.
        public static int FontPixels(float scale, int basePoints = 11) =>
            Mathf.RoundToInt(Mathf.RoundToInt(basePoints * scale) * (4f / 3f));

        float PixelWidth(string text, int pixelSize, bool bold)
        {
            var settings = new TextGenerationSettings
            {
                font = bold ? GameUiFonts.Bold : GameUiFonts.Body,
                fontSize = pixelSize, scaleFactor = 1f, lineSpacing = 1f,
                horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow,
                generateOutOfBounds = true
            };
            return Mathf.Max(1f, _measure.GetPreferredWidth(text ?? "", settings));
        }

        public void DrawFit(float x, float y, string text, float maxWidth, float scale, Color color, bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var fit = Mathf.Min(scale, Mathf.Max(1f, Mathf.Floor(maxWidth / TextWidth(text, 11, bold))));
            DrawScaled(x, y, text, fit, color, bold, anchor, maxWidth);
        }

        public void DrawScaled(float x, float y, string text, float scale, Color color, bool bold = false,
            TextAnchor anchor = TextAnchor.UpperLeft, float maxWidth = 1200f, bool wrap = false, float height = 80f, int baseFontSize = 11)
        {
            if (_layer.textCount >= _layer.texts.Length) return;
            var target = _layer.texts[_layer.textCount++];
            target.text = text ?? "";
            target.font = bold ? GameUiFonts.Bold : GameUiFonts.Body;
            target.fontSize = FontPixels(scale, baseFontSize);
            target.color = color;
            target.alignment = anchor;
            target.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            target.verticalOverflow = VerticalWrapMode.Overflow;
            target.lineSpacing = wrap ? 27f / target.fontSize : 1f;
            var centered = anchor is TextAnchor.MiddleCenter or TextAnchor.UpperCenter;
            var width = centered ? Mathf.Min(1280f, PixelWidth(text, target.fontSize, bold) + 8f) : maxWidth;
            var left = centered ? x - width * 0.5f : anchor == TextAnchor.UpperRight ? x - maxWidth : x;
            var top = anchor == TextAnchor.MiddleCenter ? y - height * 0.5f : y;
            GameMakerMenuUiRect.Place(target.rectTransform, left, top, width, height);
        }

        public void DrawMenuTextCentered(float x, float y, string text, int scale, Color color, bool bold = false, int baseFontSize = 12) =>
            DrawScaled(x, y, text, scale, color, bold, TextAnchor.MiddleCenter, baseFontSize: baseFontSize);
        public void DrawTopCentered(float x, float y, string text, int scale, Color color, bool bold = false) =>
            DrawScaled(x, y, text, scale, color, bold, TextAnchor.UpperCenter);

        public void DrawSolidRect(float left, float top, float right, float bottom, Color color) => _layer.shapes.Rectangle(left, top, right - left, bottom - top, color);
        public void DrawRoundRect(float l, float t, float r, float b, Color color, bool outlineOnly)
        {
            if (!outlineOnly) DrawSolidRect(l, t, r, b, color);
            else DrawOutlineRect(l, t, r, b, color);
        }
        public void DrawOutlineRect(float l, float t, float r, float b, Color color)
        {
            DrawSolidRect(l, t, r, t + 2, color); DrawSolidRect(l, b - 2, r, b, color);
            DrawSolidRect(l, t, l + 2, b, color); DrawSolidRect(r - 2, t, r, b, color);
        }
        public void DrawLine(float x0, float y0, float x1, float y1, float width, Color color) => _layer.shapes.Line(x0, y0, x1, y1, width, color);

        public void DrawExt(Sprite sprite, float x, float y, float sx, float sy, Color color)
        {
            if (sprite == null) return;
            var w = sprite.rect.width * sx;
            var h = sprite.rect.height * sy;
            var l = x - sprite.pivot.x * sx;
            var t = y - (sprite.rect.height - sprite.pivot.y) * sy;
            DrawTexture(sprite, sprite.textureRect, l, t, w, h, color);
        }

        public void DrawPartExt(Sprite sprite, Rect part, float x, float y, float sx, float sy, Color color)
        {
            if (sprite == null) return;
            // Every dialogue sub-image occupies a different cell of the imported sprite sheet.
            var tex = sprite.textureRect;
            var crop = new Rect(tex.x + part.x, tex.yMax - part.y - part.height, part.width, part.height);
            DrawTexture(sprite, crop, x, y, part.width * sx, part.height * sy, color);
        }

        public void DrawStretched(Sprite sprite, Rect rect, Color color)
        {
            if (sprite != null) DrawTexture(sprite, sprite.textureRect, rect.x, rect.y, rect.width, rect.height, color);
        }

        void DrawTexture(Sprite sprite, Rect crop, float x, float y, float w, float h, Color color)
        {
            if (_layer.spriteCount >= _layer.sprites.Length) return;
            var image = _layer.sprites[_layer.spriteCount++];
            image.texture = sprite.texture;
            image.uvRect = new Rect(crop.x / sprite.texture.width, crop.y / sprite.texture.height, crop.width / sprite.texture.width, crop.height / sprite.texture.height);
            image.color = color;
            GameMakerMenuUiRect.Place(image.rectTransform, x, y, w, h);
        }

        public void Button(string label, Rect r, GameMakerUiButtonState state)
        {
            var disabled = state == GameMakerUiButtonState.Disabled;
            var shift = state == GameMakerUiButtonState.Pressed ? 3f : 0f;
            var alpha = disabled ? 0.45f : 1f;
            var brass = new Color(211f / 255f, 169f / 255f, 78f / 255f, alpha);
            var hover = state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected;
            DrawSolidRect(r.x + 5, r.y + 7, r.xMax + 5, r.yMax + 7, new Color(0, 0, 0, alpha));
            var x = r.x + shift; var y = r.y + shift;
            DrawSolidRect(x, y, x + r.width, y + r.height, hover ? new Color(1, 222f / 255f, 117f / 255f, alpha) : brass);
            DrawSolidRect(x + 5, y + 5, x + r.width - 5, y + r.height - 5, new Color(38f / 255f, 27f / 255f, 17f / 255f, alpha));
            var fill = hover ? new Color(18f / 255f, 102f / 255f, 82f / 255f, alpha) : state == GameMakerUiButtonState.Pressed ? new Color(8f / 255f, 86f / 255f, 68f / 255f, alpha) : new Color(5f / 255f, 62f / 255f, 52f / 255f, alpha);
            DrawSolidRect(x + 9, y + 9, x + r.width - 9, y + r.height - 9, fill);
            var inner = hover ? Color.white : brass; inner.a = alpha;
            DrawOutlineRect(x + 13, y + 13, x + r.width - 13, y + r.height - 13, inner);
            var labelScale = r.width <= 80 ? 1 : r.height <= GameMakerUiButton.SmallH ? 2 : 3;
            if (!string.IsNullOrEmpty(label)) DrawMenuTextCentered(x + r.width * 0.5f, y + r.height * 0.5f, label, labelScale, new Color(236f / 255f, 231f / 255f, 204f / 255f, alpha), true, 8);
        }
    }
}
