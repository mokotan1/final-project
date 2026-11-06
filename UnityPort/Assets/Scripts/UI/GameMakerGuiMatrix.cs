using CushionChallenge.Core;
using System;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Maps GMS GUI space (1280×720, y-down) onto the Unity screen with uniform scale and letterboxing.</summary>
    public static class GameMakerGuiMatrix
    {
        public const float GuiWidth = GameConstants.TargetWidth;
        public const float GuiHeight = GameConstants.TargetHeight;

        public static float Scale { get; private set; } = 1f;
        public static float OffsetX { get; private set; }
        public static float OffsetY { get; private set; }

        public readonly struct Scope : IDisposable
        {
            readonly Matrix4x4 _previous;

            public Scope(Matrix4x4 previous) => _previous = previous;

            public void Dispose() => GUI.matrix = _previous;
        }

        public static Scope Begin(out Rect guiViewport)
        {
            GameMakerMenuScreenSize.Get(out var sw, out var sh);
            ComputeLetterbox(sw, sh, out var scale, out var offsetX, out var offsetY);
            Scale = scale;
            OffsetX = offsetX;
            OffsetY = offsetY;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(OffsetX, OffsetY, 0f), Quaternion.identity,
                new Vector3(Scale, Scale, 1f));
            guiViewport = new Rect(0f, 0f, GuiWidth, GuiHeight);
            return new Scope(previous);
        }

        public static Vector2 ScreenToGui(Vector2 screenPosition)
        {
            // uGUI does not call Begin; derive the inverse from the current layout size on every input read.
            GameMakerMenuScreenSize.Get(out var sw, out var sh);
            ComputeLetterbox(sw, sh, out var scale, out var offsetX, out var offsetY);
            return new Vector2((screenPosition.x - offsetX) / scale, (sh - screenPosition.y - offsetY) / scale);
        }

        public static void ComputeLetterbox(int screenWidth, int screenHeight, out float scale, out float offsetX,
            out float offsetY)
        {
            scale = Mathf.Min(screenWidth / GuiWidth, screenHeight / GuiHeight);
            offsetX = (screenWidth - GuiWidth * scale) * 0.5f;
            offsetY = (screenHeight - GuiHeight * scale) * 0.5f;
        }
    }
}
