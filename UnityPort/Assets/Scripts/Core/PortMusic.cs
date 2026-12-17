using CushionChallenge.Bootstrap;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CushionChallenge.Core
{
    // One persistent transport. Dip through silence so independent tempos never overlap.
    internal sealed class PortMusic : MonoBehaviour
    {
        internal const string Street = "bgm_riverside";
        internal const string Bar = "bgm_cozy_puzzle";
        const string Match = "bgm_blue_felt";
        static PortMusic _instance;
        AudioSource _source;
        AudioClip _target;
        float _gain = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= OnLoad;
            SceneManager.sceneLoaded += OnLoad;
        }

        static void OnLoad(Scene scene, LoadSceneMode mode)
        {
            switch (scene.name)
            {
                case PortScenes.MainMenu: Select(Street); break;
                case PortScenes.StoryIntro: Select(Bar); break;
                case PortScenes.GamePlay: Select(Match); break;
            }
        }

        internal static void Select(string track)
        {
            if (!Application.isPlaying || (_instance != null && _instance._target.name == track)) return;
            var clip = Resources.Load<AudioClip>("Audio/" + track);
            if (clip == null)
            {
                Debug.LogWarning("Missing music clip Audio/" + track);
                return;
            }
            if (_instance == null)
            {
                var go = new GameObject("PortBgm");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<PortMusic>();
                var source = _instance._source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.clip = clip;
                ApplyVolume();
                source.Play();
            }
            _instance._target = clip;
            _instance.enabled = true;
        }

        internal static void ApplyVolume()
        {
            if (_instance != null)
                _instance._source.volume = PortAudio.MusicScale * _instance._gain;
        }

        void Update()
        {
            bool switching = _source.clip != _target;
            _gain = Mathf.MoveTowards(_gain, switching ? 0 : 1,
                Time.deltaTime / (switching ? .24f : .36f));
            ApplyVolume();
            if (switching && _gain == 0)
            {
                _source.clip = _target;
                _source.Play();
            }
            if (!switching && _gain == 1) enabled = false;
        }
    }
}
