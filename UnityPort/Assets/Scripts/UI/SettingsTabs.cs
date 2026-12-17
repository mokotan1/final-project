using System;
using System.Collections.Generic;
using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static CushionChallenge.UI.GameMakerMenuUiRect;

namespace CushionChallenge.UI
{
    // Both canvases use the same 1280 x 720 top-left coordinates for graphics and input.
    public sealed class SettingsTabs
    {
        const int TrackLeft = 500, TrackWidth = 320;
        static readonly Color Ink = new Color32(4, 21, 24, 255);
        static readonly Color Felt = new Color32(12, 60, 56, 255);
        static readonly Color Seam = new Color32(44, 99, 85, 255);
        static readonly Color Gold = new Color32(239, 189, 89, 255);
        static readonly Color Cream = new Color32(255, 242, 201, 255);
        static readonly Color Mint = new Color32(162, 203, 179, 255);
        static readonly FullScreenMode[] Modes =
            { FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed, FullScreenMode.FullScreenWindow };

        sealed class Control
        {
            public Rect Bounds;
            public SettingsButtonGraphic Face;
            public Text Label;
            public Action Click;
            public bool Selected, Primary;
        }

        readonly Transform _root, _audio, _screen;
        readonly List<Control> _buttons = new();
        readonly List<(Text label, string ko, string en)> _labels = new();
        readonly GameMakerUiPressTracker _exit = new();
        readonly Control _audioTab, _screenTab, _close, _menu, _apply, _syncOn, _syncOff;
        readonly Control[] _modes = new Control[3];
        readonly RectTransform[] _fills = new RectTransform[3], _thumbs = new RectTransform[3];
        readonly Text[] _percent = new Text[3];
        readonly Text _resolution, _hint;
        int _drag = -1;
        bool _display, _sync, _applied;
        FullScreenMode _mode;
        Vector2Int _size;
        List<Vector2Int> _sizes;
        bool Korean => PortSaveStore.LanguageIndex == 0;
        bool Dirty => _mode != PortDisplay.Mode || _size != PortDisplay.Size || _sync != PortDisplay.VSync;

        public SettingsTabs(Transform overlay, bool inGame)
        {
            // Retain the original prefab bindings for editor setup and replace its baked single-volume art.
            foreach (Transform child in overlay) child.gameObject.SetActive(false);
            _root = Box(overlay, "SettingsTabs", 0, 0, 1280, 720);
            Fill(_root, "Dim", 0, 0, 1280, 720, new Color32(2, 11, 18, 184));
            Box(_root, "Frame", 230, 74, 820, 572).gameObject.AddComponent<TavernDialogueFrame>();
            Label(_root, "Heading", "설정", "SETTINGS", 473, 94, 334, 52, 34, Cream);
            foreach (int x in new[] { 418, 742 })
            {
                Fill(_root, "Cue", x, 118, 120, 2, Seam);
                Fill(_root, "Cue tip", x == 418 ? 534 : 742, 116, 4, 6, Gold);
            }
            Button(_root, "Language", "한국어", "English", 872, 103, 124, 36, () =>
            {
                PortSaveStore.LanguageIndex = Korean ? 1 : 0;
                Refresh();
            }, 17);
            _audioTab = Tab("AudioTab", "음향", "Audio", 286, false);
            _screenTab = Tab("DisplayTab", "화면", "Display", 646, true);

            _audio = Box(_root, "AudioPage", 0, 0, 1280, 720);
            Slider(0, "Master", "마스터", "Master");
            Slider(1, "Effects", "효과음", "Effects");
            Slider(2, "Music", "BGM", "BGM");
            _screen = Box(_root, "DisplayPage", 0, 0, 1280, 720);
            Row(_screen, "Mode", "화면 모드", "Mode", 0);
            _modes[0] = Button(_screen, "Fullscreen", "전체화면", "Fullscreen", 440, 252, 170, 50, () => SelectMode(Modes[0]));
            _modes[1] = Button(_screen, "Windowed", "창 모드", "Windowed", 618, 252, 170, 50, () => SelectMode(Modes[1]));
            _modes[2] = Button(_screen, "Borderless", "테두리 없음", "Borderless", 796, 252, 198, 50, () => SelectMode(Modes[2]));
            Row(_screen, "Resolution", "해상도", "Resolution", 1);
            Button(_screen, "Previous", "<", "<", 440, 332, 60, 50, () => Cycle(-1), 26);
            _resolution = Label(_screen, "Size", "", "", 505, 332, 424, 50, 24, Cream);
            Button(_screen, "Next", ">", ">", 934, 332, 60, 50, () => Cycle(1), 26);
            Row(_screen, "VSync", "수직 동기화", "VSync", 2);
            _syncOff = Button(_screen, "Off", "끄기", "Off", 440, 412, 273, 50, () => SetSync(false));
            _syncOn = Button(_screen, "On", "켜기", "On", 721, 412, 273, 50, () => SetSync(true));

            _hint = Label(_root, "Hint", "", "", 268, 482, 744, 36, 17, Mint, false);
            Fill(_root, "Rule", 286, 528, 708, 2, Seam);
            if (inGame)
                _menu = Button(_root, "MainMenu", "메인 메뉴", "Main Menu", 0, 552, 220, 56, () => _exit.PressStart("menu"));
            _close = Button(_root, "Close", inGame ? "계속하기" : "완료", inGame ? "Resume" : "Done",
                0, 552, 220, 56, () => _exit.PressStart("close"));
            _apply = Button(_root, "Apply", "적용", "Apply", 0, 552, 220, 56, Apply);
            _apply.Primary = true;
        }

