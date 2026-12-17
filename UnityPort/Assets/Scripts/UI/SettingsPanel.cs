using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.UI
{
    /// <summary>Pauses gameplay while the shared settings overlay is active.</summary>
    [DefaultExecutionOrder(-200)]
    public class SettingsPanel : MonoBehaviour
    {
        static SettingsPanel _active;
        public static bool IsOpen => _active != null;
        GameMakerSettingsView _view;
        SettingsTabs _tabs;
        StoryLesson _lesson;
        AudioSource _feedback;
        float _previousScale;
        int _closedFrame = -1;
        bool _intro;
        internal bool BlocksIntro => IsOpen || _closedFrame == Time.frameCount;

        internal static SettingsPanel ForIntro(Transform parent, StoryLesson lesson = null)
        {
            var panel = Create(parent);
            panel._intro = true;
            panel._lesson = lesson;
            panel.enabled = true;
            return panel;
        }

        public static SettingsPanel Create(Transform parent)
        {
            var existing = parent.GetComponentInChildren<SettingsPanel>(true);
            if (existing != null) return existing;
            var go = new GameObject("Settings"); go.transform.SetParent(parent, false);
            return go.AddComponent<SettingsPanel>();
        }
        void Awake()
        {
            var prefab = Resources.Load<GameObject>("UI/SettingsCanvas");
            if (prefab == null) { Debug.LogError("Build SettingsCanvas prefab before playing."); return; }
            _view = Instantiate(prefab, transform).GetComponent<GameMakerSettingsView>(); Hide();
        }
        void OnDisable() => Close(false);
        public void Toggle() { if (IsOpen) Hide(); else Show(); }
        public void Show()
        {
            if (_view == null || IsOpen) return;
            _active = this;
            _view.gameObject.SetActive(true);
            if (_intro)
            {
                _previousScale = Time.timeScale;
                Time.timeScale = 0;
                if (_lesson != null) _lesson.SetPaused(true);
                if (_feedback == null) _feedback = gameObject.AddComponent<AudioSource>();
                PortAudio.PauseIntro(_feedback);
            }
            // GMS obj_game KeyPress_27: stop slot voices when opening settings (ESC).
            ScoreGainSlotAudio.StopAll();
            _tabs ??= new SettingsTabs(_view.title.transform.parent, true);
            _tabs.Open();
        }
        public void Hide() => Close(true);

        void Close(bool resume)
        {
            if (_active == this)
            {
                _active = null;
                _tabs?.Close();
                _closedFrame = Time.frameCount;
                if (_intro)
                {
                    Time.timeScale = _previousScale;
                    PortAudio.EndIntroPause(resume);
                    if (resume && _lesson != null) _lesson.SetPaused(false);
                }
            }
            if (_view != null) _view.gameObject.SetActive(false);
        }
        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { Toggle(); return; }
            if (_active != this || _view == null) return;
            var action = _tabs.Tick(GameMakerUiLayout.GuiMouse());
            if (action == "close") Hide();
            if (action == "menu")
            {
                Close(false);
                SceneFlow.LoadMainMenu();
            }
        }
    }
}
