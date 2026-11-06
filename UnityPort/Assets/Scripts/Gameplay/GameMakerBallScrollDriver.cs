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

            var circumference = Mathf.PI * 2f * GameConstants.BallRadius;
            if (circumference > 0.0001f && !UI.SettingsPanel.IsOpen)
            {
                _scroll.x += ScrollStrength * _motor.Velocity.x / circumference;
                _scroll.y += ScrollStrength * _motor.Velocity.y / circumference;
                _scroll.x -= Mathf.Floor(_scroll.x);
                _scroll.y -= Mathf.Floor(_scroll.y);
            }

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
