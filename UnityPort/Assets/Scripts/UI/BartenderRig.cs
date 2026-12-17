using CushionChallenge.Story;
using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // Bind coordinates are measured in one 342 x 768 cell, origin at its top left.
    // Skin the original cel directly so no new texture, atlas import or runtime readback is needed.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BartenderRig : MaskableGraphic
    {
        const float CellWidth = 342, CellHeight = 768;
        const int FramesPerSecond = 12;
        static readonly int[] Columns = { 48, 80, 94, 106, 116, 126, 136, 144, 151, 160, 165, 173, 183, 193, 202, 209, 220, 228, 240, 254, 270, 296 };
        static readonly int[] Rows = { 0, 48, 80, 94, 102, 111, 119, 124, 145, 154, 161, 171, 185, 198, 210, 222, 232, 244, 254, 265, 282, 291, 300, 310, 322, 340, 366 };

        // Angles are clockwise in the cel. Positive arm values lift that hand.
        readonly struct Key
        {
            public readonly int Tick;
            public readonly float Lean, Tilt, Drop, Tail, Left, Right, Gaze;

            public Key(int tick, float lean, float tilt, float drop, float tail, float left, float right, float gaze)
            {
                Tick = tick;
                Lean = lean;
                Tilt = tilt;
                Drop = drop;
                Tail = tail;
                Left = left;
                Right = right;
                Gaze = gaze;
            }

            public static Key Between(Key a, Key b, int tick)
            {
                float f = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.Tick, b.Tick, tick));
                return new Key(tick, Mathf.Lerp(a.Lean, b.Lean, f), Mathf.Lerp(a.Tilt, b.Tilt, f),
                    Mathf.Lerp(a.Drop, b.Drop, f), Mathf.Lerp(a.Tail, b.Tail, f), Mathf.Lerp(a.Left, b.Left, f),
                    Mathf.Lerp(a.Right, b.Right, f), Mathf.Lerp(a.Gaze, b.Gaze, f));
            }
        }

        sealed class Pose
        {
            public readonly Vector2 Waist, Neck, HairTie;
            public readonly float ArmWeight, WristWeight, BreathRate;
            readonly Key[] _keys;

            public Pose(Vector2 waist, Vector2 neck, Vector2 hairTie, float arm, float wrist, float rate, params Key[] keys)
            {
                Waist = waist;
                Neck = neck;
                HairTie = hairTie;
                ArmWeight = arm;
                WristWeight = wrist;
                BreathRate = rate;
                _keys = keys;
            }

            public Key At(int tick)
            {
                for (int i = 1; i < _keys.Length; ++i)
                    if (tick <= _keys[i].Tick) return Key.Between(_keys[i - 1], _keys[i], tick);
                return _keys[_keys.Length - 1];
            }
        }

        // Each clip settles into its own held pose. Author the overlapping ponytail
        // motion separately so it can keep swinging after a change of direction.
        static readonly Pose[] Poses =
        {
            // Listen: turn towards the guest and cock the head.
            new(new(162, 321), new(159, 155), new(217, 55), .80f, .70f, 1.75f,
                new Key(0, 0, 1, 0, 0, 0, 0, 0),
                new Key(4, -2, -5, 3, 4, -2, 2, -2),
                new Key(8, -1, -3, 1, -3, -1, 1, -2),
                new Key(14, -1, -4, 2, 1, -2, 1, -1)),
            // Explain: nod, making a small beat with the near hand.
            new(new(161, 323), new(159, 156), new(217, 56), .90f, .85f, 2.3f,
                new Key(0, 0, 0, 0, 0, 0, 0, 0),
                new Key(3, 1, 2, 6, -2, 4, -1, -1),
                new Key(6, 0, -1, -1, 2, 1, 0, 0),
                new Key(11, 0, 0, 0, 0, 1, -1, 0)),
            // Celebrate: a two-beat fist pump.
            new(new(160, 320), new(160, 154), new(218, 55), 1, 1, 3.15f,
                new Key(0, 0, 0, 2, 0, -1, -1, 0),
                new Key(3, 2, 2, -4, -5, 7, 5, 1),
                new Key(6, 1, -1, 2, 5, 1, 1, 0),
                new Key(9, 2, 1, -3, -4, 5, 6, 0),
                new Key(15, 1, 1, 0, 1, 3, 3, 0)),
            // Miss: drop the shoulders and look aside.
            new(new(164, 322), new(158, 158), new(216, 57), .92f, .75f, 1.6f,
                new Key(0, 0, 1, 0, 0, 0, 0, 0),
                new Key(3, -1, -2, 1, 3, 1, 0, 2),
                new Key(8, 2, 5, 11, -4, -5, -4, 2),
                new Key(13, 2, 3, 8, 2, -4, -3, 1),
                new Key(20, 2, 4, 9, -1, -4, -4, 1)),
            // Surprise: recoil immediately, then lean back in.
            new(new(158, 324), new(161, 154), new(218, 54), 1, .95f, 3.55f,
                new Key(0, 0, -1, 0, 0, 0, 0, 0),
                new Key(2, -3, -3, -4, 5, 5, 7, -2),
                new Key(5, 1, 1, 3, -5, 2, 2, 1),
                new Key(9, -2, -2, -2, 3, 3, 5, -1),
                new Key(14, -2, -1, -1, 0, 2, 4, -1)),
            // Warm smile: generous side tilt and a slower, one-handed gesture.
            new(new(163, 321), new(158, 155), new(217, 56), .96f, 1, 2.05f,
                new Key(0, 0, 1, 0, 0, 0, 0, 0),
                new Key(4, -1, 5, 3, -4, -2, 5, -1),
                new Key(9, -2, 3, 0, 3, 0, 3, 0),
                new Key(16, -2, 5, 1, 1, -1, 3, 0))
        };

        [SerializeField] Texture2D _atlas;
        string _id, _line;
        bool _talking;
        int _tick = -1;
        float _age, _clock, _gaze;
        Matrix4x4 _chest, _head, _hair;
        Arm _leftArm, _rightArm;
        readonly Vector2[] _skin = new Vector2[Columns.Length * Rows.Length];
        public override Texture mainTexture => _atlas != null ? _atlas : Texture2D.whiteTexture;
        public int PoseIndex { get; private set; }
        public int MouthFrame { get; private set; }
        public bool IsBlinking { get; private set; }

        public static BartenderRig Create(Transform parent, float x, float y, float scale)
        {
            var rect = GameMakerMenuUiRect.Box(parent, "Bartender", x, y, CellWidth, 366);
            rect.localScale = new Vector3(scale, scale, 1);
            var rig = rect.gameObject.AddComponent<BartenderRig>();
            rig.raycastTarget = false;
            rig._atlas = Resources.Load<Texture2D>("GameArt/Opening/spr_assistant_dialogue");
            return rig;
        }

        public void SetLine(string id, string line, bool bartenderSpeaking)
        {
            if (_id == id && _line == line && _talking == bartenderSpeaking) return;
            _id = id;
            _line = line;
            _talking = bartenderSpeaking;
            PoseIndex = !bartenderSpeaking ? 0 : id switch
            {
                "RESULT-WIN" => 3,  // The guest won.
                "RESULT-LOSE" => 2,
                "RESULT-DRAW" or "OPN-03" or "OPN-TALK-02" => 5,
                "OPN-TALK-04" => 3,
                "OPN-TALK-06" => 5,
                _ => StoryVersusPortraitFrame.Resolve(id)
            };
            _age = 0;
            _tick = -1;
            Sample();
        }

        protected override void Awake()
        {
            base.Awake();
            material = Resources.Load<Material>("GameArt/BartenderPalette");
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _tick = -1;
            if (_line != null) Sample();
        }

        protected override void OnDisable()
        {
            _age = 0;
            base.OnDisable();
        }

        void Update()
        {
            if (_line == null || Time.deltaTime <= 0) return;
            _age += Time.deltaTime;
            _clock += Time.deltaTime;
            Sample();
        }

        // Timed text beats, not audio lip sync. Hold the mouth shut at spaces and punctuation.
        internal static int MouthAt(string line, int expression, int tick)
        {
            int i = tick * 2 / 3;
            int rest = expression == 3 ? 3 : 0;
            if (expression == 0 || string.IsNullOrEmpty(line) || i >= line.Length
                || char.IsWhiteSpace(line[i]) || char.IsPunctuation(line[i])) return rest;
            if (tick % 3 == 2) return rest;
            return tick % 3 == 0 ? expression : (expression == 1 ? 5 : 1);
        }

        static Matrix4x4 Joint(Vector2 pivot, float angle, float offsetY = 0)
        {
            var rotation = Quaternion.Euler(0, 0, angle);
            return Matrix4x4.TRS((Vector3)pivot - rotation * (Vector3)pivot + Vector3.up * offsetY,
                rotation, Vector3.one);
        }

        // Both elbows follow the shoulder. The hands have a second bend at the
        // wrists, with the original palms still overlapping the vest.
        readonly struct Arm
        {
            readonly Matrix4x4 _upper, _forearm, _hand;

            public Arm(Matrix4x4 chest, bool left, float lift)
            {
                float angle = left ? lift : -lift;
                _upper = chest * Joint(left ? new Vector2(107, 185) : new Vector2(218, 185), angle * .22f, -lift * .30f);
                _forearm = _upper * Joint(left ? new Vector2(89, 288) : new Vector2(236, 288), -angle);
                _hand = _forearm * Joint(left ? new Vector2(115, 251) : new Vector2(207, 251), -angle * .55f);
            }

            public Vector2 Apply(Vector3 p, float wristWeight)
            {
                float inner = Mathf.Abs(p.x - 161);
                float forearm = Mathf.InverseLerp(216, 240, p.y)
                    + Mathf.InverseLerp(61, 31, inner) * Mathf.InverseLerp(194, 219, p.y);
                float hand = Mathf.InverseLerp(266, 231, p.y) * Mathf.InverseLerp(62, 33, inner) * wristWeight;
                Vector2 lower = Vector2.Lerp(_forearm.MultiplyPoint3x4(p), _hand.MultiplyPoint3x4(p), hand);
                return Vector2.Lerp(_upper.MultiplyPoint3x4(p), lower, forearm);
            }
        }

        void Sample()
        {
            int tick = Mathf.FloorToInt(_age * FramesPerSecond);
            if (_tick == tick) return;
            _tick = tick;
            var pose = Poses[PoseIndex];
            var key = pose.At(tick);
            float phase = _clock * pose.BreathRate;
            float breath = Mathf.Sin(phase);
            _chest = Joint(pose.Waist, key.Lean + .45f * breath, key.Drop * .75f - 1.5f * breath);
            _head = _chest * Joint(pose.Neck, key.Tilt + .75f * Mathf.Sin(phase - .45f), key.Drop * .25f);
            _hair = _head * Joint(pose.HairTie, key.Tail - 2 * Mathf.Sin(phase - .8f));
            _leftArm = new Arm(_chest, true, key.Left + breath);
            _rightArm = new Arm(_chest, false, key.Right + Mathf.Sin(phase - .5f));
            MouthFrame = MouthAt(_line, PoseIndex, tick);
            IsBlinking = (_clock + 1.35f) % 3.25f < 0.15f;
            _gaze = IsBlinking ? 0 : key.Gaze;
            SetVerticesDirty();
        }

        Vector2 Skin(float x, float y)
        {
            var point = new Vector3(x, y);
            Vector2 torso = _chest.MultiplyPoint3x4(point);
            float hair = Mathf.InverseLerp(205, 229, x) * Mathf.InverseLerp(213, 190, y);
            float head = Mathf.InverseLerp(172, 149, y);
            var posed = torso;
            if (y > 171 && y < 310)
            {
                var pose = Poses[PoseIndex];
                float arm = Mathf.InverseLerp(171, 218, y) * Mathf.InverseLerp(310, 288, y)
                    * Mathf.InverseLerp(6, 29, Mathf.Abs(x - 161)) * pose.ArmWeight;
                Vector2 armPoint = x < 161 ? _leftArm.Apply(point, pose.WristWeight) : _rightArm.Apply(point, pose.WristWeight);
                posed = Vector2.Lerp(torso, armPoint, arm);
            }
            // Translate only the irises, pinning eyelids, nose and cheeks to the head.
            var face = point;
            if (y > 94 && y < 119)
                face.x += _gaze * Mathf.InverseLerp(15, 6, Mathf.Abs(x - (x < 160 ? 137 : 179)));
            posed = Vector2.Lerp(posed, _head.MultiplyPoint3x4(face), head);
            posed = Vector2.Lerp(posed, _hair.MultiplyPoint3x4(point), hair);
            posed = Vector2.Lerp(posed, point, Mathf.InverseLerp(305, 340, y));
            return new Vector2(posed.x, -posed.y);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_atlas == null || _line == null) return;
            int stride = Columns.Length;
            for (int r = 0; r < Rows.Length; r++)
                for (int c = 0; c < stride; c++)
                    _skin[r * stride + c] = Skin(Columns[c], Rows[r]);

            // Only the mouth uses alternate cels. Their slightly different hair and shoulders
            // would otherwise flicker between syllables. Neighbouring faces share posed edges.
            for (int r = 0; r < Rows.Length - 1; r++)
            for (int c = 0; c < stride - 1; c++)
            {
                int frame = Rows[r] == 124 && Columns[c] >= 144 && Columns[c] < 173 ? MouthFrame : 0;
                int start = vh.currentVertCount;
                Add(vh, r, c, frame);
                Add(vh, r, c + 1, frame);
                Add(vh, r + 1, c + 1, frame);
                Add(vh, r + 1, c, frame);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
            if (IsBlinking)
            {
                ClosedEye(vh, 134, 1);
                ClosedEye(vh, 181, -1);
            }
        }

        // Stepped eyelids follow the fringe and cheek edges. Use this cel's own cheek,
        // shadow and lash texels so a differently shaded rectangular patch never flashes.
        void ClosedEye(VertexHelper vh, int x, int direction)
        {
            void Strip(int left, int top, int right, int bottom, int u, int v)
            {
                var uv = new Vector2((u + 0.5f) / 1026f, 1f - (v + 0.5f) / 1536f);
                int a = x + direction * left, b = x + direction * right;
                if (a > b) (a, b) = (b, a);
                int i = vh.currentVertCount;
                vh.AddVert(Skin(a, top), color, uv);
                vh.AddVert(Skin(b, top), color, uv);
                vh.AddVert(Skin(b, bottom), color, uv);
                vh.AddVert(Skin(a, bottom), color, uv);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i, i + 2, i + 3);
            }
            Strip(-10, 93, 9, 99, 140, 92);
            Strip(-13, 96, 12, 104, 146, 96);
            Strip(-17, 99, 14, 112, 149, 108);
            Strip(-12, 109, 13, 114, 149, 110);
            Strip(-7, 112, 11, 116, 149, 114);
            Strip(-18, 104, -10, 108, 135, 96);
            Strip(-14, 102, 9, 106, 135, 96);
            Strip(9, 104, 12, 107, 135, 96);
            Strip(-15, 107, -12, 110, 135, 96);
        }

        void Add(VertexHelper vh, int row, int col, int frame)
        {
            var uv = new Vector2((Columns[col] / CellWidth + frame % 3) / 3f,
                1f - (Rows[row] / CellHeight + frame / 3) / 2f);
            vh.AddVert(_skin[row * Columns.Length + col], color, uv);
        }
    }
}
