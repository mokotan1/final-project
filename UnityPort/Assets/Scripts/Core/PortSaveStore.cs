using UnityEngine;

namespace CushionChallenge.Core
{
    /// <summary>PlayerPrefs mirror of GameMaker cushion_foul_void_save.ini (UnityPort only).</summary>
    public static class PortSaveStore
    {
        const string BestEndless = "record.best_score_endless";
        const string BestClassic = "record.best_score_classic";
        const string BestLegacy = "record.best_score";
        const string AudioVolume = "record.audio_volume";
        const string SfxVolume = "record.sfx_volume";
        const string BgmVolume = "record.bgm_volume";
        const string Language = "record.language";
        const string KeyStoryIntroSeen = "story.story_intro_seen";
        const string KeyStoryFirstMatchDone = "story.story_first_match_done";
        // Version 3 includes the order and branching conversation.
        // Record the bar conversation only when the player starts the match.
        internal const int CurrentStoryIntroVersion = 3;

        // Only the two visit flags are transient during an Inspector preview.
        internal static bool PreviewVisit { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetVisitPreview() => PreviewVisit = false;

        public static int LoadBestScore(GameModeKind mode)
        {
            var key = GameModeRules.BestScoreKey(mode);
            var value = PlayerPrefs.GetInt(key, 0);
            if (value == 0 && mode == GameModeKind.Endless)
                value = PlayerPrefs.GetInt(BestLegacy, 0);
            return value;
        }

        public static void SaveBestScore(GameModeKind mode, int score)
        {
            var key = GameModeRules.BestScoreKey(mode);
            PlayerPrefs.SetInt(key, score);
            if (mode == GameModeKind.Endless)
                PlayerPrefs.SetInt(BestLegacy, score);
            PlayerPrefs.Save();
        }

        // The original single volume remains the master, including existing mutes.
        public static int AudioVolumePercent
        {
            get => ReadVolume(AudioVolume);
            set => SetVolume(AudioVolume, value);
        }

        public static int SfxVolumePercent
        {
            get => ReadVolume(SfxVolume);
            set => SetVolume(SfxVolume, value);
        }

        public static int BgmVolumePercent
        {
            get => ReadVolume(BgmVolume);
            set => SetVolume(BgmVolume, value);
        }

        static int ReadVolume(string key) => Mathf.Clamp(PlayerPrefs.GetInt(key, 100), 0, 100);

        static void SetVolume(string key, int value)
        {
            // The panel flushes preferences on release/close, not on every drag frame.
            PlayerPrefs.SetInt(key, Mathf.Clamp(value, 0, 100));
            PortAudio.ApplyVolumes();
        }

        public static int LanguageIndex
        {
            get => PlayerPrefs.GetInt(Language, 0);
            set
            {
                PlayerPrefs.SetInt(Language, value);
                PlayerPrefs.Save();
            }
        }

        public static bool StoryIntroSeen
        {
            get => PlayerPrefs.GetInt(KeyStoryIntroSeen, 0) >= CurrentStoryIntroVersion;
            set
            {
                if (PreviewVisit) return;
                PlayerPrefs.SetInt(KeyStoryIntroSeen, value ? CurrentStoryIntroVersion : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool StoryFirstMatchDone
        {
            get => PlayerPrefs.GetInt(KeyStoryFirstMatchDone, 0) > 0;
            set
            {
                if (PreviewVisit) return;
                PlayerPrefs.SetInt(KeyStoryFirstMatchDone, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
