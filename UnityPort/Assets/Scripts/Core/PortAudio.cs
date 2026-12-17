using System.Collections.Generic;
using UnityEngine;

namespace CushionChallenge.Core
{
    public static class PortAudio
    {
        static AudioSource _source;
        static AudioSource _silentWarm;
        static AudioSource _settingsFeedback;
        static readonly List<AudioSource> PausedIntroVoices = new();
        static readonly List<(AudioSource source, float gain)> EffectVoices = new();
        static readonly Dictionary<string, AudioClip> ClipCache = new();
        static readonly Dictionary<string, AudioSource> Loops = new();
        static readonly HashSet<string> ActiveLoops = new();

        public static string LastPlayedName { get; private set; } = "";
        public static float LastPlayedVolume { get; private set; }
        public static float LastPlayedPitch { get; private set; } = 1f;
        public static bool LastPlayedLoop { get; private set; }
        public static int PlayProbeCount { get; private set; }
        public static string LastStoppedName { get; private set; } = "";
        public static int StopProbeCount { get; private set; }

        /// <summary>Number of clips retained in the Resources load cache.</summary>
        public static int CachedClipCount => ClipCache.Count;

        /// <summary>True when the last ResolveClip call served from cache (not Resources.Load).</summary>
        public static bool LastResolveWasCacheHit { get; private set; }

        /// <summary>
        /// When true, PlaySfx/PlayLoop force volume 0 and skip probe updates.
        /// Used by menu preload dry-runs so the user never hears warmup and SFX tests stay clean.
        /// Does not mutate PortSaveStore.AudioVolumePercent.
        /// </summary>
        public static bool SilentWarmupMode { get; set; }

        public static void ResetPlayProbe()
        {
            LastPlayedName = "";
            LastPlayedVolume = 0f;
            LastPlayedPitch = 1f;
            LastPlayedLoop = false;
            PlayProbeCount = 0;
            LastStoppedName = "";
            StopProbeCount = 0;
            LastResolveWasCacheHit = false;
        }

        /// <summary>Test hook: clear clip cache only (does not destroy AudioSources).</summary>
        public static void ClearClipCacheForTests()
        {
            ClipCache.Clear();
            LastResolveWasCacheHit = false;
        }

