using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CushionChallenge.UI
{
    /// <summary>obj_menu Step_0 logic; uGUI view toggled by <see cref="GameMakerMainMenuView"/> (no OnGUI).</summary>
    public class GameMakerMainMenu : MonoBehaviour
    {
        const float MenuX = 500f;
        static readonly Color Brass = new(211f / 255f, 169f / 255f, 78f / 255f);
        static readonly Color Cream = new(236f / 255f, 231f / 255f, 204f / 255f);
        static readonly Color Muted = new(164f / 255f, 188f / 255f, 173f / 255f);

        readonly GameMakerUiPressTracker _press = new();

        [SerializeField] GameMakerMainMenuView _view;

        public enum VisitMode
        {
            [InspectorName("저장 기록 따르기")] Saved,
            [InspectorName("첫 플레이 강제")] First,
            [InspectorName("재방문 강제")] Returning
        }

        [Header("첫 게임 플레이 여부")]
        [Tooltip("첫 플레이는 주문과 대화로, 재방문은 모드 선택으로 이어집니다. 강제 설정에서는 방문 기록을 저장하지 않습니다.")]
        [SerializeField] VisitMode _visitMode = VisitMode.Saved;

        int _viewIndex;
        bool _storyOpening;
        bool _settingsOpen;
        SettingsTabs _tabs;
        GameModeKind _selectedMode = GameModeKind.Endless;
        bool _selectedStory;
        CounterBartenderRig _counter;
        RectTransform _room, _counterTop;
        BarEntrySequence _entry;
        SettingsPanel _introSettings;
        bool _explainMode;
        int _inputLock = 20;

        bool _hoverPlay;
        bool _hoverSettings;
        bool _hoverQuit;
        bool _hoverStory;
        bool _hoverEndless;
        bool _hoverClassic;
        bool _hoverStart;
        bool _hoverBack;

        public bool SettingsOpen => _settingsOpen || (_introSettings != null && SettingsPanel.IsOpen);
        bool NeedsStoryIntro => _visitMode switch
        {
            VisitMode.First => true,
            VisitMode.Returning => false,
            _ => !PortSaveStore.StoryIntroSeen && !PortSaveStore.StoryFirstMatchDone
        };

        void Awake()
        {
            PortSaveStore.PreviewVisit = false;
            if (_view == null)
                _view = GetComponentInChildren<GameMakerMainMenuView>(true);
        }

        void Start()
        {
            // Background warmup while the menu is visible (no loading screen).
            MenuPreload.EnsureStarted();
            RefreshVisuals();
        }

        void Update()
        {
            if (_view == null)
                return;

            if (_introSettings != null && _introSettings.BlocksIntro) return;
            if (_entry != null)
            {
                UpdateEntry(Time.deltaTime, WasConfirmPressed());
                return;
            }

            if (_inputLock > 0)
            {
                _inputLock--;
                RefreshVisuals();
                return;
            }

            var action = _press.PressTick();
            if (action != "")
                HandleUiAction(action);

            if (_press.PressFrames > 0)
            {
                RefreshVisuals();
                return;
            }

            if (_storyOpening)
            {
                if (Keyboard.current?.backspaceKey.wasPressedThisFrame == true)
                {
                    _storyOpening = false;
                    _introSettings.enabled = false;
                }
                else if (WasConfirmPressed())
                    StartModeGame(GameModeKind.StoryFiftyRound);
                RefreshVisuals();
                return;
            }

            var gui = GameMakerUiLayout.GuiMouse();

            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (_settingsOpen)
                    _settingsOpen = false;
                else if (_viewIndex == 1)
                    _viewIndex = 0;
                RefreshVisuals();
                return;
            }

            if (_settingsOpen)
            {
                if (_tabs.Tick(gui) == "close") _settingsOpen = false;
                RefreshVisuals();
                return;
            }

            _hoverPlay = HitRect(MenuX - 100f, 465f, MenuX + 100f, 515f, gui);
            _hoverSettings = HitRect(MenuX - 100f, 535f, MenuX + 100f, 585f, gui);
            _hoverQuit = HitRect(MenuX - 100f, 605f, MenuX + 100f, 655f, gui);

            if (_viewIndex == 0)
            {
                bool clicked = Mouse.current?.leftButton.wasPressedThisFrame == true;
                if ((clicked && _hoverPlay) || Keyboard.current?.enterKey.wasPressedThisFrame == true)
                {
                    BeginEntry();
                    return;
                }
                if ((clicked && _hoverSettings) || Keyboard.current?.sKey.wasPressedThisFrame == true)
                    _settingsOpen = true;
                else if (clicked && _hoverQuit)
                    QuitGame();
                RefreshVisuals();
                return;
            }

            _hoverStory = HitRect(695f, 90f, 1076f, 190f, gui);
            _hoverEndless = HitRect(695f, 197f, 1076f, 297f, gui);
            _hoverClassic = HitRect(695f, 304f, 1076f, 404f, gui);
            _hoverStart = _view.btnStart.GuiBounds.Contains(gui);
            _hoverBack = _view.btnBack.GuiBounds.Contains(gui);

            bool wasStory = _selectedStory;
            var previousMode = _selectedMode;
            HandleModeSelectKeyboard();
            if (wasStory != _selectedStory || previousMode != _selectedMode) _explainMode = true;

            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                if (_hoverEndless)
                    _press.PressStart("endless");
                else if (_hoverClassic)
                    _press.PressStart("classic");
                else if (_hoverStory)
                    _press.PressStart("story");
                else if (_hoverStart)
                    _press.PressStart("start");
                else if (_hoverBack)
                    _press.PressStart("back");
            }

            if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
                _press.PressStart("start");

            RefreshVisuals();
        }

        void RefreshVisuals()
        {
            var v = _view;
            var showStory = _storyOpening;
            var showTitle = _viewIndex == 0 && !showStory;
            var showMode = _viewIndex == 1 && !showStory;
            if (v.titleViewRoot != null && v.titleViewRoot.activeSelf != showTitle)
                PortMusic.Select(showTitle ? PortMusic.Street : PortMusic.Bar);

            if (v.sharedBackgroundRoot != null)
                v.sharedBackgroundRoot.SetActive(!showStory);
            if (v.titleViewRoot != null)
                v.titleViewRoot.SetActive(showTitle);
            if (v.modeSelectRoot != null)
                v.modeSelectRoot.SetActive(showMode);
            if (v.storyOpeningRoot != null)
                v.storyOpeningRoot.SetActive(showStory);
            if (v.settingsRoot.activeSelf != _settingsOpen)
            {
                v.settingsRoot.SetActive(_settingsOpen);
                if (_settingsOpen)
                {
                    _tabs ??= new SettingsTabs(v.settingsRoot.transform, false);
                    _tabs.Open();
                }
                else _tabs?.Close();
            }

            if (!showStory && (showTitle || showMode))
                RefreshBackgroundLayers();

            if (showTitle)
                RefreshTitleRows();
            if (showMode)
                RefreshModeSelect();
            if (showStory)
                RefreshStoryOpening();
        }

        void RefreshBackgroundLayers()
        {
            var nightT = Time.realtimeSinceStartup;
            var starA = 0.35f + 0.4f * (0.5f + 0.5f * Mathf.Sin(nightT * 2.1f));
            _view.starsLeft?.SetAlpha(starA);
            _view.starsRight?.SetAlpha(0.35f + 0.4f * (0.5f + 0.5f * Mathf.Sin(nightT * 1.6f + 1.9f)));
            _view.windowsLeft?.SetAlpha(0.35f + 0.5f * (0.5f + 0.5f * Mathf.Sin(nightT * 0.9f + 0.7f)));
            _view.windowsRight?.SetAlpha(0.35f + 0.5f * (0.5f + 0.5f * Mathf.Sin(nightT * 1.2f + 2.4f)));

            var neonTick = Mathf.FloorToInt(nightT * 14f) % 71;
            var neonA = 0.95f;
            if (neonTick is 11 or 13 or 14)
                neonA = 0.08f;
            else if (neonTick is 12 or 15)
                neonA = 0.48f;
            if (_view.neonGlow != null)
            {
                var c = _view.neonGlow.color;
                c.a = neonA;
                _view.neonGlow.color = c;
            }
        }

        void RefreshTitleRows()
        {
            SetRowColors(_view.rowPlay, _view.rowPlayShadow, _hoverPlay);
            SetRowColors(_view.rowSettings, _view.rowSettingsShadow, _hoverSettings);
            SetRowColors(_view.rowQuit, _view.rowQuitShadow, _hoverQuit);
        }

        static void SetRowColors(Text main, Text shadow, bool hover)
        {
            if (main != null)
                main.color = hover ? Brass : Cream;
            if (shadow != null)
                shadow.color = Color.black;
        }

        void BeginEntry()
        {
            EnsureRoom();
            _introSettings = SettingsPanel.ForIntro(transform);
            _view.titleViewRoot.SetActive(false);
            _entry = new BarEntrySequence(_view, _room, _counterTop, NeedsStoryIntro);
        }

        void UpdateEntry(float delta, bool skip)
        {
            if (!_entry.Advance(delta, skip)) return;
            PortMusic.Select(PortMusic.Bar);
            if (_entry.FirstVisit)
            {
                _entry.OpenStory();
                _entry = null;
                OpenIntro();
                return;
            }
            _entry.ShowModes();
            _entry = null;
            _introSettings.enabled = false;
            _viewIndex = 1;
            RefreshVisuals();
        }

        void EnsureRoom()
        {
            if (_room != null) return;
            _room = GameMakerMenuUiRect.Box(_view.modeSelectRoot.transform, "BarRoom", 0, 0, 1280, 720);
            _room.SetAsFirstSibling();
            _view.modeSelectBg.transform.SetParent(_room, false);
            _view.bartenderIdle.gameObject.SetActive(false);
            _view.bartenderTalk.gameObject.SetActive(false);
            _view.modeSelectForeground.gameObject.SetActive(false);
            _counter = StoryIntroUiBuilder.AddCounterScene(_room, out _counterTop);
        }

        void RefreshModeSelect()
        {
            EnsureRoom();

            var endlessSelected = !_selectedStory && _selectedMode == GameModeKind.Endless;
            ApplyModeButton(_view.btnStory, "story", _selectedStory, _hoverStory);
            ApplyModeButton(_view.btnEndless, "endless", endlessSelected, _hoverEndless);
            ApplyModeButton(_view.btnClassic, "classic", !_selectedStory && _selectedMode == GameModeKind.Classic, _hoverClassic);
            ApplyModeButton(_view.btnBack, "back", false, _hoverBack, GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);
            ApplyModeButton(_view.btnStart, "start", false, _hoverStart, GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);

            if (_view.infoTitle != null)
                _view.infoTitle.text = _selectedStory ? "스토리"
                    : _selectedMode == GameModeKind.Endless ? "무한" : "클래식";
            string description = _selectedStory
                    ? (NeedsStoryIntro ? "큐가 필요하시면 빌려 드릴게요." : "술값 걸고 한 판 더 하실래요?")
                    : _selectedMode == GameModeKind.Endless ? "아이템으로 기록 깨 볼까요?"
                    : "흰 공은 네 개까지 나와요.";
            if (_view.infoBody != null) _view.infoBody.text = description;
            if (_explainMode)
            {
                _counter.Speak(description, _selectedStory, endlessSelected);
                _explainMode = false;
            }
        }

        void ApplyModeButton(GameMakerUiButtonGraphic btn, string action, bool selected, bool hover, float w = 0, float h = 0)
        {
            if (btn == null)
                return;
            var state = _press.IsPressed(action) ? GameMakerUiButtonState.Pressed
                : selected ? GameMakerUiButtonState.Selected
                : GameMakerUiButton.Resolve(hover, false);
            if (selected && state == GameMakerUiButtonState.Idle)
                state = GameMakerUiButtonState.Selected;
            btn.Apply(state);
        }

        void RefreshStoryOpening()
        {
            var promptAlpha = 0.15f + 0.85f * (0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 6f));
            if (_view.storyPrompt != null)
            {
                var c = Cream;
                c.a = promptAlpha;
                _view.storyPrompt.color = c;
            }

            if (_view.storyPromptShadow != null)
            {
                var c = Color.black;
                c.a = promptAlpha;
                _view.storyPromptShadow.color = c;
            }
        }

        void HandleUiAction(string action)
        {
            switch (action)
            {
                case "story":
                    _selectedStory = true;
                    _explainMode = true;
                    break;
                case "endless":
                    _selectedStory = false;
                    _selectedMode = GameModeKind.Endless;
                    _explainMode = true;
                    break;
                case "classic":
                    _selectedStory = false;
                    _selectedMode = GameModeKind.Classic;
                    _explainMode = true;
                    break;
                case "back":
                    _viewIndex = 0;
                    break;
                case "start":
                    if (!_selectedStory)
                        StartModeGame(_selectedMode);
                    else if (NeedsStoryIntro)
                        OpenIntro();
                    else
                    {
                        _storyOpening = true;
                        _introSettings = SettingsPanel.ForIntro(transform);
                    }
                    break;
            }
        }

        void HandleModeSelectKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            {
                _selectedStory = false;
                _selectedMode = GameModeKind.Endless;
            }

            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            {
                _selectedStory = false;
                _selectedMode = GameModeKind.Classic;
            }

            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                if (_selectedStory)
                {
                    _selectedStory = false;
                    _selectedMode = GameModeKind.Classic;
                }
                else if (_selectedMode == GameModeKind.Endless)
                    _selectedStory = true;
                else
                    _selectedMode = GameModeKind.Endless;
            }

            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            {
                if (_selectedStory)
                {
                    _selectedStory = false;
                    _selectedMode = GameModeKind.Endless;
                }
                else if (_selectedMode == GameModeKind.Endless)
                    _selectedMode = GameModeKind.Classic;
                else
                    _selectedStory = true;
            }

            if (kb.tKey.wasPressedThisFrame)
                _selectedStory = true;
        }

        void OpenIntro()
        {
            PortSaveStore.PreviewVisit = _visitMode != VisitMode.Saved;
            SceneFlow.LoadStoryIntro();
        }

        void StartModeGame(GameModeKind mode)
        {
            PortSaveStore.PreviewVisit = _visitMode != VisitMode.Saved;
            SessionRequest.StoryIntroMatch = mode == GameModeKind.StoryFiftyRound;
            SceneFlow.LoadGamePlay(mode);
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static bool WasConfirmPressed() =>
            Keyboard.current?.enterKey.wasPressedThisFrame == true
            || Keyboard.current?.spaceKey.wasPressedThisFrame == true
            || Mouse.current?.leftButton.wasPressedThisFrame == true;

        static bool HitRect(float left, float top, float right, float bottom, Vector2 gui) =>
            gui.x >= left && gui.x <= right && gui.y >= top && gui.y <= bottom;

        public void TestShowTitleView()
        {
            _viewIndex = 0;
            _storyOpening = false;
            _settingsOpen = false;
            RefreshVisuals();
        }

        public void TestShowModeSelectView()
        {
            _viewIndex = 1;
            _storyOpening = false;
            _settingsOpen = false;
            RefreshVisuals();
        }

        public void TestLaunchMode(GameModeKind mode)
        {
            _viewIndex = 1;
            _storyOpening = false;
            _settingsOpen = false;
            _selectedStory = mode == GameModeKind.StoryFiftyRound;
            if (!_selectedStory) _selectedMode = mode;
            HandleUiAction("start");
            if (_storyOpening) StartModeGame(GameModeKind.StoryFiftyRound);
        }

        public void TestOpenSettings()
        {
            _settingsOpen = true;
            RefreshVisuals();
        }

        public void TestCloseSettings()
        {
            _settingsOpen = false;
            RefreshVisuals();
        }

        public void TestAdjustVolume(float guiX, float guiY)
        {
            TestOpenSettings();
            _tabs.SetVolume(0, Mathf.RoundToInt((guiX - 400f) * 100f / 480f));
        }
    }
}
