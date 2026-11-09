using UnityEngine;

namespace CushionChallenge.Gameplay
{
    /// <summary>GMS obj_cue Draw_0 aqua guide line + cushion crosshair while charging.</summary>
    public sealed class GameMakerCueAimGuide : MonoBehaviour
    {
        static readonly Color LineColor = new(0f, 1f, 1f, 0.42f);
        static readonly Color MarkerColor = new(0f, 1f, 1f, 0.9f);

        CueAimController _aim;
        LineRenderer _line;
        LineRenderer _crossH;
        LineRenderer _crossV;
        LineRenderer _circle;
        bool _visible;

        public bool IsVisible => _visible;

        void Awake()
        {
            _aim = GetComponent<CueAimController>();
            _line = CreateLine("AimGuideLine", 3f, LineColor);
            _crossH = CreateLine("AimGuideCrossH", 2f, MarkerColor);
            _crossV = CreateLine("AimGuideCrossV", 2f, MarkerColor);
            _circle = CreateLine("AimGuideCircle", 2f, MarkerColor);
            _circle.loop = true;
            SetVisible(false);
        }

        LineRenderer CreateLine(string name, float width, Color color)
        {
            var child = transform.Find(name);
            if (child == null)
            {
                var go = new GameObject(name);
                child = go.transform;
                child.SetParent(transform, false);
            }

            if (!child.TryGetComponent(out LineRenderer lr))
                lr = child.gameObject.AddComponent<LineRenderer>();

            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 2;
            lr.sortingOrder = 4;
            var mat = Resources.Load<Material>("GameArt/GameplayUnlit");
            if (mat != null)
                lr.sharedMaterial = mat;
            else
            {
                lr.material = new Material(Shader.Find("Sprites/Default"));
            }

            lr.startColor = color;
            lr.endColor = color;
            return lr;
        }

        void LateUpdate()
        {
            if (_aim == null || !_aim.TryGetAimGuide(out var guide))
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            var a = GameMakerDisplay.ToDisplay(guide.Start);
            var b = GameMakerDisplay.ToDisplay(guide.End);
            _line.SetPosition(0, a);
            _line.SetPosition(1, b);

            if (!guide.HitsCushion)
            {
                _crossH.enabled = false;
                _crossV.enabled = false;
                _circle.enabled = false;
                return;
            }

            _crossH.enabled = true;
            _crossV.enabled = true;
            _circle.enabled = true;
            var c = b;
            _crossH.SetPosition(0, c + new Vector3(-5f, 0f, 0f));
            _crossH.SetPosition(1, c + new Vector3(5f, 0f, 0f));
            _crossV.SetPosition(0, c + new Vector3(0f, -5f, 0f));
            _crossV.SetPosition(1, c + new Vector3(0f, 5f, 0f));

            const int segments = 24;
            _circle.positionCount = segments;
            for (var i = 0; i < segments; i++)
            {
                var ang = i / (float)segments * Mathf.PI * 2f;
                _circle.SetPosition(i, c + new Vector3(Mathf.Cos(ang) * 7f, Mathf.Sin(ang) * 7f, 0f));
            }
        }

        void SetVisible(bool on)
        {
            _visible = on;
            if (_line != null) _line.enabled = on;
            if (!on)
            {
                if (_crossH != null) _crossH.enabled = false;
                if (_crossV != null) _crossV.enabled = false;
                if (_circle != null) _circle.enabled = false;
            }
        }
    }
}
