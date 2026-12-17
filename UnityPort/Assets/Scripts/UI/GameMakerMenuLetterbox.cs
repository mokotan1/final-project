using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>Pillar/letterbox bars matching <see cref="GameMakerGuiMatrix"/> outside the 1280×720 menu root.</summary>
    [RequireComponent(typeof(Canvas))]
    [ExecuteAlways]
    public sealed class GameMakerMenuLetterbox : MonoBehaviour
    {
        [SerializeField] Image _left;
        [SerializeField] Image _right;
        [SerializeField] Image _top;
        [SerializeField] Image _bottom;

        void LateUpdate()
        {
            GameMakerMenuScreenSize.Get(out var sw, out var sh);
            GameMakerGuiMatrix.ComputeLetterbox(sw, sh, out var scale, out var offsetX, out var offsetY);
            var guiW = GameMakerMenuUiRect.Width * scale;
            var guiH = GameMakerMenuUiRect.Height * scale;
            SetBar(_left, 0f, 0f, offsetX, Screen.height);
            SetBar(_right, offsetX + guiW, 0f, Screen.width - offsetX - guiW, Screen.height);
            SetBar(_top, 0f, 0f, Screen.width, offsetY);
            SetBar(_bottom, 0f, offsetY + guiH, Screen.width, Screen.height - offsetY - guiH);
        }

        static void SetBar(Image bar, float x, float y, float w, float h)
        {
            if (bar == null)
                return;
            bar.enabled = w >= 1f && h >= 1f;
            if (!bar.enabled)
                return;
            var rt = bar.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
