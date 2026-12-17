using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.UI
{
    public enum GameMakerUiButtonState
    {
        Idle = 0,
        Hover = 1,
        Pressed = 2,
        Selected = 3,
        Disabled = 4
    }

    /// <summary>scr_ui_button.gml</summary>
    public static class GameMakerUiButton
    {
        public const float SmallW = 240f;
        public const float SmallH = 60f;
        public const float LargeW = 381f;
        public const float LargeH = 100f;
        public const float MediumW = 286f;
        public const float MediumH = 85f;

        public static bool Hit(float mx, float my, float x, float y, float w, float h) =>
            mx >= x && mx <= x + w && my >= y && my <= y + h;

        public static GameMakerUiButtonState Resolve(bool hover, bool pressed)
        {
            if (pressed) return GameMakerUiButtonState.Pressed;
            if (hover) return GameMakerUiButtonState.Hover;
            return GameMakerUiButtonState.Idle;
        }

        public static void Draw(string label, float x, float y, float bw, float bh, bool dark,
            GameMakerUiButtonState state)
        {
            var disabled = state == GameMakerUiButtonState.Disabled;
            var pressed = state == GameMakerUiButtonState.Pressed;
            var shift = pressed ? 3f : 0f;
            var bx = x + shift;
            var by = y + shift;
            var fill = dark ? new Color(5f / 255f, 62f / 255f, 52f / 255f) : new Color(216f / 255f, 158f / 255f, 65f / 255f);
            if (state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected)
                fill = dark ? new Color(18f / 255f, 102f / 255f, 82f / 255f) : new Color(1f, 190f / 255f, 82f / 255f);
            if (pressed)
                fill = dark ? new Color(8f / 255f, 86f / 255f, 68f / 255f) : new Color(151f / 255f, 100f / 255f, 39f / 255f);

            var oldAlpha = GUI.color;
            if (disabled)
                GUI.color = new Color(oldAlpha.r, oldAlpha.g, oldAlpha.b, oldAlpha.a * 0.45f);

            GameMakerPixelTextGui.DrawSolidRect(x + 5f, y + 7f, x + bw + 5f, y + bh + 7f, Color.black);
            var border = state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected
                ? new Color(1f, 222f / 255f, 117f / 255f)
                : new Color(211f / 255f, 169f / 255f, 78f / 255f);
            GameMakerPixelTextGui.DrawSolidRect(bx, by, bx + bw, by + bh, border);
            GameMakerPixelTextGui.DrawSolidRect(bx + 5f, by + 5f, bx + bw - 5f, by + bh - 5f, new Color(38f / 255f, 27f / 255f, 17f / 255f));
            GameMakerPixelTextGui.DrawSolidRect(bx + 9f, by + 9f, bx + bw - 9f, by + bh - 9f, fill);
            var innerBorder = state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected
                ? Color.white
                : new Color(211f / 255f, 169f / 255f, 78f / 255f);
            GameMakerPixelTextGui.DrawOutlineRect(bx + 13f, by + 13f, bx + bw - 13f, by + bh - 13f, innerBorder);

            if (label != "")
            {
                var labelScale = bh <= SmallH ? 2 : 3;
                if (bw <= 80f) labelScale = 1;
                var textColor = dark ? new Color(236f / 255f, 231f / 255f, 204f / 255f) : new Color(43f / 255f, 27f / 255f, 15f / 255f);
                GameMakerPixelTextGui.DrawMenuTextCentered(bx + bw * 0.5f, by + bh * 0.5f, label, labelScale, textColor);
            }

            GUI.color = oldAlpha;
        }
    }

    public sealed class GameMakerUiPressTracker
    {
        public int PressFrames { get; private set; }
        public string PressAction { get; private set; } = "";

        public bool PressStart(string action)
        {
            if (PressFrames > 0)
                return false;
            PressAction = action;
            PressFrames = 6;
            PortAudio.PlaySfx("snd_ui_click", 0.7f);
            return true;
        }

        public string PressTick()
        {
            if (PressFrames <= 0)
                return "";
            PressFrames--;
            if (PressFrames > 0)
                return "";
            var action = PressAction;
            PressAction = "";
            return action;
        }

        public void Cancel()
        {
            PressFrames = 0;
            PressAction = "";
        }

        public bool IsPressed(string action) => PressFrames > 0 && PressAction == action;
    }
}
