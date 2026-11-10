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

        int _viewIndex;
        bool _storyOpening;
        bool _settingsOpen;
        bool _settingsDragging;
        GameModeKind _selectedMode = GameModeKind.Endless;
        bool _selectedStory;
        int _idleTick;
        int _talkTick = -1;
        int _inputLock = 20;

        bool _hoverPlay;
        bool _hoverSettings;
        bool _hoverQuit;
        bool _hoverStory;
        bool _hoverEndless;
        bool _hoverClassic;
        bool _hoverStart;
        bool _hoverBack;
        bool _hoverSettingsDone;

        public bool SettingsOpen => _settingsOpen;

        void Awake()
        {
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
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    _storyOpening = false;
                else if (WasConfirmPressed())
                    StartStoryGame();
                RefreshVisuals();
                return;
            }

            var gui = GameMakerUiLayout.GuiMouse();

            if (_viewIndex == 1)
            {
                _idleTick = (_idleTick + 1) % 161;
                if (_talkTick >= 0)
                {
                    _talkTick++;
                    if (_talkTick >= 72)
                        _talkTick = -1;
                }
            }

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
                UpdateSettingsInput(gui, GameConstants.TargetWidth * 0.5f);
                RefreshVisuals();
                return;
            }

            _hoverPlay = HitRect(MenuX - 100f, 465f, MenuX + 100f, 515f, gui);
            _hoverSettings = HitRect(MenuX - 100f, 535f, MenuX + 100f, 585f, gui);
            _hoverQuit = HitRect(MenuX - 100f, 605f, MenuX + 100f, 655f, gui);

            if (_viewIndex == 0)
            {
                if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                {
                    if (_hoverPlay)
                        _viewIndex = 1;
                    else if (_hoverSettings)
                        _settingsOpen = true;
                    else if (_hoverQuit)
                        QuitGame();
                }

                if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
                    _viewIndex = 1;
                if (Keyboard.current?.sKey.wasPressedThisFrame == true)
                    _settingsOpen = true;
                RefreshVisuals();
                return;
            }

            _hoverStory = HitRect(695f, 90f, 1076f, 190f, gui);
            _hoverEndless = HitRect(695f, 197f, 1076f, 297f, gui);
            _hoverClassic = HitRect(695f, 304f, 1076f, 404f, gui);
            _hoverStart = HitRect(780f, 590f, 1066f, 675f, gui);
            _hoverBack = HitRect(20f, 590f, 306f, 675f, gui);

            HandleModeSelectKeyboard();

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

            if (v.sharedBackgroundRoot != null)
                v.sharedBackgroundRoot.SetActive(!showStory);
            if (v.titleViewRoot != null)
                v.titleViewRoot.SetActive(showTitle);
            if (v.modeSelectRoot != null)
                v.modeSelectRoot.SetActive(showMode);
            if (v.storyOpeningRoot != null)
                v.storyOpeningRoot.SetActive(showStory);
            if (v.settingsRoot != null)
                v.settingsRoot.SetActive(_settingsOpen);

            if (!showStory && (showTitle || showMode))
                RefreshBackgroundLayers();

            if (showTitle)
                RefreshTitleRows();
            if (showMode)
                RefreshModeSelect();
            if (showStory)
                RefreshStoryOpening();
            if (_settingsOpen)
                RefreshSettings();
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

        void RefreshModeSelect()
        {
            var idleFrame = _idleTick >= 60 ? (_idleTick >= 65 ? 2 : 1) : 0;
            if (_view.bartenderIdle != null)
            {
                var sprite = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_bar_idle", idleFrame);
                if (sprite != null)
                    _view.bartenderIdle.sprite = sprite;
            }

            if (_view.bartenderTalk != null)
            {
                var talking = _talkTick >= 0;
                _view.bartenderTalk.gameObject.SetActive(talking);
                if (talking)
                {
                    var talkPose = new[] { 2, 3, 2, 4, 2, 5 };
                    var talkFrame = talkPose[Mathf.Min(5, _talkTick / 12)];
                    var talkCanvas = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_desk_talk", talkFrame);
                    _view.bartenderTalk.Setup(talkCanvas, new Rect(238f, 208f, 32f, 27f),
                        300f + (238f - 256f) * 0.8f + 2f, 500f + (208f - 512f) * 0.8f + 4f, 0.8f, 0.8f);
                }
            }

            var endlessSelected = !_selectedStory && _selectedMode == GameModeKind.Endless;
            ApplyModeButton(_view.btnStory, "story", _selectedStory, _hoverStory);
            ApplyModeButton(_view.btnEndless, "endless", endlessSelected, _hoverEndless);
            ApplyModeButton(_view.btnClassic, "classic", !_selectedStory && _selectedMode == GameModeKind.Classic, _hoverClassic);
            ApplyModeButton(_view.btnBack, "back", false, _hoverBack, GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);
            ApplyModeButton(_view.btnStart, "start", false, _hoverStart, GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);

            if (_view.infoTitle != null)
                _view.infoTitle.text = _selectedStory ? "스토리"
                    : _selectedMode == GameModeKind.Endless ? "무한" : "클래식";
            if (_view.infoBody != null)
                _view.infoBody.text = _selectedStory ? "술값 내기로 이야기를 시작해요."
                    : _selectedMode == GameModeKind.Endless ? "아이템을 모아 최고 기록에 도전해요."
                    : "순수한 샷. 파울 한도 4.";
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

        void RefreshSettings()
        {
            var on = PortSaveStore.AudioVolumePercent > 0;
            if (_view.settingsArtOn != null)
                _view.settingsArtOn.enabled = on;
            if (_view.settingsArtOff != null)
                _view.settingsArtOff.enabled = !on;

            var cx = GameConstants.TargetWidth * 0.5f;
            var volume = PortSaveStore.AudioVolumePercent / 100f;
            var barL = cx - 240f;
            var barR = cx + 240f;
            if (_view.settingsBarFill != null)
            {
                var w = (barR - barL) * volume;
                GameMakerMenuUiRect.Place(_view.settingsBarFill.rectTransform, barL, 320f, w, 24f);
            }

            if (_view.settingsBarThumb != null)
            {
                var thumbX = barL + (barR - barL) * volume - 8f;
                GameMakerMenuUiRect.Place(_view.settingsBarThumb.rectTransform, thumbX, 312f, 16f, 40f);
            }

            if (_view.settingsPercent != null)
                _view.settingsPercent.text = Mathf.RoundToInt(volume * 100f) + "%";

            ApplyModeButton(_view.btnSettingsDone, "done", false, _hoverSettingsDone, GameMakerUiButton.SmallW, GameMakerUiButton.SmallH);
        }

        void HandleUiAction(string action)
        {
            switch (action)
            {
                case "done":
                    _settingsOpen = false;
                    break;
                case "story":
                    _selectedStory = true;
                    _talkTick = 0;
                    break;
                case "endless":
                    _selectedStory = false;
                    _selectedMode = GameModeKind.Endless;
                    _talkTick = 0;
                    break;
                case "classic":
                    _selectedStory = false;
                    _selectedMode = GameModeKind.Classic;
                    _talkTick = 0;
                    break;
                case "back":
                    _viewIndex = 0;
                    break;
                case "start":
                    if (_selectedStory)
                        _storyOpening = true;
                    else
                        StartModeGame(_selectedMode);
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

        void UpdateSettingsInput(Vector2 gui, float cx)
        {
            var primary = SettingsPrimaryRect(cx);
            _hoverSettingsDone = GameMakerUiButton.Hit(gui.x, gui.y, primary.x, primary.y, primary.width, primary.height);
            var sliderLeft = cx - 240f;
            var sliderRight = cx + 240f;
            const float sliderTop = 320f;
            const float sliderBottom = 368f;

            if (Mouse.current?.leftButton.isPressed == true && _settingsDragging)
                SetVolumeFromMouse(gui.x, sliderLeft, sliderRight);

            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                if (HitRect(sliderLeft - 24f, sliderTop - 18f, sliderRight + 24f, sliderBottom + 18f, gui))
                {
                    _settingsDragging = true;
                    SetVolumeFromMouse(gui.x, sliderLeft, sliderRight);
                }
                else if (_hoverSettingsDone)
                    _press.PressStart("done");
            }

            if (Mouse.current?.leftButton.isPressed != true)
                _settingsDragging = false;
        }

        static Rect SettingsPrimaryRect(float cx) =>
            new(cx - GameMakerUiButton.SmallW * 0.5f, 478f, GameMakerUiButton.SmallW, GameMakerUiButton.SmallH);

        static void SetVolumeFromMouse(float mouseX, float sliderLeft, float sliderRight)
        {
            var t = Mathf.Clamp01((mouseX - sliderLeft) / (sliderRight - sliderLeft));
            PortSaveStore.AudioVolumePercent = Mathf.RoundToInt(t * 100f);
        }

        void StartModeGame(GameModeKind mode)
        {
            SessionRequest.StoryIntroMatch = mode == GameModeKind.StoryFiftyRound && !PortSaveStore.StoryFirstMatchDone;
            SceneFlow.LoadGamePlay(mode);
        }

        void StartStoryGame()
        {
            SessionRequest.StoryIntroMatch = true;
            SceneFlow.LoadGamePlay(GameModeKind.StoryFiftyRound);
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
            if (mode == GameModeKind.StoryFiftyRound)
            {
                StartStoryGame();
                return;
            }

            _selectedStory = false;
            _selectedMode = mode;
            StartModeGame(mode);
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
            _settingsOpen = true;
            SetVolumeFromMouse(guiX, GameConstants.TargetWidth * 0.5f - 240f, GameConstants.TargetWidth * 0.5f + 240f);
            RefreshVisuals();
        }
    }
}
