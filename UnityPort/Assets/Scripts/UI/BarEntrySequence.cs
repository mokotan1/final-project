using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.UI;
using static CushionChallenge.UI.GameMakerMenuUiRect;

namespace CushionChallenge.UI
{
    // The street and the seated view use the actual menu layers. The viewport
    // clips camera movement to the same letterbox as the rest of the game.
    internal sealed class BarEntrySequence
    {
        const float PushTime = 1.68f, BlackTime = 2.66f, BellTime = 2.8f;
        const float InsideTime = 3.04f, SeatTime = 4.19f, EndTime = 5.18f;

        readonly GameMakerMainMenuView _view;
        readonly RectTransform _viewport, _street, _room, _stool, _counter, _floor;
        readonly BarDoorGraphic _door;
        readonly RectTransform _windowRoom, _windowFloor;
        readonly RawImage _windowReflection;
        readonly Image _fade;
        float _time;
        public bool FirstVisit { get; }

        public static RectTransform AddCounter(Transform room) =>
            Art(room, "BarCounter", Resources.Load<Texture2D>("GameArt/Menu/BarCounter"),
                0, 473, Width, 248).rectTransform;

        public BarEntrySequence(GameMakerMainMenuView view, RectTransform room, RectTransform counter, bool firstVisit)
        {
            _view = view;
            _room = room;
            _counter = counter;
            // BACK reuses the room. Choose its backdrop and destination together on each entry.
            FirstVisit = firstVisit;
            if (FirstVisit) StoryIntroUiBuilder.AddRiverWindow(_room);
            _viewport = Box(view.titleViewRoot.transform.parent, "BarEntry", 0, 0, Width, Height);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _street = Box(_viewport, "Street", 0, 0, Width, Height);
            view.sharedBackgroundRoot.transform.SetParent(_street, false);

            // Extend the lit timber jamb beyond the right edge during the turn.
            var night = view.menuBackground.sprite.texture;
            Art(_street, "Jamb", night, 1280, 0, 76, Height).uvRect = Crop(1069, 0, -65, Height);
            var interior = view.modeSelectBg.sprite.texture;
            // See the same room and bartender through the opening, farther back
            // than the door. The reveal and the walk-in share a single rig.
            var opening = Box(_street, "ThroughDoor", 1164, 356, 100, 312);
            opening.gameObject.AddComponent<RectMask2D>();
            var doorArt = Resources.Load<Texture2D>("GameArt/Menu/BarDoor");
            var ceiling = Art(opening, "Rafters", doorArt, 0, 0, 100, 104);
            ceiling.uvRect = DoorCrop(245, 364, 200, 112);
            (_windowRoom, _windowFloor, _windowReflection) = AddSideWindow(_street, doorArt, interior);
            var floor = Art(opening, "Floorboards", doorArt, 0, 0, 100, 154);
            floor.uvRect = DoorCrop(245, 476, 200, 154);
            _floor = floor.rectTransform;
            _room.SetParent(opening, false);
            _door = Box(_street, "RightDoor", 0, 0, Width, Height).gameObject.AddComponent<BarDoorGraphic>();
            _door.Bind(doorArt);
            // The chair back passes beneath the eye before the counter fills the foreground.
            var seats = Art(_room, "Stools", interior, 0, 474, Width, 246);
            seats.uvRect = Crop(0, 474, Width, 246);
            _stool = seats.rectTransform;

            _fade = Box(_viewport, "EntryFade", 0, 0, Width, Height).gameObject.AddComponent<Image>();
            // The viewport's soft, one-pixel clip edge must not leak through the blackout.
            _fade.maskable = false;
            _fade.RecalculateClipping();
            _fade.raycastTarget = false;
            _fade.color = Color.clear;
            Approach();
        }

        static (RectTransform room, RectTransform floor, RawImage glass) AddSideWindow(
            Transform street, Texture doorArt, Texture interior)
        {
            // The fixed pane looks into the next bay of the same bar. Use the
            // room art at the door's depth instead of enlarging the title pixels.
            var window = Box(street, "SideWindow", 1076, 356, 88, 304);
            var pane = Box(window, "ThroughWindow", 8, 0, 74, 189);
            pane.gameObject.AddComponent<RectMask2D>();
            Art(pane, "Rafters", doorArt, 0, 0, 74, 104).uvRect = DoorCrop(445, 364, -148, 112);
            var floor = Art(pane, "Floorboards", doorArt, 0, 0, 74, 154);
            floor.uvRect = DoorCrop(445, 476, -148, 154);
            var shelves = Art(pane, "Shelves", interior, 0, 0, 606, Height);
            shelves.uvRect = Crop(0, 0, 606, Height);
            // Pin both views to the centre post as the camera moves through the door.
            shelves.rectTransform.anchorMin = shelves.rectTransform.anchorMax =
                shelves.rectTransform.pivot = Vector2.one;
            // Only the moulding and the recessed wood panel, without the
            // handle, latch or hinges of the moving door.
            Art(window, "LeftPost", doorArt, 0, 0, 7, 304).uvRect = DoorCrop(2, 0, 14, 208);
            Art(window, "RightPost", doorArt, 83, 0, 5, 304).uvRect = DoorCrop(12, 0, -10, 208);
            Art(window, "Frame", doorArt, 7, 0, 76, 304).uvRect = DoorCrop(28, 0, 152, 608);
            var glass = Art(window, "WindowReflection", doorArt, 9, 12, 72, 175);
            glass.color = new Color(1, 1, 1, .72f);
            return (shelves.rectTransform, floor.rectTransform, glass);
        }

