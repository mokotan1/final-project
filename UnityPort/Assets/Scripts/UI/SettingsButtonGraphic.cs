using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // Stepped pixel borders, inset felt and brass keys for the settings overlay.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SettingsButtonGraphic : MaskableGraphic
    {
        public enum Kind { Tab, Option, Key, Action }
        public Kind Style { get; set; }
        bool _selected, _primary, _hover, _pressed;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void Paint(bool selected, bool primary, bool hover, bool pressed)
        {
            if ((_selected, _primary, _hover, _pressed) == (selected, primary, hover, pressed)) return;
            (_selected, _primary, _hover, _pressed) = (selected, primary, hover, pressed);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            float w = rect.width, h = rect.height;
            var ink = new Color32(4, 17, 20, 255);
            var gold = new Color32(232, 177, 76, 255);
            var bronze = new Color32(132, 82, 34, 255);
            var cream = new Color32(255, 232, 163, 255);
            var emerald = new Color32(24, 103, 83, 255);
            var rim = new Color32(58, 121, 102, 255);
            var deep = new Color32(10, 54, 51, 255);
            bool action = Style == Kind.Action;
            bool tab = Style == Kind.Tab;
            bool key = Style == Kind.Key;
            int cut = action ? 8 : key ? 6 : 4;
            int press = _pressed ? 3 : 0;

            void Tile(float x, float y, float width, float height, Color32 tint)
            {
                int n = vh.currentVertCount;
                float l = rect.xMin + x, t = rect.yMax - y;
                vh.AddVert(new Vector3(l, t), tint, Vector2.zero);
                vh.AddVert(new Vector3(l + width, t), tint, Vector2.zero);
                vh.AddVert(new Vector3(l + width, t - height), tint, Vector2.zero);
                vh.AddVert(new Vector3(l, t - height), tint, Vector2.zero);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n, n + 2, n + 3);
            }

            void Plate(int inset, int top, int depth, Color32 tint)
            {
                int c = Mathf.Max(2, cut - inset / 2);
                float length = w - inset * 2;
                float height = h - inset * 2 - depth;
                Tile(inset, top + inset + c, length, height - c * 2, tint);
                for (int i = 0; i < c; i += 2)
                {
                    float side = inset + c - i;
                    Tile(side, top + inset + i, w - side * 2, 2, tint);
                    Tile(side, top + inset + height - i - 2, w - side * 2, 2, tint);
                }
            }

            Plate(0, 0, 0, ink);
            Plate(1, 1, 2, _primary || _selected || action ? bronze : deep);
            Plate(1, press, 4, _hover ? cream : _selected || action ? gold : rim);
            Plate(3, press, 4, _primary ? (_hover ? cream : gold) :
                _pressed ? deep : _selected || _hover ? emerald : deep);
            if (action)
            {
                Tile(10, 4 + press, w - 20, 2, _primary ? cream : rim);
                Tile(10, h - 10 + press, w - 20, 2, _primary ? bronze : ink);
                foreach (float x in new[] { 18f, w - 18 })
                {
                    Tile(x - 3, h / 2 - 5 + press, 6, 6, _primary ? bronze : gold);
                    Tile(x - 1, h / 2 - 7 + press, 2, 10, _primary ? bronze : gold);
                }
            }
            else if (tab && _selected)
            {
                Tile(5, h - 9 + press, w - 10, 4, gold);
                Tile(w / 2 - 10, h - 9 + press, 20, 4, cream);
            }
            else if (key) Tile(8, 4 + press, w - 16, 2, _hover ? cream : rim);
            else if (_selected)
            {
                Tile(12, h / 2 - 5 + press, 6, 6, gold);
                Tile(14, h / 2 - 7 + press, 2, 10, cream);
            }
        }
    }
}
