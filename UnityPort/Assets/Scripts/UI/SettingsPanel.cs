using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace CushionChallenge.UI
{
    /// <summary>Paused settings input; all graphics are authored in SettingsCanvas.prefab.</summary>
    [DefaultExecutionOrder(-200)]
    public class SettingsPanel : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        GameMakerSettingsView _view;
        bool _dragging;
        readonly GameMakerUiPressTracker _press = new();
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
        void OnDestroy() => IsOpen = false;
        public void Toggle() { if (IsOpen) Hide(); else Show(); }
        public void Show()
        {
            if (_view == null) return;
            IsOpen = true; _view.gameObject.SetActive(true);
            // GMS obj_game KeyPress_27: stop slot voices when opening settings (ESC).
            ScoreGainSlotAudio.StopAll();
            Refresh();
        }
        public void Hide()
        {
            IsOpen = false; _dragging = false;
            if (_view != null) _view.gameObject.SetActive(false);
        }
        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) { Toggle(); return; }
            if (!IsOpen || _view == null) return;
            var ready = _press.PressTick();
            if (ready == "resume") { Hide(); return; }
            if (ready == "menu") { Hide(); SceneFlow.LoadMainMenu(); return; }
            if (_press.PressFrames > 0) { Refresh(); return; }
            var mouse = Mouse.current; var gui = GameMakerUiLayout.GuiMouse();
            if (mouse?.leftButton.isPressed == true && _dragging) AdjustVolume(gui.x);
            if (mouse?.leftButton.wasPressedThisFrame == true)
            {
                if (new Rect(376, 302, 528, 84).Contains(gui)) { _dragging = true; AdjustVolume(gui.x); }
                else if (new Rect(370, 398, 540, 64).Contains(gui)) PortSaveStore.LanguageIndex = 1 - PortSaveStore.LanguageIndex;
                else if (new Rect(520, 478, 240, 60).Contains(gui)) _press.PressStart("resume");
                else if (new Rect(520, 540, 240, 60).Contains(gui)) _press.PressStart("menu");
            }
            if (mouse?.leftButton.isPressed != true) _dragging = false;
            Refresh();
        }
        public void AdjustVolume(float guiX) => PortSaveStore.AudioVolumePercent = Mathf.RoundToInt(Mathf.Clamp01((guiX - 400) / 480f) * 100);
        void Refresh()
        {
            var v = PortSaveStore.AudioVolumePercent; var korean = PortSaveStore.LanguageIndex == 0;
            _view.artOn.enabled = v > 0; _view.artOff.enabled = v <= 0;
            _view.title.text = korean ? "설정" : "SETTINGS"; _view.sound.text = korean ? "음량" : "SOUND";
            _view.languageTitle.text = korean ? "언어" : "LANGUAGE"; _view.language.text = korean ? "한국어" : "ENGLISH";
            _view.percent.text = v + "%";
            GameMakerMenuUiRect.Place(_view.fill.rectTransform, 400, 320, 480 * v / 100f, 24);
            GameMakerMenuUiRect.Place(_view.thumb.rectTransform, 392 + 480 * v / 100f, 312, 16, 40);
            var gui = GameMakerUiLayout.GuiMouse();
            ApplyButton(_view.resume, "resume", "RESUME", 478, gui); ApplyButton(_view.menu, "menu", "MAIN MENU", 540, gui);
        }
        void ApplyButton(GameMakerUiButtonGraphic button, string action, string label, float y, Vector2 gui)
        {
            button.Configure(520, y, 240, 60, true, label);
            button.Apply(GameMakerUiButton.Resolve(new Rect(520, y, 240, 60).Contains(gui), _press.IsPressed(action)));
        }
    }
}
