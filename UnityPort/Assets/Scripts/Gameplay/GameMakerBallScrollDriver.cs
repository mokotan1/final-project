using CushionChallenge.Core;
using CushionChallenge.Physics;
using UnityEngine;

namespace CushionChallenge.Gameplay
{
    /// <summary>objects/obj_ball/Step_0.gml scroll + sh_ball_scroll uniforms.</summary>
    [RequireComponent(typeof(BilliardBallMotor))]
    public sealed class GameMakerBallScrollDriver : MonoBehaviour
    {
        static readonly int ScrollId = Shader.PropertyToID("_Scroll");
        static readonly int UvBoundsId = Shader.PropertyToID("_UVBounds");

        BilliardBallMotor _motor;
        SpriteRenderer _renderer;
        MaterialPropertyBlock _block;
        Vector2 _scroll;
        const float ScrollStrength = 1f;

        public Vector2 Scroll => _scroll;

        /// <summary>GMS Step_0: scroll += strength * vel / (2πr); wrap via floor.</summary>
        public static Vector2 AdvanceScroll(Vector2 scroll, Vector2 velocity, float radius, float strength = 1f)
        {
            var circumference = Mathf.PI * 2f * radius;
            if (circumference <= 0.0001f)
                return scroll;
            scroll.x += strength * velocity.x / circumference;
            scroll.y += strength * velocity.y / circumference;
            scroll.x -= Mathf.Floor(scroll.x);
            scroll.y -= Mathf.Floor(scroll.y);
            return scroll;
        }

        public void Bind(SpriteRenderer renderer)
        {
            // A serialized Resources material retains its shader in standalone builds.
            // Shader.Find alone works in the Editor but permits player shader stripping.
            var material = Resources.Load<Material>("GameArt/GameMakerBallScroll");
            if (material == null)
                throw new System.InvalidOperationException("Missing GameArt/GameMakerBallScroll material.");
            renderer.sharedMaterial = material;
            _block ??= new MaterialPropertyBlock();
            _renderer = renderer;
        }

        void Awake() => _motor = GetComponent<BilliardBallMotor>();

        void LateUpdate()
        {
            if (_renderer == null || _renderer.sprite == null)
                return;

            if (!UI.SettingsPanel.IsOpen)
                _scroll = AdvanceScroll(_scroll, _motor.Velocity, GameConstants.BallRadius, ScrollStrength);

            var sprite = _renderer.sprite;
            var tex = sprite.texture;
            var rect = sprite.textureRect;
            var uvBounds = new Vector4(
                rect.x / tex.width,
                rect.y / tex.height,
                (rect.x + rect.width) / tex.width,
                (rect.y + rect.height) / tex.height);

            _renderer.GetPropertyBlock(_block);
            _block.SetVector(ScrollId, new Vector4(_scroll.x, _scroll.y, 0f, 0f));
            _block.SetVector(UvBoundsId, uvBounds);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
