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
        static Material _sharedMaterial;

        BilliardBallMotor _motor;
        SpriteRenderer _renderer;
        MaterialPropertyBlock _block;
        Vector2 _scroll;
        const float ScrollStrength = 1f;

        public void Bind(SpriteRenderer renderer)
        {
            _renderer = renderer;
            if (_sharedMaterial == null)
            {
                var shader = Shader.Find("CushionChallenge/GameMakerBallScroll");
                _sharedMaterial = new Material(shader);
            }

            _renderer.sharedMaterial = _sharedMaterial;
            _block ??= new MaterialPropertyBlock();
        }

        void Awake() => _motor = GetComponent<BilliardBallMotor>();

        void LateUpdate()
        {
            if (_renderer == null || _renderer.sprite == null)
                return;

            var circumference = Mathf.PI * 2f * GameConstants.BallRadius;
            if (circumference > 0.0001f)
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
            _block.SetColor("_Color", _renderer.color);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
