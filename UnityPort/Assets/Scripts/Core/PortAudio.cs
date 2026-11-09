using UnityEngine;

namespace CushionChallenge.Core
{
    public static class PortAudio
    {
        static AudioSource _source;

        public static string LastPlayedName { get; private set; } = "";
        public static float LastPlayedVolume { get; private set; }
        public static float LastPlayedPitch { get; private set; } = 1f;
        public static int PlayProbeCount { get; private set; }

        public static void ResetPlayProbe()
        {
            LastPlayedName = "";
            LastPlayedVolume = 0f;
            LastPlayedPitch = 1f;
            PlayProbeCount = 0;
        }

        /// <summary>GMS audio_cushion_pitch: one semitone per cushion, capped at eight.</summary>
        public static float CushionPitch(int count) =>
            Mathf.Pow(2f, Mathf.Clamp(count - 1, 0, 8) / 12f);

        static AudioSource Source
        {
            get
            {
                if (_source != null)
                    return _source;
                var go = new GameObject("PortAudio");
                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                return _source;
            }
        }

        static float VolumeScale => PortSaveStore.AudioVolumePercent / 100f;

        public static void PlaySfx(string resourceName, float scale = 1f, float pitch = 1f)
        {
            LastPlayedName = resourceName;
            LastPlayedVolume = scale;
            LastPlayedPitch = pitch;
            PlayProbeCount++;

            var clip = Resources.Load<AudioClip>("Audio/" + resourceName);
            if (clip == null || VolumeScale <= 0f)
                return;

            var volume = Mathf.Clamp01(scale) * VolumeScale;
            if (Mathf.Approximately(pitch, 1f))
            {
                Source.PlayOneShot(clip, volume);
                return;
            }

            // PlayOneShot ignores pitch; spawn a one-shot source matching GMS audio_play_sound pitch.
            var go = new GameObject("PortAudioPitch");
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(go);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.clip = clip;
            src.volume = volume;
            src.pitch = Mathf.Clamp(pitch, 0.01f, 3f);
            src.Play();
            if (Application.isPlaying)
                Object.Destroy(go, clip.length / Mathf.Max(0.01f, src.pitch) + 0.05f);
            else
                Object.DestroyImmediate(go);
        }
    }
}
