using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Reusable uGUI geometry for the GMS HUD's rectangles and transient shot effects.</summary>
    public sealed class GameMakerGameplayShapes : UnityEngine.UI.MaskableGraphic
    {
        [SerializeField] List<Vector2> _positions = new(2048);
        [SerializeField] List<Color32> _colors = new(2048);

        public void ClearGeometry() { _positions.Clear(); _colors.Clear(); }
        public void CommitGeometry() => SetVerticesDirty();

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            if (color.a <= 0f) return;
            Add(a, color); Add(b, color); Add(c, color); Add(d, color);
        }

        void Add(Vector2 p, Color color)
        {
            _positions.Add(new Vector2(p.x, -p.y));
            _colors.Add(color);
        }

        public void Rectangle(float x, float y, float w, float h, Color color) =>
            Quad(new Vector2(x, y), new Vector2(x, y + h), new Vector2(x + w, y + h), new Vector2(x + w, y), color);

        public void Line(float x0, float y0, float x1, float y1, float width, Color color)
        {
            var a = new Vector2(x0, y0);
            var b = new Vector2(x1, y1);
            var delta = b - a;
            if (delta.sqrMagnitude < 0.000001f) return;
            var n = new Vector2(-delta.y, delta.x).normalized * width * 0.5f;
            Quad(a - n, a + n, b + n, b - n, color);
        }

        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();
            for (var i = 0; i < _positions.Count; i++) vh.AddVert(_positions[i], _colors[i], Vector2.zero);
            for (var i = 0; i + 3 < _positions.Count; i += 4)
            {
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i, i + 2, i + 3);
            }
        }
    }
}
