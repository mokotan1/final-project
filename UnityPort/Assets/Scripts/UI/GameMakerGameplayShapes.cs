using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Reusable uGUI geometry for the GMS HUD's rectangles and transient shot effects.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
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

        // draw_roundrect uses 10px radii, clamped separately to half the dimensions.
        // Keep each segment in the same quad buffer as rectangles and effects.
        public void RoundRectangle(float x, float y, float w, float h, Color color, bool outlineOnly)
        {
            if (w <= 0f || h <= 0f || color.a <= 0f) return;
            var rx = Mathf.Min(10f, w * 0.5f);
            var ry = Mathf.Min(10f, h * 0.5f);
            var center = new Vector2(x + w * 0.5f, y + h * 0.5f);
            const int cornerSegments = 6; // GMS default circle precision: 24.
            var first = RoundedPoint(x, y, w, h, rx, ry, 0, 0f);
            var previous = first;
            var previousInner = RoundedPoint(x + 1, y + 1, w - 2, h - 2,
                Mathf.Max(0, rx - 1), Mathf.Max(0, ry - 1), 0, 0f);
            for (var corner = 0; corner < 4; corner++)
            {
                for (var step = corner == 0 ? 1 : 0; step <= cornerSegments; step++)
                {
                    var fraction = step / (float)cornerSegments;
                    var point = RoundedPoint(x, y, w, h, rx, ry, corner, fraction);
                    var inner = RoundedPoint(x + 1, y + 1, w - 2, h - 2,
                        Mathf.Max(0, rx - 1), Mathf.Max(0, ry - 1), corner, fraction);
                    if (outlineOnly) Quad(previous, previousInner, inner, point, color);
                    else Quad(center, previous, point, center, color);
                    previous = point;
                    previousInner = inner;
                }
            }
            if (outlineOnly)
                Quad(previous, previousInner,
                    RoundedPoint(x + 1, y + 1, w - 2, h - 2, Mathf.Max(0, rx - 1), Mathf.Max(0, ry - 1), 0, 0), first, color);
            else Quad(center, previous, first, center, color);
        }

        static Vector2 RoundedPoint(float x, float y, float w, float h, float rx, float ry, int corner, float fraction)
        {
            var cx = corner < 2 ? x + w - rx : x + rx;
            var cy = corner is 1 or 2 ? y + h - ry : y + ry;
            var angle = (-90f + (corner + fraction) * 90f) * Mathf.Deg2Rad;
            return new Vector2(cx + Mathf.Cos(angle) * rx, cy + Mathf.Sin(angle) * ry);
        }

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

        // EditMode geometry assertions need the same mesh path as Canvas without reflection overload ambiguity.
        public void BakeMeshForTests(Mesh mesh)
        {
            using var helper = new UnityEngine.UI.VertexHelper();
            OnPopulateMesh(helper);
            helper.FillMesh(mesh);
        }
    }
}
