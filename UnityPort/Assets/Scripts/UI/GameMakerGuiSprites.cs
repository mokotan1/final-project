using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>GMS draw_sprite_ext / draw_sprite_part_ext / draw_sprite_stretched at GUI coordinates (y-down).</summary>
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

        /// <summary>Frame used for draw_sprite_part_* (subimg 0 on the full canvas texture).</summary>
        public static Sprite LoadPartCanvas(string resourcesPath)
        {
            if (!Cache.TryGetValue(resourcesPath, out var sprites))
            {
                sprites = Resources.LoadAll<Sprite>(resourcesPath);
                System.Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
                Cache[resourcesPath] = sprites;
            }

            if (sprites == null || sprites.Length == 0)
                return null;
            Sprite best = sprites[0];
            var bestArea = best.rect.width * best.rect.height;
            for (var i = 0; i < sprites.Length; i++)
            {
                var area = sprites[i].rect.width * sprites[i].rect.height;
                if (area > bestArea)
                {
                    best = sprites[i];
                    bestArea = area;
                }
            }

            return best;
        }

        public static void GetGmsOrigin(Sprite sprite, out float xOrigin, out float yOrigin)
        {
            var frameW = sprite.rect.width;
            var frameH = sprite.rect.height;
            var px = sprite.pivot.x;
            var py = sprite.pivot.y;

            // Legacy single-sprite imports kept TopLeft alignment but still expose center pivot at runtime.
            if (frameW > 0f && frameH > 0f
                && Mathf.Approximately(px, frameW * 0.5f)
                && Mathf.Approximately(py, frameH * 0.5f))
            {
                xOrigin = 0f;
                yOrigin = 0f;
                return;
            }

            xOrigin = px;
            yOrigin = frameH - py;
        }

        public static void ComputeDrawExtRect(Sprite sprite, float gmsX, float gmsY, float scaleX, float scaleY,
            out float left, out float top, out float width, out float height)
        {
            width = sprite.rect.width * scaleX;
            height = sprite.rect.height * scaleY;
            GetGmsOrigin(sprite, out var ox, out var oy);
            left = gmsX - ox * scaleX;
            top = gmsY - oy * scaleY;
        }

        public static void ComputeDrawPartRect(Rect partPixels, float gmsX, float gmsY, float scaleX, float scaleY,
            out float left, out float top, out float width, out float height)
        {
            left = gmsX;
            top = gmsY;
            width = partPixels.width * scaleX;
            height = partPixels.height * scaleY;
        }

        public static Rect ComputePartTextureRect(Sprite sprite, Rect partPixelsGms)
        {
            if (UsesAbsoluteTextureCanvas(sprite))
                return GmsPartToTextureRect(sprite.texture.height, partPixelsGms);
            var texRect = sprite.textureRect;
            return new Rect(
                texRect.x + partPixelsGms.x,
                texRect.y + texRect.height - partPixelsGms.y - partPixelsGms.height,
                partPixelsGms.width,
                partPixelsGms.height);
        }

        static bool UsesAbsoluteTextureCanvas(Sprite sprite)
        {
            var tex = sprite.texture;
            if (tex == null)
                return false;
            // Menu light layers are full 1280x720 canvases even when Unity keeps a tight mesh.
            // Dialogue sheets contain genuine frame cells; area heuristics misclassify their 1/6 cells.
            return tex.width == 1280 && tex.height == 720
                && sprite.name.StartsWith("spr_menu_", System.StringComparison.Ordinal);
        }

        public static Rect GmsPartToTextureRect(float textureHeight, Rect partPixelsGms) =>
            new Rect(
                partPixelsGms.x,
                textureHeight - partPixelsGms.y - partPixelsGms.height,
                partPixelsGms.width,
                partPixelsGms.height);

        public static void DrawExt(Sprite sprite, float gmsX, float gmsY, float scaleX, float scaleY, Color color)
        {
            if (sprite == null)
                return;
            ComputeDrawExtRect(sprite, gmsX, gmsY, scaleX, scaleY, out var left, out var top, out var w, out var h);
            DrawSubTexture(sprite.texture, sprite.textureRect, left, top, w, h, color);
        }

        public static void DrawPartExt(Sprite sprite, Rect partPixels, float gmsX, float gmsY, float scaleX, float scaleY,
            Color color)
        {
            if (sprite == null)
                return;
            ComputeDrawPartRect(partPixels, gmsX, gmsY, scaleX, scaleY, out var left, out var top, out var w, out var h);
            var sub = ComputePartTextureRect(sprite, partPixels);
            DrawSubTexture(sprite.texture, sub, left, top, w, h, color);
        }

        public static void DrawStretched(Sprite sprite, float left, float top, float right, float bottom, Color color)
        {
            if (sprite == null)
                return;
            var width = right - left;
            var height = bottom - top;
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
