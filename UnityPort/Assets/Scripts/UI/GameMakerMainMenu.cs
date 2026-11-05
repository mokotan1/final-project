using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.UI
{
    /// <summary>obj_menu Create_0 / Step_0 / Draw_64 at GMS GUI coordinates.</summary>
    public class GameMakerMainMenu : MonoBehaviour
    {
        const float MenuX = 500f;
        static readonly Color Brass = new(211f / 255f, 169f / 255f, 78f / 255f);
        static readonly Color Cream = new(236f / 255f, 231f / 255f, 204f / 255f);
        static readonly Color Muted = new(164f / 255f, 188f / 255f, 173f / 255f);
        static readonly Color Panel = new(16f / 255f, 79f / 255f, 58f / 255f);
        static readonly Color Charcoal = new(39f / 255f, 47f / 255f, 43f / 255f);

        readonly GameMakerUiPressTracker _press = new();

        int _view;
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

        void Update()
        {
            if (_inputLock > 0)
            {
                _inputLock--;
                return;
            }

            var action = _press.PressTick();
            if (action != "")
                HandleUiAction(action);

            if (_press.PressFrames > 0)
                return;

            if (_storyOpening)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    _storyOpening = false;
                else if (WasConfirmPressed())
                    StartStoryGame();
                return;
            }

            var gui = GameMakerUiLayout.GuiMouse();
            var cx = GameConstants.TargetWidth * 0.5f;

            if (_view == 1)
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
                else if (_view == 1)
                    _view = 0;
                return;
            }

            if (_settingsOpen)
            {
                UpdateSettingsInput(gui, cx);
                return;
            }

            _hoverPlay = HitRect(MenuX - 100f, 465f, MenuX + 100f, 515f, gui);
            _hoverSettings = HitRect(MenuX - 100f, 535f, MenuX + 100f, 585f, gui);
            _hoverQuit = HitRect(MenuX - 100f, 605f, MenuX + 100f, 655f, gui);

            if (_view == 0)
            {
                if (Mouse.current?.leftButton.wasPressedThisFrame == true)
                {
                    if (_hoverPlay)
                        _view = 1;
                    else if (_hoverSettings)
                        _settingsOpen = true;
                    else if (_hoverQuit)
                        QuitGame();
                }

                if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
                    _view = 1;
                if (Keyboard.current?.sKey.wasPressedThisFrame == true)
                    _settingsOpen = true;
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
        }

        void OnGUI()
        {
            using (GameMakerGuiMatrix.Begin(out _))
            {
                if (_storyOpening)
                    DrawStoryOpening();
                else
                    DrawMainLayers();

                if (_view == 0 && !_storyOpening)
                    DrawTitleMenu();
                if (_view == 1 && !_storyOpening)
                    DrawModeSelect();

                if (_settingsOpen)
                    DrawSettingsOverlay();
            }
        }

        void DrawMainLayers()
        {
            GameMakerGuiSprites.DrawExt(Load("GameArt/Menu/spr_menu_background"), 0f, 0f, 1f, 1f, Color.white);

            var nightT = Time.realtimeSinceStartup * 0.001f;
            var starA = 0.35f + 0.4f * (0.5f + 0.5f * Mathf.Sin(nightT * 2.1f));
            DrawGlowPart("GameArt/Menu/spr_menu_stars_glow", 0, 0, 640, 720, 0, 0, starA);
            DrawGlowPart("GameArt/Menu/spr_menu_stars_glow", 640, 0, 640, 720, 640, 0,
                0.35f + 0.4f * (0.5f + 0.5f * Mathf.Sin(nightT * 1.6f + 1.9f)));
            DrawGlowPart("GameArt/Menu/spr_menu_windows_glow", 0, 0, 640, 720, 0, 0,
                0.35f + 0.5f * (0.5f + 0.5f * Mathf.Sin(nightT * 0.9f + 0.7f)));
            DrawGlowPart("GameArt/Menu/spr_menu_windows_glow", 640, 0, 640, 720, 640, 0,
                0.35f + 0.5f * (0.5f + 0.5f * Mathf.Sin(nightT * 1.2f + 2.4f)));

            var neonTick = Mathf.FloorToInt(nightT * 14f) % 71;
            var neonA = 0.95f;
            if (neonTick is 11 or 13 or 14)
                neonA = 0.08f;
            else if (neonTick is 12 or 15)
                neonA = 0.48f;
            GameMakerGuiSprites.DrawExt(Load("GameArt/Menu/spr_menu_neon_glow"), 0f, 0f, 1f, 1f,
                new Color(1f, 1f, 1f, neonA));
        }

        void DrawTitleMenu()
        {
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX + 3f, 118f, "CUSHION", 5, Color.black, true);
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX, 115f, "CUSHION", 5, Cream, true);
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX + 2f, 172f, "CHALLENGE", 3, Color.black);
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX, 170f, "CHALLENGE", 3, Brass);
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX + 1f, 210f, "각도의 승부", 2, Color.black);
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX, 209f, "각도의 승부", 2, new Color(205f / 255f, 207f / 255f, 187f / 255f));

            DrawTitleRow("시작", 490f, _hoverPlay);
            DrawTitleRow("설정", 560f, _hoverSettings);
            DrawTitleRow("종료", 630f, _hoverQuit);
        }

        void DrawTitleRow(string label, float y, bool hover)
        {
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX + 2f, y, label, 3, Color.black);
            GameMakerPixelTextGui.DrawMenuTextCentered(MenuX, y - 2f, label, 3, hover ? Brass : Cream);
        }

        void DrawModeSelect()
        {
            GameMakerGuiSprites.DrawExt(Load("GameArt/Menu/spr_mode_select_bg"), 0f, 0f, 1f, 1f, Color.white);

            var idleFrame = _idleTick >= 60 ? (_idleTick >= 65 ? 2 : 1) : 0;
            var idle = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_bar_idle", idleFrame);
            if (idle != null)
                GameMakerGuiSprites.DrawExt(idle, 300f, 500f, 0.8f, 0.8f, Color.white);

            if (_talkTick >= 0)
            {
                var talkPose = new[] { 2, 3, 2, 4, 2, 5 };
                var talkFrame = talkPose[Mathf.Min(5, _talkTick / 12)];
                var talk = GameMakerGuiSprites.LoadFrame("GameArt/Opening/spr_assistant_desk_talk", talkFrame);
                if (talk != null)
                {
                    GameMakerGuiSprites.DrawPartExt(talk, new Rect(238f, 208f, 32f, 27f),
                        300f + (238f - 256f) * 0.8f + 2f, 500f + (208f - 512f) * 0.8f + 4f, 0.8f, 0.8f, Color.white);
                }
            }

            var bg = Load("GameArt/Menu/spr_mode_select_bg");
            if (bg != null)
                GameMakerGuiSprites.DrawPartExt(bg, new Rect(0f, 500f, 700f, 220f), 0f, 500f, 1f, 1f, Color.white);

            var endlessSelected = !_selectedStory && _selectedMode == GameModeKind.Endless;
            DrawModeButton("STORY", 695f, 90f, true, _selectedStory,
                _press.IsPressed("story") ? GameMakerUiButtonState.Pressed
                : _selectedStory ? GameMakerUiButtonState.Selected
                : GameMakerUiButton.Resolve(_hoverStory, false));
            DrawModeButton("ENDLESS", 695f, 197f, true, endlessSelected,
                _press.IsPressed("endless") ? GameMakerUiButtonState.Pressed
                : endlessSelected ? GameMakerUiButtonState.Selected
                : GameMakerUiButton.Resolve(_hoverEndless, false));
            DrawModeButton("CLASSIC", 695f, 304f, true, !_selectedStory && _selectedMode == GameModeKind.Classic,
                _press.IsPressed("classic") ? GameMakerUiButtonState.Pressed
                : !_selectedStory && _selectedMode == GameModeKind.Classic ? GameMakerUiButtonState.Selected
                : GameMakerUiButton.Resolve(_hoverClassic, false));

            DrawInfoPanel();
            DrawModeButton("BACK", 20f, 590f, true, false,
                GameMakerUiButton.Resolve(_hoverBack, _press.IsPressed("back")), GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);
            DrawModeButton("START", 780f, 590f, true, false,
                GameMakerUiButton.Resolve(_hoverStart, _press.IsPressed("start")), GameMakerUiButton.MediumW, GameMakerUiButton.MediumH);
        }

        void DrawInfoPanel()
        {
            GameMakerPixelTextGui.DrawSolidRect(600f, 551f, 647f, 560f, Color.black);
            GameMakerPixelTextGui.DrawSolidRect(632f, 411f, 1242f, 563f, Color.black);
            GameMakerPixelTextGui.DrawSolidRect(607f, 548f, 643f, 554f, Brass);
            GameMakerPixelTextGui.DrawSolidRect(636f, 407f, 1236f, 557f, Brass);
            GameMakerPixelTextGui.DrawSolidRect(620f, 544f, 651f, 548f, new Color(5f / 255f, 48f / 255f, 45f / 255f));
            GameMakerPixelTextGui.DrawSolidRect(643f, 414f, 1229f, 550f, new Color(5f / 255f, 48f / 255f, 45f / 255f));
            GameMakerPixelTextGui.DrawSolidRect(654f, 424f, 1218f, 428f, new Color(25f / 255f, 113f / 255f, 93f / 255f));

            var modeTitle = _selectedStory ? "스토리"
                : _selectedMode == GameModeKind.Endless ? "무한" : "클래식";
            var modeBody = _selectedStory ? "술값 내기로 이야기를 시작해요."
                : _selectedMode == GameModeKind.Endless ? "아이템을 모아 최고 기록에 도전해요."
                : "순수한 샷. 파울 한도 4.";
            GameMakerPixelTextGui.DrawMenuTextCentered(940f, 454f, modeTitle, 2, Brass);
            GameMakerPixelTextGui.DrawMenuTextCentered(940f, 495f, modeBody, 2, Cream);
            GameMakerPixelTextGui.DrawMenuTextCentered(1090f, 540f, "ESC: 메뉴", 1, Muted);
        }

        void DrawStoryOpening()
        {
            GameMakerGuiSprites.DrawExt(Load("GameArt/Opening/spr_story_opening"), 0f, 0f, 1f, 1f, Color.white);
            GameMakerPixelTextGui.DrawSolidRect(18f, 660f, 410f, 708f, new Color(0f, 0f, 0f, 0.75f));
            GameMakerPixelTextGui.DrawScaled(32f, 676f, "클릭 / ENTER: 시작", 1f, Cream);
            var promptAlpha = 0.15f + 0.85f * (0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 6f));
            var cx = GameConstants.TargetWidth * 0.5f;
            GameMakerPixelTextGui.DrawMenuTextCentered(cx + 2f, 674f, "시작하려면 클릭하세요", 2, new Color(0f, 0f, 0f, promptAlpha));
            GameMakerPixelTextGui.DrawMenuTextCentered(cx, 672f, "시작하려면 클릭하세요", 2, new Color(Cream.r, Cream.g, Cream.b, promptAlpha));
        }

        void DrawSettingsOverlay()
        {
            var on = PortSaveStore.AudioVolumePercent > 0;
            var settingsSprite = Load(on ? "GameArt/Menu/spr_menu_settings_on" : "GameArt/Menu/spr_menu_settings_off");
            GameMakerGuiSprites.DrawExt(settingsSprite, 0f, 0f, 1f, 1f, Color.white);
            DrawSettingsPanel(GameConstants.TargetWidth * 0.5f);
        }

        void DrawSettingsPanel(float cx)
        {
            GameMakerPixelTextGui.DrawSolidRect(cx - 290f, 145f, cx + 290f, 605f, Panel);
            GameMakerPixelTextGui.DrawOutlineRect(cx - 278f, 157f, cx + 278f, 593f, Brass);
            GameMakerPixelTextGui.DrawMenuTextCentered(cx, 218f, "설정", 2, Brass);
            GameMakerPixelTextGui.DrawMenuTextCentered(cx, 274f, "음량", 2, Muted);

            var volume = PortSaveStore.AudioVolumePercent / 100f;
            var barL = cx - 240f;
            var barR = cx + 240f;
            GameMakerPixelTextGui.DrawSolidRect(barL, 320f, barR, 344f, Charcoal);
            GameMakerPixelTextGui.DrawSolidRect(barL, 320f, barL + (barR - barL) * volume, 344f, Brass);
            GameMakerPixelTextGui.DrawSolidRect(barL + (barR - barL) * volume - 8f, 312f,
                barL + (barR - barL) * volume + 8f, 352f, Cream);
            GameMakerPixelTextGui.DrawMenuTextCentered(cx, 378f, Mathf.RoundToInt(volume * 100f) + "%", 2, Brass);

            var primary = SettingsPrimaryRect(cx);
            GameMakerUiButton.Draw("완료", primary.x, primary.y, primary.width, primary.height, true,
                GameMakerUiButton.Resolve(_hoverSettingsDone, _press.IsPressed("done")));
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
                    _view = 0;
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

        static void DrawModeButton(string label, float x, float y, bool dark, bool selected, GameMakerUiButtonState state,
            float w = GameMakerUiButton.LargeW, float h = GameMakerUiButton.LargeH)
        {
            if (selected && state == GameMakerUiButtonState.Idle)
                state = GameMakerUiButtonState.Selected;
            GameMakerUiButton.Draw(label, x, y, w, h, dark, state);
        }

        static void DrawGlowPart(string path, float partX, float partY, float partW, float partH, float drawX, float drawY,
            float alpha)
        {
            var sprite = GameMakerGuiSprites.LoadPartCanvas(path);
            if (sprite == null)
                return;
            GameMakerGuiSprites.DrawPartExt(sprite, new Rect(partX, partY, partW, partH), drawX, drawY, 1f, 1f,
                new Color(1f, 1f, 1f, alpha));
        }

        static Sprite Load(string resourcesPath) => GameMakerGuiSprites.LoadFrame(resourcesPath, 0);

        public void TestShowTitleView()
        {
            _view = 0;
            _storyOpening = false;
            _settingsOpen = false;
        }

        public void TestShowModeSelectView()
        {
            _view = 1;
            _storyOpening = false;
            _settingsOpen = false;
        }

        /// <summary>PlayMode tests: jump to mode select and confirm START.</summary>
        public void TestLaunchMode(GameModeKind mode)
        {
            _view = 1;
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
        }

        public void TestCloseSettings()
        {
            _settingsOpen = false;
        }

        public void TestAdjustVolume(float guiX, float guiY)
        {
            _settingsOpen = true;
            SetVolumeFromMouse(guiX, GameConstants.TargetWidth * 0.5f - 240f, GameConstants.TargetWidth * 0.5f + 240f);
        }
    }
}
