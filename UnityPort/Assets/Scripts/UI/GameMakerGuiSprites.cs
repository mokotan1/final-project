using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>GMS draw_sprite_ext / draw_sprite_part_ext at GUI coordinates (y-down).</summary>
    public static class GameMakerGuiSprites
    {
        static readonly Dictionary<string, Sprite[]> Cache = new();

        public static Sprite LoadFrame(string resourcesPath, int frameIndex = 0)
        {
            if (!Cache.TryGetValue(resourcesPath, out var sprites))
            {
                sprites = Resources.LoadAll<Sprite>(resourcesPath);
                System.Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
                Cache[resourcesPath] = sprites;
            }

            if (sprites == null || sprites.Length == 0)
                return null;
            frameIndex = Mathf.Clamp(frameIndex, 0, sprites.Length - 1);
            return sprites[frameIndex];
        }

        public static void DrawExt(Sprite sprite, float gmsX, float gmsY, float scaleX, float scaleY, Color color)
        {
            if (sprite == null)
                return;
            var w = sprite.rect.width * scaleX;
            var h = sprite.rect.height * scaleY;
            var px = sprite.pivot.x / sprite.rect.width;
            var py = sprite.pivot.y / sprite.rect.height;
            var left = gmsX - w * px;
            var top = gmsY - h * (1f - py);
            DrawTextureRect(sprite, left, top, w, h, color);
        }

        public static void DrawPartExt(Sprite sprite, Rect partPixels, float gmsX, float gmsY, float scaleX, float scaleY,
            Color color)
        {
            if (sprite == null)
                return;
            var w = partPixels.width * scaleX;
            var h = partPixels.height * scaleY;
            var pxNorm = sprite.pivot.x / sprite.rect.width;
            var pyNorm = sprite.pivot.y / sprite.rect.height;
            var left = gmsX - w * pxNorm;
            var top = gmsY - h * (1f - pyNorm);
            var texRect = sprite.textureRect;
            var sub = new Rect(
                texRect.x + partPixels.x,
                texRect.y + texRect.height - partPixels.y - partPixels.height,
                partPixels.width,
                partPixels.height);
            DrawSubTexture(sprite.texture, sub, left, top, w, h, color);
        }

        static void DrawTextureRect(Sprite sprite, float left, float top, float width, float height, Color color)
        {
            DrawSubTexture(sprite.texture, sprite.textureRect, left, top, width, height, color);
        }

        static void DrawSubTexture(Texture2D texture, Rect pixelRect, float left, float top, float width, float height,
            Color color)
        {
            var uv = new Rect(
                pixelRect.x / texture.width,
                pixelRect.y / texture.height,
                pixelRect.width / texture.width,
                pixelRect.height / texture.height);
            var prev = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(new Rect(left, top, width, height), texture, uv);
            GUI.color = prev;
        }
    }
}
