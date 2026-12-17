using UnityEngine;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    // References are serialized when PortSceneSetup authors the canvas in the editor.
    public sealed class StoryIntroView : MonoBehaviour
    {
        public static readonly (string Name, string Art)[] Drinks =
        {
            ("칵테일", "Cocktail"), ("맥주", "Beer"), ("위스키", "Whisky"), ("보드카", "Vodka"), ("진", "Gin")
        };
        public GameObject Room, Opening, Panel, Replies;
        public CounterBartenderRig Actor;
        public Text Speaker, Body, Hint, Action, Acceptance, Prompt;
        public RectTransform Menu;
        public RawImage Cover, Page;
        RawImage _spine;
        RectTransform _shadow;
        public StoryLesson Lesson;
        public Image Fade;
        public RawImage Coaster, Drink;
        public RectTransform[] Rows = new RectTransform[7];
        public RawImage[] Highlights = new RawImage[7];
        public RawImage[] Icons = new RawImage[5];
        public Text[] Answers = new Text[2];

        // Turn a double-sided menu about the edge in the bartender's hand.
        public void Offer(float t)
        {
            float Ease(float start, float end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));
            float lift = Ease(3 / 38.4f, 8 / 38.4f);
            float grip = Ease(8 / 38.4f, 16 / 38.4f);
            float reach = Ease(16 / 38.4f, 24 / 38.4f);
            float take = Ease(24 / 38.4f, 1);
            var edge = CounterBartenderRig.MenuGrip(lift, grip, reach);
            var pivot = Vector2.Lerp(edge, new Vector2(602, 212), take);
            // Raise the flat menu from the counter at its full resting width.
            float size = .34f + .14f * grip + .15f * reach + .37f * take;
            float turn = Ease(.645f, .97f);
            // Ease the rotation through the narrow profile so the tooling reads.
            turn += .052f * Mathf.Sin(2 * Mathf.PI * turn);
            float tilt = Mathf.Sin(Mathf.PI * turn);
            bool front = turn < .5f;
            float heldX = front ? 452 : 18;
            Menu.pivot = new Vector2(heldX / 472f, 1 - 188f / 440f);
            Menu.anchoredPosition = new Vector2(pivot.x, -pivot.y);
            Menu.localScale = new Vector3(size, lift * size * Mathf.Lerp(.934f, 1, take), 1);
            Menu.localRotation = Quaternion.Euler(0, 0, -5 * tilt);
            ProjectMenu(front, heldX, Mathf.Abs(Mathf.Cos(Mathf.PI * turn)), tilt);
            Actor.OfferMenu(t, edge);
        }

        void ProjectMenu(bool front, float heldX, float width, float tilt)
        {
            if (_spine == null)
            {
                // Also works with previously serialized StoryIntro canvases.
                _shadow = (RectTransform)Menu.Find("Shadow");
                var edge = GameMakerMenuUiRect.Box(Menu, "Spine", 0, 0, 36, 440);
                edge.SetSiblingIndex(_shadow.GetSiblingIndex() + 1);
                _spine = edge.gameObject.AddComponent<RawImage>();
                _spine.texture = Resources.Load<Texture2D>("GameArt/Menu/OrderSpine");
                _spine.raycastTarget = false;
            }

            // Orthographic projection in the canvas plane. The outer binding
            // spans the gap between the two faces even when seen exactly edge-on.
            float direction = front ? 1 : -1;
            float depth = 36 * Mathf.Max(0, tilt);
            float x = heldX * (1 - width) + direction * depth * .5f;
            Cover.enabled = front;
            Page.gameObject.SetActive(!front);
            var face = front ? Cover : Page;
            face.rectTransform.anchoredPosition = new Vector2(x, 0);
            face.rectTransform.localScale = new Vector3(width, 1, 1);
            face.color = Color.Lerp(Color.white, new Color(.61f, .52f, .49f), tilt * tilt);
            _shadow.localScale = face.rectTransform.localScale;
            _shadow.anchoredPosition = new Vector2(x + 9, -12);
            _spine.enabled = depth > .5f;
            _spine.rectTransform.sizeDelta = new Vector2(depth, 440);
            _spine.rectTransform.anchoredPosition = new Vector2(heldX - direction * 427 * width - depth * .5f, 0);
        }

        public void ShowDialogue(bool visible)
        {
            Panel.SetActive(visible);
            Speaker.enabled = Body.enabled = Hint.enabled = Action.enabled = visible;
        }

        public void Focus(int first, int count, int selected)
        {
            Replies.SetActive(first == Drinks.Length && count == Answers.Length);
            for (int i = 0; i < Rows.Length; i++)
            {
                Rows[i].gameObject.SetActive(i >= first && i < first + count);
                Highlights[i].enabled = i == first + selected;
            }
        }
    }
}
