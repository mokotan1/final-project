using UnityEngine;
using UnityEngine.UI;
using static CushionChallenge.UI.GameMakerMenuUiRect;

namespace CushionChallenge.UI
{
    public static class StoryIntroUiBuilder
    {
        public const string IntroCanvasName = "IntroCanvas";
        public const string SpeakerName = "SpeakerText";
        public const string BodyName = "BodyText";
        static readonly Color Cream = new Color32(248, 235, 206, 255);
        static readonly Color Brass = new Color32(255, 207, 120, 255);

        public static bool HasIntroUi(Transform root) => root != null && root.Find(IntroCanvasName) != null;

        internal static void AddRiverWindow(Transform room) =>
            Art(room, "RiverWindow", "Menu/BarRiverWindow", 650, 32, 468, 408);

        internal static CounterBartenderRig AddCounterScene(Transform room, out RectTransform top)
        {
            var actor = Box(room, "CounterBartender", 86, 90, 512, 512);
            actor.localScale = new Vector3(.837f, .837f, 1);
            top = BarEntrySequence.AddCounter(room);
            return actor.gameObject.AddComponent<CounterBartenderRig>();
        }

        public static StoryIntroView Build(Transform root, out Text speaker, out Text body)
        {
            var canvas = root.Find(IntroCanvasName);
            if (canvas == null)
            {
                canvas = new GameObject(IntroCanvasName, typeof(Canvas)).transform;
                canvas.SetParent(root, false);
                canvas.gameObject.AddComponent<CanvasScaler>();
            }
            var view = canvas.GetComponent<StoryIntroView>();
            if (view == null)
            {
                // Retire the static portrait and labels from older authored scenes.
                foreach (Transform child in canvas)
                {
                    child.gameObject.SetActive(false);
                    child.name = "Legacy" + child.name;
                }
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(Width, Height);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                view = canvas.gameObject.AddComponent<StoryIntroView>();
                Populate(view);
            }
            speaker = view.Speaker;
            body = view.Body;
            return view;
        }

        static void Populate(StoryIntroView v)
        {
            var room = Group(v.transform, "DialogueScreen");
            v.Room = room.gameObject;
            Art(room, "BarInterior", "Menu/spr_mode_select_bg", 0, 0, Width, Height);
            AddRiverWindow(room);
            v.Actor = AddCounterScene(room, out _);
            v.Coaster = Art(room, "Coaster", "Menu/DrinkMat", 345, 524, 180, 68);
            v.Menu = Box(room, "OrderMenu", 0, 0, 472, 440);
            Art(v.Menu, "Shadow", "Menu/OrderCover", 9, 12, 472, 440).color = new Color(0, 0, 0, .56f);
            v.Cover = Art(v.Menu, "Cover", "Menu/OrderCover", 0, 0, 472, 440);
            v.Page = Art(v.Menu, "Page", "Menu/OrderCard", 0, 0, 472, 440);
            var heading = Label(v.Page.transform, "MenuTitle", 56, 48, 360, 54, 28, Brass, true);
            heading.text = "오늘의 한 잔";
            heading.alignment = TextAnchor.MiddleCenter;
            v.Drink = Art(room, "Drink", null, 0, 0, 128, 153.6f);
            v.Coaster.enabled = v.Drink.enabled = false;

            var panel = Box(room, "Panel", 506, 482, 730, 194);
            panel.gameObject.AddComponent<TavernDialogueFrame>();
            v.Panel = panel.gameObject;
            v.Speaker = Label(room, SpeakerName, 544, 501, 530, 36, 24, Brass, true);
            v.Body = Label(room, BodyName, 544, 544, 658, 76, 26, Cream);
            v.Body.horizontalOverflow = HorizontalWrapMode.Wrap;
            v.Hint = Label(room, "HintText", 544, 635, 490, 28, 16, Cream);
            v.Action = Label(room, "ActionText", 1034, 635, 164, 28, 16, Brass);
            v.Action.alignment = TextAnchor.UpperRight;

            // The answers sit immediately above the conversation, on the player's side.
            var replies = Box(room, "Replies", 844, 332, 392, 140);
            replies.gameObject.AddComponent<TavernDialogueFrame>();
            v.Replies = replies.gameObject;
            v.Replies.SetActive(false);

            for (int i = 0; i < 7; i++)
            {
                bool order = i < 5;
                int index = order ? i : i - 5;
                float y = order ? 110 + index * 54 : 16 + index * 56;
                var row = Box(order ? v.Page.transform : replies, "Choice" + i, order ? 66 : 26, y, 340, 48);
                v.Rows[i] = row;
                v.Highlights[i] = Art(row, "Focus", "Menu/BarChoice", 0, 0, 340, 48);
                var key = Label(row, "Key", 18, 0, 30, 48, 18, Brass);
                key.alignment = TextAnchor.MiddleCenter;
                key.text = (index + 1).ToString();
                if (order)
                {
                    var art = StoryIntroView.Drinks[i].Art;
                    v.Icons[i] = Art(row, art, "Menu/Drink" + art, 88, 3, 35, 42);
                }
                var label = Label(row, "ChoiceText", order ? 141 : 56, 0, order ? 150 : 244, 48,
                    order ? 24 : 20, Cream, true);
                label.alignment = TextAnchor.MiddleLeft;
                if (order) label.text = StoryIntroView.Drinks[i].Name;
                else v.Answers[index] = label;
                row.gameObject.SetActive(false);
            }
            var film = Art(room, "LessonB", null, 0, 0, Width, Height);
            film.enabled = false;
            v.Lesson = film.gameObject.AddComponent<StoryLesson>();
            var controls = Label(film.transform, "LessonControls", 634, 561, 400, 36, 17, Cream);
            controls.text = "SPACE  건너뛰기    /    ESC  설정";
            controls.alignment = TextAnchor.MiddleRight;
            controls.enabled = false;
            v.Lesson.Controls = controls;
            v.Fade = Box(room, "OrderFade", 0, 0, Width, Height).gameObject.AddComponent<Image>();
            v.Fade.color = Color.clear;
            v.Fade.raycastTarget = false;

            var opening = Group(v.transform, "OpeningScreen");
            v.Opening = opening.gameObject;
            Art(opening, "OpeningImage", "Opening/spr_story_opening", 0, 0, Width, Height);
            var rail = Box(opening, "StartRail", 54, 560, 486, 128);
            rail.gameObject.AddComponent<TavernDialogueFrame>();
            var guest = Label(rail, "Guest", 26, 15, 434, 26, 18, Brass, true);
            guest.text = "플레이어";
            v.Acceptance = Label(rail, "Acceptance", 26, 44, 434, 36, 24, Cream);
            v.Prompt = Label(rail, "StartPrompt", 26, 86, 434, 26, 16, Brass);
            v.Prompt.alignment = TextAnchor.MiddleRight;
            v.Prompt.text = "ESC  설정      클릭  /  ENTER    경기 시작";
            v.Opening.SetActive(false);
        }

        static Transform Group(Transform parent, string name)
        {
            var r = Box(parent, name, 0, 0, Width, Height);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            return r;
        }

        static RawImage Art(Transform parent, string name, string path, float x, float y, float w, float h)
        {
            var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
            if (path != null) image.texture = Resources.Load<Texture2D>("GameArt/" + path);
            image.raycastTarget = false;
            return image;
        }

        static Text Label(Transform parent, string name, float x, float y, float w, float h, int size,
            Color color, bool bold = false)
        {
            var text = Box(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            GameUiFonts.Apply(text, bold);
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
    }
}