        public bool Advance(float delta, bool skip)
        {
            float previous = _time;
            _time += Mathf.Clamp(delta, 0, .1f);
            // Ignore the second edge of a double click. Never pass a skip to START.
            if ((skip && _time > .3f) || _time >= EndTime)
                return true;

            if (_time < BlackTime) Approach();
            else if (previous < BlackTime)
            {
                PortMusic.Select(PortMusic.Bar);
                _room.SetParent(_viewport, false);
                _fade.transform.SetAsLastSibling();
                _street.gameObject.SetActive(false);
            }
            if (_time >= InsideTime) TakeSeat();
            float black = Ease(2.26f, BlackTime) - Ease(InsideTime, 3.59f);
            _fade.color = new Color(0, 0, 0, black);
            if (previous < PushTime && _time >= PushTime) PortAudio.PlaySfx("snd_bar_latch", .55f);
            if (previous < BellTime && _time >= BellTime) PortAudio.PlaySfx("snd_bar_bell", .42f);
            if (previous < SeatTime && _time >= SeatTime) PortAudio.PlaySfx("snd_bar_seat", .34f);
            return false;
        }

        void Approach()
        {
            float walk = Ease(0, 1.74f), step = Ease(1.97f, BlackTime);
            float sway = Mathf.Sin(walk * Mathf.PI);
            float zoom = 1 + 3.45f * walk + 4.75f * step;
            float cx = 1280 - 640 / zoom + 59 * Ease(.87f, 1.62f) - 64 * step;
            float cy = 360 + 114 * walk + 6 * step;
            Vector2 origin = new(640 - cx * zoom, 360 - cy * zoom + 7 * sway * Mathf.Sin(_time * 15));
            _street.anchoredPosition = new Vector2(origin.x, -origin.y);
            _street.localScale = Vector3.one * zoom;

            float swing = Ease(1.72f, 2.43f);
            _door.Push(swing, walk, step);
            // Distant shelves grow more slowly than the nearby doorposts.
            // Keep the bartender's eye line steady while crossing the threshold.
            float farScale = .145f - .011f * walk - .035f * step;
            _room.localScale = Vector3.one * farScale;
            _room.anchoredPosition = new Vector2(0, 245 * farScale - 110);
            _windowRoom.localScale = _room.localScale;
            _windowRoom.anchoredPosition = _room.anchoredPosition;
            _windowReflection.uvRect = DoorCrop(298 + Mathf.Round(36 * walk + 18 * step), 0, 144, 350);
            // Keep the dark baseboard directly under the stool legs.
            float floorY = (Height - 245) * farScale + 109;
            _floor.anchoredPosition = new Vector2(0, -floorY);
            _floor.sizeDelta = new Vector2(100, 312 - floorY);
            _windowFloor.anchoredPosition = _floor.anchoredPosition;
            _windowFloor.sizeDelta = new Vector2(74, _floor.sizeDelta.y);
        }

        void TakeSeat()
        {
            float walk = Ease(InsideTime, 4.23f);
            float sit = Ease(4.15f, 4.79f), settle = Ease(4.79f, 5.1f);
            float zoom = 1.12f + .34f * walk - .46f * sit + .025f * (sit - settle);
            float bob = 6 * Mathf.Sin(walk * Mathf.PI) * Mathf.Sin(_time * 16);
            float left = (-138 + 115 * walk) * (1 - sit);
            float top = (34 + 98 * walk + bob) * (1 - sit) + 12 * (sit - settle);
            _room.anchoredPosition = new Vector2(left, top);
            _room.localScale = Vector3.one * zoom;

            float slide = Ease(3.84f, 4.55f);
            float scale = 1 + .7f * slide;
            _stool.anchoredPosition = new Vector2(359 - 359 * scale - 45 * slide, -474 - 266 * slide);
            _stool.localScale = Vector3.one * scale;
            _counter.localScale = new Vector3(1, 1 + .35f * (1 - Ease(3.84f, 4.64f)), 1);
        }

        public void OpenStory()
        {
            // Keep the seated frame above the incoming dialogue for a short dissolve.
            // A skip before reaching the counter goes straight to the first line.
            if (_time >= 4.8f)
                BarStoryDissolve.Hold(_viewport);
        }

        public void ShowModes()
        {
            var background = _view.sharedBackgroundRoot.transform;
            background.SetParent(_viewport.parent, false);
            background.SetAsFirstSibling();
            _stool.SetParent(_viewport, false);
            _room.SetParent(_view.modeSelectRoot.transform, false);
            _room.SetAsFirstSibling();
            _room.anchoredPosition = Vector2.zero;
            _room.localScale = _counter.localScale = Vector3.one;
            _room.gameObject.SetActive(true);
            _viewport.gameObject.SetActive(false);
            Object.Destroy(_viewport.gameObject);
        }

        float Ease(float start, float end) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, _time));

        static Rect Crop(float x, float y, float w, float h) =>
            new(x / Width, 1 - (y + h) / Height, w / Width, h / Height);

        static Rect DoorCrop(float x, float y, float w, float h) =>
            new(x / 512, 1 - (y + h) / 640, w / 512, h / 640);

        static RawImage Art(Transform parent, string name, Texture texture, float x, float y, float w, float h)
        {
            var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }
    }
}
