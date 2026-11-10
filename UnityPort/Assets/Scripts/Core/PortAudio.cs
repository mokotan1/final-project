using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.Core
{
    public static class PortAudio
    {
        static AudioSource _source;
        static readonly Dictionary<string, AudioSource> Loops = new();
        static readonly HashSet<string> ActiveLoops = new();

        public static string LastPlayedName { get; private set; } = "";
        public static float LastPlayedVolume { get; private set; }
        public static float LastPlayedPitch { get; private set; } = 1f;
        public static bool LastPlayedLoop { get; private set; }
        public static int PlayProbeCount { get; private set; }
        public static string LastStoppedName { get; private set; } = "";
        public static int StopProbeCount { get; private set; }

        public static void ResetPlayProbe()
        {
            LastPlayedName = "";
            LastPlayedVolume = 0f;
            LastPlayedPitch = 1f;
            LastPlayedLoop = false;
            PlayProbeCount = 0;
            LastStoppedName = "";
            StopProbeCount = 0;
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
            LastPlayedLoop = false;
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

        /// <summary>GMS audio_play_sound(..., loop=true). Idempotent per name while already looping.</summary>
        public static void PlayLoop(string resourceName, float scale = 1f)
        {
            LastPlayedName = resourceName;
            LastPlayedVolume = scale;
            LastPlayedPitch = 1f;
            LastPlayedLoop = true;
            PlayProbeCount++;

            if (ActiveLoops.Contains(resourceName))
                return;

            ActiveLoops.Add(resourceName);

            var clip = Resources.Load<AudioClip>("Audio/" + resourceName);
            if (clip == null)
                return;

            var go = new GameObject("PortAudioLoop_" + resourceName);
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(go);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.clip = clip;
            src.loop = true;
            src.volume = Mathf.Clamp01(scale) * VolumeScale;
            if (VolumeScale > 0f)
                src.Play();
            Loops[resourceName] = src;
        }

        public static bool IsLoopPlaying(string resourceName) => ActiveLoops.Contains(resourceName);

        public static void StopSfx(string resourceName)
        {
            var hadLoop = ActiveLoops.Remove(resourceName);
            Loops.TryGetValue(resourceName, out var src);
            if (!hadLoop && src == null)
                return;

            LastStoppedName = resourceName;
            StopProbeCount++;
            Loops.Remove(resourceName);
            if (src == null)
                return;
            src.Stop();
            if (Application.isPlaying)
                Object.Destroy(src.gameObject);
            else
                Object.DestroyImmediate(src.gameObject);
        }
    }
}