        Control Tab(string name, string ko, string en, int x, bool screen)
        {
            var tab = Button(_root, name, ko, en, x, 158, 348, 54, () => SelectTab(screen), 23);
            var t = tab.Face.transform;
            Place(tab.Label.rectTransform, 35, 0, 313, 50);
            if (screen)
            {
                Fill(t, "Monitor", 102, 14, 26, 18, Cream);
                Fill(t, "Glass", 105, 17, 20, 12, Ink);
                Fill(t, "Stand", 113, 32, 4, 3, Cream);
                Fill(t, "Base", 107, 35, 16, 2, Cream);
            }
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    int h = i switch { 0 => 8, 1 => 16, 2 => 24, 3 => 12, _ => 18 };
                    Fill(t, "Level", 104 + i * 5, 25 - h / 2, 3, h, Cream);
                }
            }
            return tab;
        }

        static int Center(int index) => 277 + index * 80;

        void Row(Transform page, string name, string ko, string en, int index)
        {
            int y = Center(index);
            Label(page, name, ko, en, 288, y - 25, 150, 50, 22, Cream).alignment = TextAnchor.MiddleLeft;
            if (index < 2) Fill(page, "Divider", 286, y + 39, 708, 2, Felt);
        }

        void Slider(int index, string name, string ko, string en)
        {
            Row(_audio, name, ko, en, index);
            int y = Center(index);
            Button(_audio, name + "Down", "-", "-", 440, y - 22, 44, 44, () => Step(index, -5), 25);
            Button(_audio, name + "Up", "+", "+", 836, y - 22, 44, 44, () => Step(index, 5), 25);
            Fill(_audio, "Track", TrackLeft - 3, y - 10, TrackWidth + 6, 20, Ink);
            Fill(_audio, "Empty", TrackLeft, y - 7, TrackWidth, 14, Seam);
            _fills[index] = Fill(_audio, "Level", TrackLeft, y - 7, 0, 14, Gold).rectTransform;
            for (int i = 1; i < 20; i++)
                Fill(_audio, "Tick", TrackLeft + i * 16 - 1, y - 7, 2, 14, Ink);
            _thumbs[index] = Fill(_audio, name + "Handle", TrackLeft, y - 16, 16, 32, Ink).rectTransform;
            Fill(_thumbs[index], "Grip", 2, 2, 12, 28, Cream);
            Fill(_thumbs[index], "Groove", 7, 9, 2, 14, new Color32(153, 104, 37, 255));
            _percent[index] = Label(_audio, name + "Value", "", "", 889, y - 25, 105, 50, 23, Gold);
            _percent[index].alignment = TextAnchor.MiddleRight;
        }

        static Image Fill(Transform parent, string name, int x, int y, int w, int h, Color color)
        {
            var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        Text Label(Transform parent, string name, string ko, string en, int x, int y, int w, int h,
            int size, Color color, bool bold = true)
        {
            var t = Box(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            GameUiFonts.Apply(t, bold);
            t.fontSize = size;
            t.color = color;
            t.raycastTarget = false;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (ko.Length > 0) _labels.Add((t, ko, en));
            return t;
        }

        Control Button(Transform page, string name, string ko, string en, int x, int y, int w, int h, Action click, int size = 20)
        {
            var frame = Box(page, name, x, y, w, h).gameObject.AddComponent<SettingsButtonGraphic>();
            frame.Style = y == 552 ? SettingsButtonGraphic.Kind.Action :
                y == 158 ? SettingsButtonGraphic.Kind.Tab : w < 80 ? SettingsButtonGraphic.Kind.Key : SettingsButtonGraphic.Kind.Option;
            var button = new Control
            {
                Bounds = new Rect(x, y, w, h), Click = click, Face = frame,
                Label = Label(frame.transform, "Caption", ko, en, 0, 0, w, h - 4, size, Cream)
            };
            _buttons.Add(button);
            return button;
        }

        public void Open()
        {
            _drag = -1;
            _exit.Cancel();
            _applied = false;
            ReadDisplay();
            SelectTab(false);
        }

        public void Close()
        {
            _drag = -1;
            _exit.Cancel();
            PlayerPrefs.Save();
        }

        public string Tick(Vector2 gui)
        {
            string action = _exit.PressTick();
            if (action != "" || _exit.PressFrames > 0) return action;
            var mouse = Mouse.current;
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true) SelectTab(!_display);
            ProcessPointer(gui, mouse?.leftButton.wasPressedThisFrame == true, mouse?.leftButton.isPressed == true);
            return "";
        }

        public void ProcessPointer(Vector2 gui, bool pressed, bool held)
        {
            if (pressed) Press(gui);
            if (_drag >= 0)
            {
                if (held) DragTo(gui.x);
                else
                {
                    PlayerPrefs.Save();
                    if (_drag != 2) PortAudio.PlaySfx("snd_ui_click", 0.7f);
                    _drag = -1;
                }
            }
            Paint(gui);
        }

        void Paint(Vector2 gui)
        {
            foreach (var b in _buttons)
                if (b.Face.gameObject.activeInHierarchy)
                    b.Face.Paint(b.Selected, b.Primary, b.Bounds.Contains(gui),
                        b.Bounds.Contains(gui) && Mouse.current?.leftButton.isPressed == true && _drag < 0);
        }

        public void Press(Vector2 gui)
        {
            foreach (var b in _buttons)
            {
                if (!b.Face.gameObject.activeInHierarchy || !b.Bounds.Contains(gui)) continue;
                b.Click();
                if (_exit.PressFrames == 0) PortAudio.PlaySfx("snd_ui_click", 0.7f);
                return;
            }
            if (_display || gui.x < TrackLeft - 12 || gui.x > TrackLeft + TrackWidth + 12) return;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(gui.y - Center(i)) > 27) continue;
                _drag = i;
                DragTo(gui.x);
                return;
            }
        }

        void SelectTab(bool display)
        {
            _display = display;
            _drag = -1;
            _audioTab.Selected = !display;
            _screenTab.Selected = display;
            _audio.gameObject.SetActive(!display);
            _screen.gameObject.SetActive(display);
            Refresh();
        }

        static int Volume(int i) => i == 0 ? PortSaveStore.AudioVolumePercent :
            i == 1 ? PortSaveStore.SfxVolumePercent : PortSaveStore.BgmVolumePercent;

        void Step(int i, int delta)
        {
            SetVolume(i, Volume(i) + delta);
            PlayerPrefs.Save();
        }

        void DragTo(float x) => SetVolume(_drag, Mathf.RoundToInt((x - TrackLeft) * 100f / TrackWidth));

        public void SetVolume(int i, int value)
        {
            value = Mathf.Clamp(value, 0, 100);
            if (value == Volume(i)) return;
            if (i == 0) PortSaveStore.AudioVolumePercent = value;
            else if (i == 1) PortSaveStore.SfxVolumePercent = value;
            else PortSaveStore.BgmVolumePercent = value;
            RefreshSlider(i);
        }

        void RefreshSlider(int i)
        {
            int value = Volume(i);
            int width = Mathf.RoundToInt(value * TrackWidth / 100f);
            _percent[i].text = value + "%";
            Place(_fills[i], TrackLeft, Center(i) - 7, width, 14);
            Place(_thumbs[i], TrackLeft + width - 8, Center(i) - 16, 16, 32);
        }

        void ReadDisplay()
        {
            _mode = PortDisplay.Mode;
            _size = PortDisplay.Size;
            _sync = PortDisplay.VSync;
            _sizes = PortDisplay.Resolutions(_mode);
            if (!_sizes.Contains(_size)) _sizes.Add(_size);
        }

        void SelectMode(FullScreenMode mode)
        {
            if (mode == _mode) return;
            _mode = mode;
            _sizes = PortDisplay.Resolutions(mode);
            _size = PortDisplay.Closest(_size, _sizes);
            _applied = false;
            Refresh();
        }

        void Cycle(int delta)
        {
            _size = _sizes[(_sizes.IndexOf(_size) + delta + _sizes.Count) % _sizes.Count];
            _applied = false;
            Refresh();
        }

        void SetSync(bool sync)
        {
            _sync = sync;
            _applied = false;
            Refresh();
        }

        void Apply()
        {
            PortDisplay.Apply(_size, _mode, _sync);
            ReadDisplay();
            _applied = true;
            Refresh();
        }

        static void Move(Control button, int x)
        {
            button.Bounds.x = x;
            Place(button.Face.rectTransform, x, button.Bounds.y, button.Bounds.width, button.Bounds.height);
        }

        void Refresh()
        {
            bool ko = Korean;
            foreach (var item in _labels) item.label.text = ko ? item.ko : item.en;
            for (int i = 0; i < 3; i++)
            {
                RefreshSlider(i);
                _modes[i].Selected = _mode == Modes[i];
            }
            _resolution.text = $"{_size.x} x {_size.y}";
            _syncOn.Selected = _sync;
            _syncOff.Selected = !_sync;
            bool dirty = Dirty;
            bool showApply = _display || dirty;
            _apply.Face.gameObject.SetActive(showApply);
            _close.Primary = !showApply;
            int start = 530 - (_menu != null ? 122 : 0) - (showApply ? 122 : 0);
            if (_menu != null) { Move(_menu, start); start += 244; }
            Move(_close, start);
            if (showApply) Move(_apply, start + 244);
            foreach (var b in _buttons)
                b.Label.color = b.Primary ? Ink : b.Selected ? Gold : Cream;
            _hint.color = dirty ? Gold : Mint;
            if (dirty) _close.Label.text = ko ? "취소" : "Cancel";
            if (dirty) _hint.text = ko ? "화면 설정을 저장하려면 적용을 누르세요." : "Apply to save display changes.";
            else if (!_display) _hint.text = ko ? "음량을 조절하면 바로 저장됩니다." : "Volume changes are saved automatically.";
            else if (_applied) _hint.text = ko ? "화면 설정을 저장했습니다." : "Display settings saved.";
            else if (Application.isEditor) _hint.text = ko ? "해상도와 화면 모드는 실행 파일에서 적용됩니다." : "Resolution and mode take effect in the standalone game.";
            else _hint.text = ko ? "화면 설정은 적용을 누르면 변경됩니다." : "Press Apply to change display settings.";
            Paint(GameMakerUiLayout.GuiMouse());
        }
    }
}
