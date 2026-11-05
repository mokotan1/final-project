using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>obj_ui Create_0 layout constants (1280×720 GUI).</summary>
    public static class GameMakerUiLayout
    {
        public const int SlotCount = 6;
        public const float SlotSize = 64f;
        public const float SlotGap = 12f;
        public const float InventoryY = 626f;

        public static float PowerPanelLeft => 24f;
        public static float PowerPanelRight(float guiW) => Mathf.Clamp(guiW * 0.27f, 250f, 330f);
        public static float MainPanelLeft(float guiW) => PowerPanelRight(guiW) + 16f;
        public static float MainPanelRight(float guiW) => guiW - 18f;
        public static float MainPanelMid(float guiW) =>
            MainPanelLeft(guiW) + (MainPanelRight(guiW) - MainPanelLeft(guiW)) * 0.5f;

        public static float InventoryTotalWidth() =>
            SlotCount * SlotSize + (SlotCount - 1) * SlotGap;

        public static float InventoryStartX(float guiW) =>
            (guiW - InventoryTotalWidth()) * 0.5f;

        public static Rect InventorySlotRect(float guiW, int slotIndex) =>
            new Rect(InventoryStartX(guiW) + slotIndex * (SlotSize + SlotGap), InventoryY, SlotSize, SlotSize);

        public static Rect InventoryPagePrevRect(float guiW) =>
            new Rect(InventoryStartX(guiW) - 48f, InventoryY, 40f, SlotSize);

        public static Rect InventoryPageNextRect(float guiW) =>
            new Rect(InventoryStartX(guiW) + InventoryTotalWidth() + 8f, InventoryY, 40f, SlotSize);

        public static Rect RewardChoicePanel => new Rect(640f - 210f, 230f, 420f, 200f);

        public static Rect RewardChoiceButton(int choice1Based)
        {
            var cx = 640f - 180f + (choice1Based - 1) * 120f;
            return new Rect(cx, 280f, 100f, 110f);
        }

        public static float StoryShopY => InventoryY + 22f;

        public static float StoryShopStartX(float guiW) =>
            (guiW - (3f * SlotSize + 2f * SlotGap)) * 0.5f;

        public static Rect StoryShopSlotRect(float guiW, int index0) =>
            new Rect(StoryShopStartX(guiW) + index0 * (SlotSize + SlotGap), StoryShopY, SlotSize, SlotSize);

        public static Rect StoryShopStripRect(float guiW) =>
            new Rect(StoryShopStartX(guiW), StoryShopY, 3f * SlotSize + 2f * SlotGap, SlotSize);

        public static Rect PlaceModeHintPanel => new Rect(640f - 320f, 145f, 640f, 92f);

        public static Vector2 GuiMouse()
        {
            var scale = new Vector2(
                GameConstants.TargetWidth / (float)Screen.width,
                GameConstants.TargetHeight / (float)Screen.height);
            var p = UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Vector2.zero;
            return new Vector2(p.x * scale.x, (Screen.height - p.y) * scale.y);
        }

        public static bool HitRect(Rect r, Vector2 guiMouse) =>
            guiMouse.x >= r.x && guiMouse.x <= r.xMax && guiMouse.y >= r.y && guiMouse.y <= r.yMax;
    }
}
