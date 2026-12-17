using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // Hand-drawn pieces, at two screen pixels per texel. The cuff and
    // forearm are pinned to the same elbow even when the arm points forward.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CounterArmGraphic : MaskableGraphic
    {
        internal enum Hand { Palm, Fingers, Waistcoat }
        int _drink, _curl;
        Texture2D _atlas;
        Vector2 _shoulder, _elbow, _wrist;
        Hand _hand;
        float _angle, _scale;
        public override Texture mainTexture => _atlas;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            _atlas = Resources.Load<Texture2D>("GameArt/Menu/CounterArm");
        }

        internal void Draw(Vector2 shoulder, Vector2 elbow, Vector2 wrist, Hand hand, float angle, float scale,
            int drink = 0, int curl = 0)
        {
            _drink = drink;
            _curl = curl;
            _shoulder = shoulder;
            _elbow = elbow;
            _wrist = wrist;
            _hand = hand;
            _angle = angle;
            _scale = scale;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_atlas == null) return;
            if (_hand == Hand.Waistcoat)
            {
                Piece(vh, new Rect(80, 76, 40, 32), new Vector2(302, 386), Vector2.right * 80, Vector2.up * 64);
                return;
            }
            if (_hand != Hand.Fingers)
            {
                // An open seam at the shoulder, full-width rolled cuff at the elbow.
                float width = 96 + Mathf.Clamp((_elbow.x - _shoulder.x - 38) * .5f, 0, 20);
                for (int y = 0; y < 72; y += 8)
                {
                    float t = Mathf.Clamp01((y - 8) / 48f);
                    float u = Mathf.Clamp01(y / 48f);
                    Vector2 a = Vector2.Lerp(_shoulder, _elbow, t);
                    Vector2 b = Vector2.Lerp(_shoulder, _elbow, u);
                    if (y == 0) a.y -= 16;
                    if (y >= 56)
                    {
                        a.y += (y - 56) * 2;
                        b.y += (y - 48) * 2;
                    }
                    Piece(vh, new Rect(0, y, 48, 8), a - Vector2.right * (width / 2), Vector2.right * width, b - a);
                }

                // Foreshorten the middle, keeping the elbow round in a frontal reach.
                Vector2 along = (_wrist - _elbow).normalized * 2;
                Vector2 across = new(-along.y, along.x);
                Vector2 top = _elbow - across * 16;
                Piece(vh, new Rect(0, 74, 13, 32), top - along * 13, along * 13, across * 32);
                Piece(vh, new Rect(13, 74, 55, 32), top, _wrist - _elbow, across * 32);
                Piece(vh, new Rect(68, 74, 10, 32), _wrist - across * 16, along * 4, across * 32);
            }

            // Pairs of rows in counter_arm.cjs share a wrist pin. Keep the
            // whole hand behind the drink until the fingertips reach its side.
            var rotation = Quaternion.Euler(0, 0, _angle);
            Vector2 right = rotation * Vector3.right * (2 * _scale);
            Vector2 down = new(-right.y, right.x);
            Vector2 origin = _wrist - right * 36 - down * 22;
            Rect part = new(_curl * 48, 128 + _drink * 88, 48, 44);
            if (_hand == Hand.Palm)
                Piece(vh, part, origin, right * 48, down * 44);
            if (_hand == Hand.Fingers || _curl == 0)
            {
                part.y += 44;
                Piece(vh, part, origin, right * 48, down * 44);
            }
        }

        void Piece(VertexHelper vh, Rect src, Vector2 p, Vector2 width, Vector2 height) =>
            Strip(vh, src, p, p + width, height, height);

        void Strip(VertexHelper vh, Rect src, Vector2 a, Vector2 b, Vector2 left, Vector2 right)
        {
            int index = vh.currentVertCount;
            Vertex(a, src.xMin, src.yMin);
            Vertex(b, src.xMax, src.yMin);
            Vertex(b + right, src.xMax, src.yMax);
            Vertex(a + left, src.xMin, src.yMax);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index, index + 2, index + 3);

            void Vertex(Vector2 point, float u, float v)
            {
                vh.AddVert(new Vector3(point.x, -point.y), color, new Vector2(u / _atlas.width, 1 - v / _atlas.height));
            }
        }
    }
}
