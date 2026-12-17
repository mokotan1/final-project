using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>scr_ui_button.gml as uGUI Images (no OnGUI).</summary>
    public sealed class GameMakerUiButtonGraphic : MonoBehaviour
    {
        static readonly Color Brass = new(211f / 255f, 169f / 255f, 78f / 255f);
        static readonly Color Cream = new(236f / 255f, 231f / 255f, 204f / 255f);

        [SerializeField] Image _shadow;
        [SerializeField] Image _border;
        [SerializeField] Image _mid;
        [SerializeField] Image _fill;
        [SerializeField] Image _innerBorder;
        [SerializeField] Text _label;

        [SerializeField] float _bw;
        [SerializeField] float _bh;
        [SerializeField] bool _dark;

        // Button roots are anchored at the menu's top left. Press feedback moves only the children.
        public Rect GuiBounds
        {
            get
            {
                var root = (RectTransform)transform;
                var pos = root.anchoredPosition;
                return new Rect(pos.x, -pos.y, root.rect.width, root.rect.height);
            }
        }

        public void Configure(float x, float y, float bw, float bh, bool dark, string labelText)
        {
            _bw = bw;
            _bh = bh;
            _dark = dark;
            GameMakerMenuUiRect.Place((RectTransform)transform, x, y, bw, bh);
            if (_label != null)
            {
                _label.text = labelText;
                _label.fontSize = GameMakerGameplayPainter.FontPixels(bh <= GameMakerUiButton.SmallH ? 2 : 3, 8);
                if (bw <= 80f)
                    _label.fontSize = GameMakerGameplayPainter.FontPixels(1, 8);
            }

            Apply(GameMakerUiButtonState.Idle);
        }

        public void Apply(GameMakerUiButtonState state)
        {
            var disabled = state == GameMakerUiButtonState.Disabled;
            var pressed = state == GameMakerUiButtonState.Pressed;
            var shift = pressed ? 3f : 0f;
            var bx = shift;
            var by = shift;
            var fill = _dark ? new Color(5f / 255f, 62f / 255f, 52f / 255f) : new Color(216f / 255f, 158f / 255f, 65f / 255f);
            if (state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected)
                fill = _dark ? new Color(18f / 255f, 102f / 255f, 82f / 255f) : new Color(1f, 190f / 255f, 82f / 255f);
            if (pressed)
                fill = _dark ? new Color(8f / 255f, 86f / 255f, 68f / 255f) : new Color(151f / 255f, 100f / 255f, 39f / 255f);

            var groupAlpha = disabled ? 0.45f : 1f;
            SetRect(_shadow, 5f, 7f, _bw + 5f, _bh + 7f, Color.black, groupAlpha);
            var borderColor = state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected
                ? new Color(1f, 222f / 255f, 117f / 255f)
                : Brass;
            SetRect(_border, bx, by, bx + _bw, by + _bh, borderColor, groupAlpha);
            SetRect(_mid, bx + 5f, by + 5f, bx + _bw - 5f, by + _bh - 5f, new Color(38f / 255f, 27f / 255f, 17f / 255f), groupAlpha);
            SetRect(_fill, bx + 9f, by + 9f, bx + _bw - 9f, by + _bh - 9f, fill, groupAlpha);
            var inner = state is GameMakerUiButtonState.Hover or GameMakerUiButtonState.Selected ? Color.white : Brass;
            SetRect(_innerBorder, bx + 13f, by + 13f, bx + _bw - 13f, by + _bh - 13f, inner, groupAlpha);

            if (_label != null)
            {
                GameMakerMenuUiRect.Place(_label.rectTransform, bx, by, _bw, _bh);
                var textColor = _dark ? Cream : new Color(43f / 255f, 27f / 255f, 15f / 255f);
                var lc = textColor;
                lc.a *= groupAlpha;
                _label.color = lc;
            }
        }

        static void SetRect(Image img, float left, float top, float right, float bottom, Color color, float alpha)
        {
            if (img == null)
                return;
            var rt = img.rectTransform;
            GameMakerMenuUiRect.Place(rt, left, top, right - left, bottom - top);
            var c = color;
            c.a *= alpha;
            img.color = c;
            img.enabled = true;
        }
    }
}
