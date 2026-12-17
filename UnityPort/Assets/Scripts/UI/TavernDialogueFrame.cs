using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>Stepped brass rail and felt inlay, drawn in the dialogue canvas's 1280×720 units.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TavernDialogueFrame : MaskableGraphic
    {
        [SerializeField] bool _compact;

        public bool Compact
        {
            get => _compact;
            set
            {
                if (_compact == value) return;
                _compact = value;
                SetVerticesDirty();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            var w = rect.width;
            var h = rect.height;
            if (w < 40 || h < 40) return;

            var ink = new Color32(5, 16, 18, 255);
            var bronze = new Color32(118, 74, 33, 255);
            var brass = new Color32(212, 159, 73, 255);
            var glint = new Color32(255, 218, 127, 255);
            var felt = new Color32(8, 44, 43, 255);
            var seam = new Color32(42, 91, 78, 255);

            // Use top-left coordinates regardless of the parent canvas pivot.
            void Box(float x, float y, float width, float height, Color32 fill)
            {
                var left = rect.xMin + x;
                var top = rect.yMax - y;
                var tint = (Color32)((Color)fill * color);
                int i = vh.currentVertCount;
                vh.AddVert(new Vector3(left, top), tint, Vector4.zero);
                vh.AddVert(new Vector3(left + width, top), tint, Vector4.zero);
                vh.AddVert(new Vector3(left + width, top - height), tint, Vector4.zero);
                vh.AddVert(new Vector3(left, top - height), tint, Vector4.zero);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i, i + 2, i + 3);
            }

            void Plate(float inset, float depth, Color32 fill)
            {
                var bottom = h - inset - depth;
                Box(inset, inset + 8, w - 2 * inset, bottom - inset - 16, fill);
                for (int step = 0; step < 2; step++)
                {
                    var edge = inset + 8 - 4 * step;
                    Box(edge, inset + 4 * step, w - 2 * edge, 4, fill);
                    Box(edge, bottom - 4 * (step + 1), w - 2 * edge, 4, fill);
                }
            }

            // Brass diamond sights echo the marks on the cushion rails.
            void Sight(float x, float y)
            {
                Box(x - 2, y - 6, 4, 12, bronze);
                Box(x - 4, y - 4, 8, 8, brass);
                Box(x - 6, y - 2, 12, 4, brass);
                Box(x - 2, y - 4, 4, 4, glint);
                Box(x - 2, y, 4, 2, bronze);
            }

            Plate(0, 0, ink);
            Plate(2, 4, bronze);
            Plate(2, 6, brass);
            Plate(5, 4, ink);
            Plate(8, 4, felt);
            Box(14, 2, w - 28, 1, glint);
            Box(16, 8, w - 32, 2, seam);
            Box(16, h - 14, w - 32, 2, new Color32(4, 30, 31, 255));

            if (_compact && w >= 200)
            {
                // The portrait occupies the first 176 units. Keep the rail behind it.
                var shadow = new Color32(6, 29, 32, 255);
                Box(8, 16, 168, h - 36, shadow);
                Box(16, 10, 160, 6, shadow);
                Box(16, h - 20, 160, 6, shadow);
                Box(173, 10, 5, h - 24, ink);
                Box(175, 10, 2, h - 24, bronze);
                Sight(176, 20);
                Sight(176, h - 24);
            }
            else if (!_compact && h >= 176 && w >= 100)
            {
                const int ruleY = 143;
                Box(16, ruleY + 1, w - 32, h - ruleY - 15, new Color32(6, 35, 36, 255));
                Box(38, ruleY - 1, w - 76, 2, seam);
                Box(38, ruleY + 1, w - 76, 1, ink);
                Sight(38, ruleY);
                Sight(w - 38, ruleY);
            }
        }
    }
}
