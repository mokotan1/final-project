using System.IO;
using CushionChallenge.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace CushionChallenge.UI
{
    // B ends with a wipe to the same break illustration as the match prompt.
    // The table in the film never changes the state of the upcoming match.
    public sealed class StoryLesson : MonoBehaviour
    {
        public enum State { Playing, Complete, Unavailable }
        public Text Controls;
        VideoPlayer _player;
        AudioSource _audio;
        RawImage _screen;
        float _elapsed, _waiting, _reveal;
        long _lastFrame = -1;
        bool _started, _failed, _ended;

        public void Prepare()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "bar_lesson.mp4");
            if (!File.Exists(path) || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                _failed = true;
                return;
            }
            _screen = GetComponent<RawImage>();
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.volume = PortAudio.SfxScale;
            _player = gameObject.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.renderMode = VideoRenderMode.APIOnly;
            _player.waitForFirstFrame = true;
            _player.skipOnDrop = false;
            _player.timeUpdateMode = VideoTimeUpdateMode.GameTime;
            _player.source = VideoSource.Url;
            _player.url = path;
            _player.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _player.controlledAudioTrackCount = 1;
            _player.SetTargetAudioSource(0, _audio);
            _player.errorReceived += OnError;
            _player.loopPointReached += OnEnd;
            _player.Prepare();
        }

        void OnError(VideoPlayer player, string reason)
        {
            Debug.LogWarning("Bar lesson unavailable. Using the dialogue explanation. " + reason);
            _failed = true;
        }

        void OnEnd(VideoPlayer player) => _ended = true;

        internal void SetPaused(bool paused)
        {
            if (_audio != null) _audio.volume = PortAudio.SfxScale;
            if (!_started || _ended || _failed || _player == null || !gameObject.activeInHierarchy) return;
            if (paused) _player.Pause();
            else _player.Play();
        }

        public State Tick(Image fade, float delta)
        {
            if (_ended) return State.Complete;
            if (_failed || _waiting > 5) return State.Unavailable;
            _elapsed += delta;
            if (_elapsed < .32f)
            {
                fade.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, _elapsed / .32f));
                return State.Playing;
            }
            if (!_started && _player.isPrepared)
            {
                _player.Play();
                _started = true;
            }
            _waiting += delta;
            if (_started && _player.frame >= 0 && _player.texture != null)
            {
                if (_lastFrame != _player.frame) _waiting = 0;
                _lastFrame = _player.frame;
                _screen.texture = _player.texture;
                _screen.enabled = true;
                if (Controls != null) Controls.enabled = true;
                _reveal += delta;
            }
            fade.color = new Color(0, 0, 0, 1 - Mathf.SmoothStep(0, 1, _reveal / .3f));
            return State.Playing;
        }

        public void Close()
        {
            if (_player != null)
            {
                _player.errorReceived -= OnError;
                _player.loopPointReached -= OnEnd;
                _player.Stop();
            }
            gameObject.SetActive(false);
        }
    }
}
