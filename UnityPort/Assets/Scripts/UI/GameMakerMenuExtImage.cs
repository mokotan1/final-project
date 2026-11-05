using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>draw_sprite_ext placement for uGUI <see cref="Image"/> (re-applies on Awake so prefab rects stay GMS-accurate).</summary>
    [RequireComponent(typeof(Image))]
    [ExecuteAlways]
    public sealed class GameMakerMenuExtImage : MonoBehaviour
    {
        [SerializeField] float _gmsX;
        [SerializeField] float _gmsY;
        [SerializeField] float _scaleX = 1f;
        [SerializeField] float _scaleY = 1f;

        void OnEnable() => ApplyLayout();

        void Awake() => ApplyLayout();

        public void Configure(float gmsX, float gmsY, float scaleX, float scaleY)
        {
            _gmsX = gmsX;
            _gmsY = gmsY;
            _scaleX = scaleX;
            _scaleY = scaleY;
            ApplyLayout();
        }

        public void ApplyLayout()
        {
            var img = GetComponent<Image>();
            if (img == null || img.sprite == null)
                return;
            GameMakerGuiSprites.ComputeDrawExtRect(img.sprite, _gmsX, _gmsY, _scaleX, _scaleY,
                out var left, out var top, out var w, out var h);
            GameMakerMenuUiRect.Place((RectTransform)transform, left, top, w, h);
        }
    }
}
