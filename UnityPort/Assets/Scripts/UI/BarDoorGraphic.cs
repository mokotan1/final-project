using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // In the title artwork the right-hand opening runs from (1164,356) to
    // (1264,668). The glass, timber and handle share one hinge in that space.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BarDoorGraphic : MaskableGraphic
    {
        Texture _atlas;
        float _cos = 1, _sin, _distance, _reflection;
        public override Texture mainTexture => _atlas;

        public void Bind(Texture atlas)
        {
            _atlas = atlas;
            raycastTarget = false;
            SetAllDirty();
        }

        public void Push(float fraction, float approach, float step)
        {
            float angle = fraction * 88 * Mathf.Deg2Rad;
            _cos = Mathf.Cos(angle);
            _sin = Mathf.Sin(angle);
            _distance = 235 - 104 * step;
            _reflection = Mathf.Round(36 * approach + 110 * fraction);
            SetVerticesDirty();
        }

        // x is distance from the free edge, z is the offset toward the viewer.
        // Only the leaf rotates. The room is rendered once behind its clear pane.
        Vector2 Project(float x, float y, float z)
        {
            float radius = 100 - x;
            float scale = _distance / (_distance + radius * _sin - z * _cos);
            return new Vector2(1204 + (60 - radius * _cos - z * _sin) * scale,
                466 + (y - 110) * scale);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_atlas == null) return;
            float du = 1f / _atlas.width, dv = 1f / _atlas.height;

            // Strike recess and the return face of the timber on the hinge side.
            // Atlas coordinates use pixels from the top left.
            Quad(new(1164, 356), new(1168, 356), new(1168, 668), new(1164, 668),
                new Rect(202, 0, 14, 624), Color.white);
            Strip(100, 100, 0, 312, 0, -7, new Rect(202, 0, 14, 624), Color.white);
            var wood = Color.Lerp(Color.white, new Color(.82f, .75f, .71f), _sin);
            // Grid the face in both axes. A single tall quad per column makes
            // horizontal details zigzag when uGUI interpolates the UVs.
            for (int x = 0; x < 100; x += 4)
                Strip(x, x + 4, 0, 312, 0, 0, new Rect(2 * x, 0, 8, 624), wood);

            // The blue skyline moves across the glass as the viewing angle changes.
            for (int x = 16; x < 88; x += 4)
                Strip(x, x + 4, 12, 187, 0, 0,
                    new Rect(218 + _reflection + (x - 16) * 2, 0, 8, 350), Color.white);

            // A raised brass pull, with posts and a round grip which retains
            // its diameter as the face of the door turns edge-on.
            Post(117);
            Post(155);
            var top = Project(8.5f, 113, 11);
            var bottom = Project(8.5f, 159, 11);
            var half = Vector2.right * ((bottom.y - top.y) * 4 / 46);
            Quad(top - half, top + half, bottom + half, bottom - half, new Rect(220, 360, 16, 92), wood);

            void Post(float y)
            {
                var white = new Rect(218.5f, 353.5f, 0, 0);
                Strip(8.5f, 8.5f, y - 3, y + 4, 11, 0, white, new Color32(40, 20, 20, 255));
                Strip(8.5f, 8.5f, y - 2, y + 2, 11, 0, white, new Color32(180, 94, 32, 255));
                Strip(8.5f, 8.5f, y - 2, y - 1, 11, 0, white, new Color32(255, 204, 101, 255));
            }

            void Strip(float left, float right, float y1, float y2, float z1, float z2, Rect tex, Color32 tint)
            {
                int rows = Mathf.CeilToInt((y2 - y1) / 6);
                var a = Project(left, y1, z1);
                var b = Project(right, y1, z2);
                var c = Project(right, y2, z2);
                var d = Project(left, y2, z1);
                for (int row = 0; row <= rows; row++)
                {
                    float t = (float)row / rows;
                    float v = tex.y + tex.height * t;
                    Vertex(Vector2.LerpUnclamped(a, d, t), tex.xMin, v, tint);
                    Vertex(Vector2.LerpUnclamped(b, c, t), tex.xMax, v, tint);
                    if (row == 0) continue;
                    int first = vh.currentVertCount - 4;
                    vh.AddTriangle(first, first + 1, first + 3);
                    vh.AddTriangle(first, first + 3, first + 2);
                }
            }

            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Rect tex, Color32 tint)
            {
                int first = vh.currentVertCount;
                Vertex(a, tex.xMin, tex.yMin, tint);
                Vertex(b, tex.xMax, tex.yMin, tint);
                Vertex(c, tex.xMax, tex.yMax, tint);
                Vertex(d, tex.xMin, tex.yMax, tint);
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first, first + 2, first + 3);
            }

            void Vertex(Vector2 p, float u, float v, Color32 tint) =>
                vh.AddVert(new Vector3(p.x, -p.y), tint, new Vector2(u * du, 1 - v * dv));
        }
    }
}
