using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CushionChallenge.UI
{
    /// <summary>F9 is intentionally IMGUI: debug instrumentation, never part of shipped HUD layout.</summary>
    public sealed class GameMakerAudioDebugPanel : MonoBehaviour
    {
        bool _open;
        void Update()
        {
            if (SettingsPanel.IsOpen || Keyboard.current?.f9Key.wasPressedThisFrame != true) return;
            _open = !_open;
            if (_open) PortAudio.PlaySfx("snd_shot");
        }
        void OnGUI()
        {
            if (!_open) return;
            using (GameMakerGuiMatrix.Begin(out _))
            {
                GUI.Box(new Rect(12, 622, 338, 80), "");
                GUI.Label(new Rect(22, 635, 320, 24), "F9 SOUND TEST");
                GUI.Label(new Rect(22, 660, 320, 24), "Volume " + PortSaveStore.AudioVolumePercent + "%");
                GUI.Label(new Rect(22, 682, 320, 24), "SHOT CLIP " + (Resources.Load<AudioClip>("Audio/snd_shot") != null));
            }
        }
    }
}
