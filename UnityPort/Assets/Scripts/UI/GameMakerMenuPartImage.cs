using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>draw_sprite_part_ext at GMS GUI coordinates using a canvas sprite texture.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class GameMakerMenuPartImage : MonoBehaviour
    {
        RawImage _raw;
        RectTransform _rt;

        void Awake()
        {
            _raw = GetComponent<RawImage>();
            _rt = (RectTransform)transform;
            _raw.raycastTarget = false;
        }

        public void Setup(Sprite canvasSprite, Rect gmsPart, float drawX, float drawY, float scaleX, float scaleY)
        {
            if (_raw == null)
                Awake();
            if (canvasSprite == null)
            {
                _raw.enabled = false;
                return;
            }

            _raw.enabled = true;
            _raw.texture = canvasSprite.texture;
            var texRect = GameMakerGuiSprites.ComputePartTextureRect(canvasSprite, gmsPart);
            var tw = canvasSprite.texture.width;
            var th = canvasSprite.texture.height;
            _raw.uvRect = new Rect(texRect.x / tw, texRect.y / th, texRect.width / tw, texRect.height / th);
            GameMakerGuiSprites.ComputeDrawPartRect(gmsPart, drawX, drawY, scaleX, scaleY, out _, out _, out var w, out var h);
            GameMakerMenuUiRect.Place(_rt, drawX, drawY, w, h);
        }

        public void SetAlpha(float alpha)
        {
            if (_raw == null)
                return;
            var c = _raw.color;
            c.a = alpha;
            _raw.color = c;
        }
    }
}