        public static bool TryGetCached(string resourceName, out AudioClip clip) =>
            ClipCache.TryGetValue(resourceName, out clip) && clip != null;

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
                _source.volume = SfxScale;
                return _source;
            }
        }

        static AudioSource SilentWarm
        {
            get
            {
                if (_silentWarm != null)
                    return _silentWarm;
                var go = new GameObject("PortAudioSilentWarm");
                if (Application.isPlaying)
                    Object.DontDestroyOnLoad(go);
                _silentWarm = go.AddComponent<AudioSource>();
                _silentWarm.playOnAwake = false;
                _silentWarm.volume = 0f;
                return _silentWarm;
            }
        }

        static float MasterScale => PortSaveStore.AudioVolumePercent / 100f;
        internal static float SfxScale => MasterScale * (PortSaveStore.SfxVolumePercent / 100f);

        internal static float MusicScale => .22f * MasterScale * (PortSaveStore.BgmVolumePercent / 100f);

        internal static void ApplyVolumes()
        {
            PortMusic.ApplyVolume();
            var effects = SfxScale;
            if (_source != null) _source.volume = effects;
            foreach (var (source, gain) in EffectVoices)
                if (source != null) source.volume = gain * effects;
        }

        // Pitched hits and loops have their own sources. Retain the original gain
        // so a muted voice can be restored while it is still playing.
        static void SetEffectGain(AudioSource source, float gain)
        {
            EffectVoices.RemoveAll(voice => voice.source == null);
            EffectVoices.Add((source, gain));
            source.volume = gain * SfxScale;
        }

        /// <summary>
        /// Resolve clip from cache or Resources.Load once. Cache miss loads and stores.
        /// </summary>
        public static AudioClip ResolveClip(string resourceName)
        {
            if (string.IsNullOrEmpty(resourceName))
            {
                LastResolveWasCacheHit = false;
                return null;
            }

            if (ClipCache.TryGetValue(resourceName, out var cached) && cached != null)
            {
                LastResolveWasCacheHit = true;
                return cached;
            }

            LastResolveWasCacheHit = false;
            var clip = Resources.Load<AudioClip>("Audio/" + resourceName);
            if (clip != null)
                ClipCache[resourceName] = clip;
            return clip;
        }

        /// <summary>Load clip into cache and call LoadAudioData. Returns true when loadState is Loaded.</summary>
        public static bool EnsureClipLoaded(string resourceName)
        {
            var clip = ResolveClip(resourceName);
            if (clip == null)
                return false;
            if (clip.loadState != AudioDataLoadState.Loaded)
                clip.LoadAudioData();
            return clip.loadState == AudioDataLoadState.Loaded;
        }

        /// <summary>
        /// Warm PlayOneShot (pitch==1) and pitched (pitch!=1) graphs at volume 0.
        /// Does not mutate PortSaveStore / AudioVolumePercent and does not update play probes
        /// (silent warmup must not pollute LastPlayedName / PlayProbeCount for SFX tests).
        /// </summary>
        public static void WarmSilentPlayGraphs(string resourceName = "snd_cushion")
        {
            var clip = ResolveClip(resourceName);
            if (clip == null)
                return;
            if (clip.loadState != AudioDataLoadState.Loaded)
                clip.LoadAudioData();

            // Touch the primary one-shot source graph (pitch == 1 path).
            Source.PlayOneShot(clip, 0f);

            // Warm pitched path (PlayOneShot ignores pitch) on a dedicated silent source.
            // Real PlaySfx still spawns temp pitched sources so overlapping hits stay audible.
            var warm = SilentWarm;
            warm.Stop();
            warm.clip = clip;
            warm.volume = 0f;
            warm.pitch = CushionPitch(2);
            if (Application.isPlaying)
                warm.Play();
            else
                warm.Stop();
        }

        // Keep the music and settings feedback audible while the intro is frozen.
        internal static void PauseIntro(AudioSource feedback)
        {
            _settingsFeedback = feedback;
            PauseVoice(_source);
            foreach (var (source, _) in EffectVoices) PauseVoice(source);

            static void PauseVoice(AudioSource voice)
            {
                if (voice == null || !voice.isPlaying) return;
                PausedIntroVoices.Add(voice);
                voice.Pause();
            }
        }

        internal static void EndIntroPause(bool resume)
        {
            _settingsFeedback = null;
            foreach (var voice in PausedIntroVoices)
            {
                if (voice == null) continue;
                if (resume) voice.UnPause();
                else voice.Stop();
            }
            PausedIntroVoices.Clear();
        }

        public static void PlaySfx(string resourceName, float scale = 1f, float pitch = 1f)
        {
            if (!SilentWarmupMode)
            {
                LastPlayedName = resourceName;
                LastPlayedVolume = scale;
                LastPlayedPitch = pitch;
                LastPlayedLoop = false;
                PlayProbeCount++;
            }

            var clip = ResolveClip(resourceName);
            if (clip == null)
                return;
            if (!SilentWarmupMode && SfxScale <= 0f)
                return;

            var volume = SilentWarmupMode ? 0f : Mathf.Clamp01(scale);
            if (_settingsFeedback != null && resourceName == "snd_ui_click")
            {
                _settingsFeedback.PlayOneShot(clip, volume * SfxScale);
                return;
            }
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
            SetEffectGain(src, volume);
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
            if (!SilentWarmupMode)
            {
                LastPlayedName = resourceName;
                LastPlayedVolume = scale;
                LastPlayedPitch = 1f;
                LastPlayedLoop = true;
                PlayProbeCount++;
            }

            if (ActiveLoops.Contains(resourceName))
                return;

            ActiveLoops.Add(resourceName);

            var clip = ResolveClip(resourceName);
            if (clip == null)
                return;

            var go = new GameObject("PortAudioLoop_" + resourceName);
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(go);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.clip = clip;
            src.loop = true;
            var gain = SilentWarmupMode ? 0f : Mathf.Clamp01(scale);
            SetEffectGain(src, gain);
            if (gain > 0f)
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
