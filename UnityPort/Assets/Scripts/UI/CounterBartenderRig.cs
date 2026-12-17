using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // Six 512px cels. Bind coordinates use the top left of each cel, y down.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CounterBartenderRig : MaskableGraphic
    {
        readonly struct Pose
        {
            public readonly Vector2 Neck, Tie, Elbow, Wrist;
            public readonly int Lip;
            public readonly float Tilt, Lift, Palm;
            public readonly bool Raised;

            public Pose(int lip, Vector2 neck, Vector2 tie, Vector2 elbow, Vector2 wrist,
                float tilt, float lift = 0, float palm = 0)
            {
                Lip = lip;
                Neck = neck;
                Tie = tie;
                Elbow = elbow;
                Wrist = wrist;
                Tilt = tilt;
                Lift = lift;
                Palm = palm;
                Raised = lift != 0;
            }
        }

        static readonly Pose[] Poses =
        {
            // Rest, blink, address, open palm, lower palm, settle.
            new(254, new(253, 243), new(342, 78), new(128, 429), new(249, 431), 0),
            new(252, new(253, 244), new(342, 79), new(128, 429), new(249, 431), 1),
            new(243, new(243, 243), new(332, 78), new(119, 429), new(244, 431), -1),
            new(254, new(253, 243), new(342, 78), new(131, 412), new(119, 319), 2, 4, 7),
            new(249, new(252, 244), new(342, 79), new(134, 414), new(127, 342), -2, -2, -4),
            new(254, new(253, 243), new(342, 78), new(128, 429), new(249, 431), -1)
        };

        static readonly int[] Columns = { 16, 32, 60, 80, 90, 100, 110, 120, 130, 140, 150, 160, 170,
            180, 190, 195, 200, 210, 220, 230, 250, 270, 280, 290, 300, 310, 315, 320, 330, 345,
            360, 369, 375, 390, 400, 410, 420, 430, 460, 490 };
        static readonly int[] Rows = { 8, 36, 68, 92, 123, 151, 183, 206, 233, 245, 256, 259, 272,
            282, 300, 311, 320, 338, 353, 370, 388, 402, 409, 414, 421, 460 };
        readonly Vector2[] _points = new Vector2[Rows.Length * Columns.Length];
        Texture2D _sheet;
        string _line;
        float _clock, _age;
        int _tick, _gesture, _armFrame;
        Matrix4x4 _chest, _head, _tail, _forearm, _hand, _farArm, _farHand;
        CounterArmGraphic _waistcoat, _arm, _fingers;
        CounterPoseGraphic _torso, _thumb;
        bool _tap, _presenting, _movingArm, _fullPose;
        float _reach;
        public override Texture mainTexture => _sheet;
        public int PoseIndex { get; private set; }
        public int MouthFrame { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            material = Resources.Load<Material>("GameArt/BartenderPalette");
            raycastTarget = false;
            _sheet = Resources.Load<Texture2D>("GameArt/Opening/spr_assistant_desk_talk");
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _clock = 0;
            Listen();
        }

        public void Speak(string text, bool story, bool endless)
        {
            _tap = _presenting = false;
            _reach = 0;
            HideArm();
            HidePose();
            _line = text;
            _age = 0;
            _gesture = story ? 3 : endless ? 4 : 2;
            Sample(0);
        }

        public void Listen() => Speak(null, false, false);

        public void TapChest(string text)
        {
            Speak(text, false, false);
            _tap = true;
            Sample(0);
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        static readonly Vector2 RestWrist = new(367, 446), RestElbow = new(403, 443);
        // Grip offsets from the foot of the glass, in 1280x720 menu coordinates.
        // Stem, mug handle, tumbler, highball, balloon glass.
        static readonly Vector2[] Grip =
        {
            new(37, -33), new(78, -58), new(61, -36), new(49, -48), new(51, -55)
        };

        bool Present(float t, float reach)
        {
            if (t <= .01f || t >= .98f)
            {
                if (_presenting) Listen();
                return false;
            }
            if (!_presenting)
            {
                Listen();
                _presenting = true;
            }
            _reach = reach;
            Sample(Mathf.FloorToInt(_age * 12));
            return true;
        }

        // Each cel was drawn in a complete pose. Change drawings halfway
        // between two keys, with both wrists registered to the same moving pin.
        static readonly Vector2[] MenuPins =
        {
            new(380, 440), new(420, 415), new(472, 443), new(526, 466), new(446, 462)
        };
        static readonly Vector2[] TapPins =
        {
            new(385, 445), new(373, 423), new(363, 388), new(366, 350), new(345, 364)
        };
        static readonly (int frame, int pose)[] MenuKeys =
            { (3,0), (8,1), (16,2), (24,3), (29,4), (36,0) };
        static readonly (int frame, int pose)[] TapKeys =
            { (1,0), (3,1), (5,2), (8,3), (11,4), (16,3), (19,4), (24,3), (27,2), (30,1), (32,0) };

        internal static Vector2 MenuGrip(float lift, float grip, float reach) =>
            Vector2.Lerp(Vector2.Lerp(Vector2.Lerp(MenuPins[0], MenuPins[1], lift),
                MenuPins[2], grip), MenuPins[3], reach);

        public void OfferMenu(float t, Vector2 grip)
        {
            float reach = Ease(t, 0, .4f) - Ease(t, .67f, 1);
            if (Present(t, reach)) PoseAt(t * 38.4f, true, grip);
        }

        void PoseAt(float frame, bool menu, Vector2 grip)
        {
            var keys = menu ? MenuKeys : TapKeys;
            var pins = menu ? MenuPins : TapPins;
            if (frame < keys[0].frame || frame > keys[^1].frame)
            {
                HidePose();
                return;
            }
            if (_torso == null)
            {
                var book = transform.parent.Find("OrderMenu");
                _torso = Layer("Gesture", book.GetSiblingIndex());
                _thumb = Layer("Thumb", book.GetSiblingIndex() + 1);
            }
            int next = 1;
            while (keys[next].frame < frame) next++;
            var a = keys[next - 1];
            var b = keys[next];
            float amount = Ease(frame, a.frame, b.frame);
            int cel = amount < .5f ? a.pose : b.pose;
            Vector2 target = Vector2.Lerp(pins[a.pose], pins[b.pose], amount);
            if (menu && frame >= 8 && frame <= 24) target = grip;
            // Keep the wrist against the outer edge while the fingers clear
            // the leather, then let the open hand recede behind the menu.
            if (menu && frame > 24 && frame < 29)
                target = Vector2.Lerp(grip, pins[4], Ease(frame, 25.5f, 29));
            Vector2 offset = target - pins[cel];
            _fullPose = true;
            _torso.gameObject.SetActive(true);
            _torso.SetPose(menu ? 1 : 0, cel, pins[cel], offset);
            _thumb.gameObject.SetActive(menu && cel != 0 && frame < 26.5f);
            if (menu)
            {
                float roll = 1 - Ease(frame, 5.5f, 8) + Ease(frame, 23.75f, 26.5f);
                _thumb.SetPose(2, cel, pins[cel], offset, roll);
            }
            SetVerticesDirty();

            CounterPoseGraphic Layer(string label, int index)
            {
                var layer = GameMakerMenuUiRect.Box(transform.parent, label, 0, 0, 1280, 720);
                layer.SetSiblingIndex(index);
                return layer.gameObject.AddComponent<CounterPoseGraphic>();
            }
        }

        void HidePose()
        {
            if (!_fullPose) return;
            _fullPose = false;
            _torso.gameObject.SetActive(false);
            _thumb.gameObject.SetActive(false);
            SetVerticesDirty();
        }

        public Vector2 Serve(float progress, int drinkIndex = 0)
        {
            float t = Mathf.Clamp01(progress);
            // Close before lifting. Keep the foot still from the clink (.65)
            // through release so the glass never follows the retreating fingers.
            int drink = Mathf.Clamp(drinkIndex, 0, Grip.Length - 1);
            float lift = drink == 1 ? 26 : 41;
            var glass = new Vector2(
                Mathf.Lerp(480, 425, Ease(t, .28f, .65f)),
                463 - lift * Ease(t, .28f, .42f) + (91 + lift) * Ease(t, .42f, .65f));
            float extend = Ease(t, 0, .19f), pull = Ease(t, .77f, .98f);
            if (!Present(t, extend - pull)) return glass;
            float curl = Ease(t, .16f, .27f) - Ease(t, .67f, .79f);
            Vector2 wrist = glass + Grip[drink] + new Vector2(20, -5) * (1 - curl);
            float arc = 4 * _reach * (1 - _reach);
            wrist = Vector2.Lerp(RestWrist, wrist, _reach) + new Vector2(12, -46) * arc;
            Vector2 elbow = Vector2.Lerp(RestElbow, new Vector2(451, 410), _reach);
            elbow += new Vector2(22, 22) * Ease(t, .4f, .65f) * _reach;
            DrawArm(elbow, wrist, drink, Mathf.RoundToInt(4 * curl), 12 * arc - 6 * (1 - curl),
                .9f + .1f * _reach);
            return glass;
        }

        Vector2 ChestPoint(Vector2 local) =>
            new Vector2(86, 90) + (Vector2)_chest.MultiplyPoint3x4(local) * .837f;

        void HideArm()
        {
            _movingArm = false;
            if (_waistcoat != null) _waistcoat.gameObject.SetActive(false);
            if (_arm != null) _arm.gameObject.SetActive(false);
            if (_fingers != null) _fingers.gameObject.SetActive(false);
        }

        void DrawArm(Vector2 elbow, Vector2 wrist, int drink, int curl, float angle, float scale)
        {
            if (_arm == null)
            {
                // Split the grip around the menu and glass, below the dialogue controls.
                var glass = transform.parent.Find("Drink");
                var menu = transform.parent.Find("OrderMenu");
                var back = menu != null ? menu : glass;
                var front = glass != null ? glass : menu;
                _waistcoat = Layer("Waistcoat", transform.GetSiblingIndex());
                _waistcoat.Draw(default, default, default, CounterArmGraphic.Hand.Waistcoat, 0, 1);
                _arm = Layer("Sleeve", back != null ? back.GetSiblingIndex() : transform.GetSiblingIndex() + 1);
                _fingers = Layer("Fingers", front != null ? front.GetSiblingIndex() + 1 : _arm.transform.GetSiblingIndex() + 1);
            }
            _movingArm = true;
            Vector2 shoulder = ChestPoint(new Vector2(357, 300));
            _waistcoat.gameObject.SetActive(true);
            _arm.gameObject.SetActive(true);
            _arm.Draw(shoulder, elbow, wrist, CounterArmGraphic.Hand.Palm, angle, scale, drink, curl);
            _fingers.gameObject.SetActive(curl > 0);
            if (curl > 0)
                _fingers.Draw(shoulder, elbow, wrist, CounterArmGraphic.Hand.Fingers, angle, scale, drink, curl);

            CounterArmGraphic Layer(string layerName, int index)
            {
                var layer = GameMakerMenuUiRect.Box(transform.parent, layerName, 0, 0, 1280, 720);
                layer.SetSiblingIndex(index);
                return layer.gameObject.AddComponent<CounterArmGraphic>();
            }
        }

        void Update()
        {
            _clock += Time.deltaTime;
            _age += Time.deltaTime;
            int tick = Mathf.FloorToInt(_age * 12);
            if (tick != _tick || (_tap && _armFrame < 34 && Mathf.FloorToInt(_age * 24) != _armFrame))
                Sample(tick);
        }

        void Sample(int tick)
        {
            _tick = tick;
            _armFrame = Mathf.FloorToInt(_age * 24);
            int length = _line == null ? 0 : Mathf.CeilToInt(_line.Length * 1.25f);
            int remaining = length - tick;
            if (_line == null) PoseIndex = tick % 39 == 11 ? 1 : 0;
            else if (remaining <= 0) PoseIndex = remaining > -4 ? 5 : (tick - length) % 41 == 7 ? 1 : 0;
            else if (tick < 3 || remaining < 3) PoseIndex = 2;
            else if (tick < 10) PoseIndex = _gesture;
            else PoseIndex = _gesture == 3 ? 4 : 3;
            if (_tap || _presenting) PoseIndex = tick % 38 == 10 ? 1 : 0;

            int syllable = tick * 4 / 5;
            bool voiced = remaining > 0 && char.IsLetterOrDigit(_line[syllable]) && tick % 4 != 3;
            MouthFrame = voiced ? (tick % 2 == 0 ? 2 : 3) : 0;
            var pose = Poses[PoseIndex];
            float breath = Mathf.Sin(_clock * 2.3f);
            float beat = remaining > 0 ? Mathf.Sin(tick * .71f) : 0;
            // Hands and torso at 24 fps for 1.4 seconds, mouth and blink cels at 12 fps.
            float chin = _tap ? Ease(_armFrame, 0, 8) - Ease(_armFrame, 24, 33.6f) : 0;
            float recoil = _tap ? Ease(_armFrame, 10, 12) - Ease(_armFrame, 12, 16)
                                 + Ease(_armFrame, 18, 20) - Ease(_armFrame, 20, 24) : 0;
            float lean = breath * .55f + beat * .7f + _reach * 3 + chin * 1.5f - recoil * 2;
            _chest = Joint(new Vector2(254, 420), lean, -2 * breath + _reach * 6 - 5 * chin - recoil * 3);
            _head = _chest * Joint(pose.Neck, pose.Tilt + beat * 1.5f - lean, 2 * beat);
            _tail = _head * Joint(pose.Tie, 2.5f * Mathf.Sin(_clock * 3 - .8f) - 1.7f * beat);
            // Contact chains are rooted at the counter. A planted elbow does not
            // inherit chest translation. Rotate the wrist in its forearm's space.
            _forearm = Joint(pose.Elbow, pose.Lift + (pose.Raised ? beat * 3 : breath * .35f));
            _hand = _forearm * Joint(pose.Wrist, pose.Palm + (pose.Raised ? beat * 4 : beat * .7f));
            _farArm = Joint(new Vector2(392, 430), .35f * breath);
            _farHand = _farArm * Joint(new Vector2(pose.Raised ? 266 : 322, 432), beat * 1.25f);
            if (_tap) PoseAt(_armFrame, false, default);
            SetVerticesDirty();
        }

        static Matrix4x4 Joint(Vector2 pivot, float angle, float drop = 0)
        {
            var q = Quaternion.Euler(0, 0, angle);
            return Matrix4x4.TRS((Vector3)pivot - q * (Vector3)pivot + Vector3.up * drop, q, Vector3.one);
        }

        Vector2 Skin(Vector2 p, Pose pose)
        {
            float x = p.x, y = p.y;
            Vector2 head = Vector2.Lerp(_head.MultiplyPoint3x4(p), _tail.MultiplyPoint3x4(p),
                Mathf.InverseLerp(324, 367, x) * Mathf.InverseLerp(65, 119, y));
            Vector2 body = Vector2.Lerp(_chest.MultiplyPoint3x4(p), head,
                Mathf.InverseLerp(286, 240, y) + Mathf.InverseLerp(345, 388, x) * Mathf.InverseLerp(325, 278, y));
            float wrist = pose.Raised ? Mathf.InverseLerp(pose.Wrist.y + 28, pose.Wrist.y - 7, y)
                : Mathf.InverseLerp(pose.Wrist.x - 24, pose.Wrist.x + 12, x);
            Vector2 arm = Vector2.Lerp(_forearm.MultiplyPoint3x4(p), _hand.MultiplyPoint3x4(p), wrist);
            if (pose.Raised)
                body = Vector2.Lerp(body, arm, Mathf.InverseLerp(181, 141, x) * Mathf.InverseLerp(240, 274, y));
            float farWrist = pose.Raised ? Mathf.InverseLerp(292, 252, x) : Mathf.InverseLerp(352, 315, x);
            Vector2 rest = Vector2.Lerp(_farArm.MultiplyPoint3x4(p), _farHand.MultiplyPoint3x4(p), farWrist);
            if (!pose.Raised) rest = Vector2.Lerp(arm, rest, Mathf.InverseLerp(312, 345, x));
            body = Vector2.Lerp(body, rest, Mathf.InverseLerp(358, 417, y));
            if (_fullPose)
            {
                // Pin the border to the same pixels used to extract the pose.
                float blend = Mathf.InverseLerp(230, 256, y) * Mathf.InverseLerp(245, 280, x);
                body = Vector2.Lerp(body, p, blend);
            }
            return Vector2.Lerp(body, p, Mathf.InverseLerp(408, 444, y));
        }

        // End the mesh on the sleeve/finger outline, above the blue desk baked into the sheet.
        static int Edge(int x, bool raised)
        {
            if (x <= 80 || x >= 430) return 425;
            if (x >= 390) return x switch { 390 => 450, 400 => 447, 410 => 442, _ => 435 };
            if (raised) return x switch
            {
                90 => 428, 100 => 438, 110 => 446, <= 140 => 451, 150 => 448, 160 => 442,
                <= 190 => 427, 195 => 449, 200 => 454, 210 => 457, 220 => 454, 230 => 452,
                <= 270 => 454, _ => 450
            };
            return x switch
            {
                90 => 434, 100 => 446, 110 => 450, <= 250 => 454, <= 280 => 452,
                300 => 457, <= 320 => 454, _ => 450
            };
        }

        // The lower right sleeve and forearm are baked into the idle cel.
        // Follow the waistcoat and the fingers of the other (planted) hand.
        int Seam(int x, int y)
        {
            if (!_movingArm || y <= 300 || x < 310) return x;
            int edge = y switch
            {
                320 => 340, 338 => 345, 353 or 370 => 350, 388 => 348,
                402 => 344, 414 => 310, 421 => 316, _ => 330
            };
            return x >= 345 ? edge : Mathf.Min(x, edge);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sheet == null) return;
            var pose = Poses[PoseIndex];
            int stride = Columns.Length;
            for (int row = 0; row < Rows.Length; row++)
            for (int col = 0; col < stride; col++)
            {
                int x = Columns[col];
                if (_movingArm && Rows[row] > 300 && x > 345) continue;
                int y = row == Rows.Length - 1 ? Edge(x, pose.Raised) : Rows[row];
                int i = row * stride + col;
                _points[i] = Skin(new Vector2(Seam(x, y), y), pose);
                // The side ponytail remains behind the new shoulder. These borders
                // map to (350,304) and (320,432) in the 1280x720 reference poses.
                if (_fullPose && ((x > 315 && Rows[row] > 256 && (x <= 369 || Rows[row] > 311))
                    || (x > 280 && Rows[row] > 409))) continue;
                if (col == 0 || row == 0) continue;
                bool mouth = Rows[row] == 233 && x > 230 && x <= 280;
                int cel = mouth ? MouthFrame : PoseIndex;
                int start = vh.currentVertCount;
                AddPoint(vh, i - stride - 1, Columns[col - 1], Rows[row - 1], cel, mouth);
                AddPoint(vh, i - stride, x, Rows[row - 1], cel, mouth);
                AddPoint(vh, i, x, y, cel, mouth);
                int left = Columns[col - 1];
                AddPoint(vh, i - 1, left, row == Rows.Length - 1 ? Edge(left, pose.Raised) : y, cel, mouth);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }

        void AddPoint(VertexHelper vh, int index, int x, int y, int cel, bool mouth)
        {
            // The address cel is shifted left by 11 pixels at the face and 5 at the cuffs.
            // Register it in UV space, keeping a single shared silhouette and no overlaid quad.
            float u = Seam(x, y);
            if (mouth) u += Poses[cel].Lip - 254;
            else if (cel == 2) u -= Mathf.Lerp(11, 5, Mathf.InverseLerp(240, 412, y));
            var uv = new Vector2((cel % 3 * 512 + u) / 1536f, 1 - (cel / 3 * 512 + y) / 1024f);
            var p = _points[index];
            vh.AddVert(new Vector3(p.x, -p.y, 0), color, uv);
        }
    }
}
