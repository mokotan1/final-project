using UnityEngine;

namespace CushionChallenge.UI
{
    /// <summary>Positions/scales the 1280×720 menu root like <see cref="GameMakerGuiMatrix.Begin"/> (uniform scale + letterbox offset).</summary>
    [ExecuteAlways]
    public sealed class GameMakerMenuGuiRootLayout : MonoBehaviour
    {
        RectTransform _rt;

        void OnEnable() => Apply();

        void LateUpdate() => Apply();

        public void Apply()
        {
            if (_rt == null)
                _rt = (RectTransform)transform;
            GameMakerMenuScreenSize.Get(out var sw, out var sh);
            GameMakerGuiMatrix.ComputeLetterbox(sw, sh, out var scale, out var offsetX, out var offsetY);
            _rt.anchorMin = _rt.anchorMax = new Vector2(0f, 1f);
            _rt.pivot = new Vector2(0f, 1f);
            _rt.anchoredPosition = new Vector2(offsetX, -offsetY);
            _rt.sizeDelta = new Vector2(GameMakerMenuUiRect.Width, GameMakerMenuUiRect.Height);
            _rt.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
