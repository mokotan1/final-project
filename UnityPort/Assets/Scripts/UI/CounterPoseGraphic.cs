using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // Registered extracts of complete seated poses. Each row has five keys.
    // Keep the shoulder seam still and carry the grip with the wrist between cels.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CounterPoseGraphic : MaskableGraphic
    {
        Texture2D _sheet;
        int _row, _cel;
        Vector2 _pin, _offset;
        float _release;
        public override Texture mainTexture => _sheet;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            _sheet = Resources.Load<Texture2D>("GameArt/Menu/CounterPoses");
        }

        internal void SetPose(int row, int cel, Vector2 pin, Vector2 offset, float release = 0)
        {
            _row = row;
            _cel = cel;
            _pin = pin;
            _offset = offset;
            _release = release;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const int columns = 32, rows = 32;
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                float u = x / (float)columns, v = y / (float)rows;
                var p = new Vector2(200 + 384 * u, 264 + 320 * v);
                // Only the extended arm and fingers can move away from the binding.
                // The resting hand and the join with the neck stay pinned.
                float distance = Vector2.Distance(p, _pin);
                float weight = Mathf.InverseLerp(98, 30, distance);
                if (_row != 2)
                {
                    weight *= Mathf.InverseLerp(306, 334, p.y);
                    if (p.x < 380) weight *= Mathf.InverseLerp(436, 406, p.y);
                }
                if (_release > 0)
                {
                    // Roll the fingertips back around the edge, little finger
                    // first. Keep the outer knuckles pinned to the palm.
                    float finger = Mathf.InverseLerp(-28, 26, p.y - _pin.y);
                    float curl = Mathf.SmoothStep(0, 1, _release * 1.3f - .3f * (1 - finger));
                    p.x += Mathf.Clamp(_pin.x + 17 - p.x, 0, 56) * (.76f * curl);
                }
                p += _offset * weight;
                int i = vh.currentVertCount;
                var uv = new Vector2((_cel + u) / 5f, 1 - (_row + v) / 3f);
                vh.AddVert(new Vector3(p.x, -p.y), color, uv);
                if (x == 0 || y == 0) continue;
                int above = i - columns - 1;
                vh.AddTriangle(above - 1, above, i);
                vh.AddTriangle(above - 1, i, i - 1);
            }
        }
    }
}
