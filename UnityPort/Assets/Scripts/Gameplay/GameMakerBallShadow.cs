using CushionChallenge.Physics;
using UnityEngine;

namespace CushionChallenge.Gameplay
{
    /// <summary>Retained geometry for obj_ball Draw_0's three translucent contact ellipses.</summary>
    [RequireComponent(typeof(BilliardBallMotor))]
    public sealed class GameMakerBallShadow : MonoBehaviour
    {
        const int Segments = 64;
        static readonly Vector3[] Ellipses =
        {
            new Vector3(1.12f, 0.57f, 0.08f),
            new Vector3(0.98f, 0.48f, 0.12f),
            new Vector3(0.84f, 0.39f, 0.14f)
        };

        BilliardBallMotor _motor;
        Transform _shadow;
        Mesh _mesh;
        float _radius = -1f;

        void Awake() => _motor = GetComponent<BilliardBallMotor>();

        public void Configure(int sortingLayerId, int sortingOrder)
        {
            if (_shadow == null)
            {
                var child = new GameObject("GmShadow", typeof(MeshFilter), typeof(MeshRenderer));
                _shadow = child.transform;
                _shadow.SetParent(transform, false);
                _mesh = new Mesh { name = "GMS ball contact shadow" };
                child.GetComponent<MeshFilter>().sharedMesh = _mesh;
            }

            var renderer = _shadow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Resources.Load<Material>("GameArt/GameMakerBallShadow");
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = sortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Sync();
        }

        void LateUpdate() => Sync();

        void Sync()
        {
            if (_shadow == null)
                return;
            _shadow.position = GameMakerDisplay.ToDisplay(transform.position + new Vector3(3f, 5f, 0f));
            if (_radius == _motor.Radius)
                return;
            _radius = _motor.Radius;
            RebuildEllipses();
        }

        void RebuildEllipses()
        {
            var vertices = new Vector3[(Segments + 1) * Ellipses.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Segments * 3 * Ellipses.Length];
            for (var layer = 0; layer < Ellipses.Length; layer++)
            {
                var ellipse = Ellipses[layer];
                var start = layer * (Segments + 1);
                var color = new Color(0f, 0f, 0f, ellipse.z);
                colors[start] = color;
                for (var point = 0; point < Segments; point++)
                {
                    var angle = point * Mathf.PI * 2f / Segments;
                    vertices[start + point + 1] = new Vector3(
                        Mathf.Cos(angle) * _radius * ellipse.x,
                        Mathf.Sin(angle) * _radius * ellipse.y, 0f);
                    colors[start + point + 1] = color;
                    var index = (layer * Segments + point) * 3;
                    triangles[index] = start;
                    triangles[index + 1] = start + point + 1;
                    triangles[index + 2] = start + (point + 1) % Segments + 1;
                }
            }
            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.colors = colors;
            _mesh.triangles = triangles;
            _mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);
        }
    }
}
