using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using CushionChallenge.Gameplay;
using CushionChallenge.Rules;
using CushionChallenge.UI;
using UnityEngine;

namespace CushionChallenge.Core
{
    /// <summary>
    /// Background menu preload: audio cache + LoadAudioData + silent play-graph warm,
    /// Galmuri glyph raster (cushion/score FX sizes), invisible FX/shader/rules JIT.
    /// Spreads work across frames with a per-frame time budget so the menu stays smooth.
    /// Idempotent; FlushRemaining / EnsureComplete cover gameplay-start fallback.
    /// </summary>
    public static class MenuPreload
    {
        public const float DefaultBudgetFractionOfFrame = 0.35f;
        public const float TargetFrameSeconds = 1f / 60f;

        public static readonly string[] SfxNames =
        {
            "snd_cushion", "snd_shot", "snd_payout", "snd_foul", "snd_risk_wipe",
            "snd_slot_spin", "snd_slot_payout", "snd_item", "snd_ui_click",
            "snd_bar_latch", "snd_bar_bell", "snd_bar_seat", "snd_bar_clink",
            "snd_beer_pour", "snd_spirit_pour", "snd_shaker", "snd_ice",
            "snd_ball_hit", "snd_ball_roll"
        };

        /// <summary>Characters used by cushion callouts and score FX (scale-3 / other HUD sizes).</summary>
        public const string FontWarmupChars =
            "CUSHION 0123456789xXxBIG SCOREPAYOUT!FOUL!TOTAL+ ->→.-";

        /// <summary>
        /// Pixel sizes for cushion/score FX. Includes raw OnGUI 11*scale (33) and
        /// GameMakerGameplayPainter.FontPixels (96 DPI: Round(11*scale)*4/3 → 44 at scale 3).
        /// </summary>
        public static readonly int[] FontWarmupSizes =
        {
            11, 14, 16, 18, 19, 20, 23, 25, 29, 30, 31, 33, 44
        };

        static readonly List<Action> Steps = new();
        static int _stepIndex;
        static bool _built;
        static MenuPreloadHost _host;

        public static bool Enabled { get; set; } = true;
        public static bool IsComplete { get; private set; }
        public static bool IsRunning { get; private set; }
        public static float BudgetSeconds { get; set; } = TargetFrameSeconds * DefaultBudgetFractionOfFrame;
        public static double LastPreloadWallSeconds { get; private set; }
        public static double LastMaxStepMs { get; private set; }

        /// <summary>Test hook: strings requested in the last font warmup.</summary>
        public static string LastFontWarmupChars { get; private set; } = "";

        /// <summary>Test hook: sizes requested in the last font warmup.</summary>
        public static int[] LastFontWarmupSizes { get; private set; } = Array.Empty<int>();

        public static int FontWarmupRequestCount { get; private set; }

        public static void ResetForTests()
        {
            StopHost();
            Steps.Clear();
            _stepIndex = 0;
            _built = false;
            IsComplete = false;
            IsRunning = false;
            LastPreloadWallSeconds = 0;
            LastMaxStepMs = 0;
            LastFontWarmupChars = "";
            LastFontWarmupSizes = Array.Empty<int>();
            FontWarmupRequestCount = 0;
            PortAudio.ClearClipCacheForTests();
        }

        /// <summary>Start background preload on a DontDestroyOnLoad host (menu entry).</summary>
        public static void EnsureStarted()
        {
            if (!Enabled || IsComplete)
                return;
            EnsureStepsBuilt();
            if (_host != null)
                return;
            var go = new GameObject("MenuPreloadHost");
            if (Application.isPlaying)
                UnityEngine.Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<MenuPreloadHost>();
            IsRunning = true;
            _host.Begin();
        }

        /// <summary>Gameplay-start fallback: finish remaining work without a dedicated loading screen.</summary>
        public static void EnsureComplete()
        {
            if (!Enabled)
                return;
            if (IsComplete)
                return;
            EnsureStepsBuilt();
            FlushRemaining();
        }

        /// <summary>Run all remaining steps immediately (tests / fallback). Safe to call twice.</summary>
        public static void FlushRemaining()
        {
            EnsureStepsBuilt();
            var wall = Stopwatch.StartNew();
            while (_stepIndex < Steps.Count)
                RunOneStep();
            wall.Stop();
            LastPreloadWallSeconds = Math.Max(LastPreloadWallSeconds, wall.Elapsed.TotalSeconds);
            MarkComplete();
        }

        /// <summary>Advance with a fake/real time budget (EditMode tests can tick without a host).</summary>
        public static bool TickBudget(float budgetSeconds)
        {
            if (IsComplete)
                return true;
            EnsureStepsBuilt();
            if (budgetSeconds <= 0f)
                budgetSeconds = BudgetSeconds;
            var deadline = Stopwatch.GetTimestamp() +
                           (long)(budgetSeconds * Stopwatch.Frequency);
            var any = false;
            while (_stepIndex < Steps.Count && Stopwatch.GetTimestamp() < deadline)
            {
                RunOneStep();
                any = true;
            }

            if (_stepIndex >= Steps.Count)
                MarkComplete();
            return IsComplete || !any;
        }

        internal static IEnumerator RunCoroutine(float budgetSeconds)
        {
            EnsureStepsBuilt();
            var wall = Stopwatch.StartNew();
            LastMaxStepMs = 0;
            while (_stepIndex < Steps.Count)
            {
                var frameBudget = budgetSeconds > 0f ? budgetSeconds : BudgetSeconds;
                var deadline = Stopwatch.GetTimestamp() +
                               (long)(frameBudget * Stopwatch.Frequency);
                while (_stepIndex < Steps.Count && Stopwatch.GetTimestamp() < deadline)
                    RunOneStep();
                yield return null;
            }

            wall.Stop();
            LastPreloadWallSeconds = wall.Elapsed.TotalSeconds;
            MarkComplete();
        }

        static void EnsureStepsBuilt()
        {
            if (_built)
                return;
            _built = true;
            _stepIndex = 0;
            Steps.Clear();

            foreach (var name in SfxNames)
            {
                var n = name;
                Steps.Add(() => PortAudio.EnsureClipLoaded(n));
            }

            Steps.Add(() => PortAudio.WarmSilentPlayGraphs("snd_cushion"));
            Steps.Add(WarmFonts);
            Steps.Add(WarmFxAndShaders);
            Steps.Add(WarmRulesJit);
        }

        static void RunOneStep()
        {
            if (_stepIndex >= Steps.Count)
                return;
            var t0 = Stopwatch.GetTimestamp();
            try
            {
                Steps[_stepIndex]?.Invoke();
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogWarning("MenuPreload step " + _stepIndex + ": " + ex.Message);
            }

            var ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
            if (ms > LastMaxStepMs)
                LastMaxStepMs = ms;
            _stepIndex++;
        }

        static void WarmFonts()
        {
            LastFontWarmupChars = FontWarmupChars;
            LastFontWarmupSizes = (int[])FontWarmupSizes.Clone();
            FontWarmupRequestCount = 0;

            RequestFont(GameUiFonts.Body, FontWarmupChars, FontWarmupSizes);
            RequestFont(GameUiFonts.Bold, "0123456789+TOTAL BIG SCOREPAYOUT!", FontWarmupSizes);

            // Force measure path used by OnGUI TextWidth and uGUI TextGenerator (HUD painter).
            foreach (var size in FontWarmupSizes)
            {
                GameMakerPixelTextGui.TextWidth("CUSHION 1   x2", size);
                GameMakerPixelTextGui.TextWidth("BIG SCORE", size);
                GameMakerPixelTextGui.TextWidth("PAYOUT!", size);
                GameMakerPixelTextGui.TextWidth("FOUL!", size);
                GameMakerPixelTextGui.TextWidth("TOTAL 12345", size);
                GameMakerPixelTextGui.TextWidth("100 -> 0", size);
            }

            // Mirror GameMakerGameplayPainter.PixelWidth settings for scale-3 cushion label.
            var cushionPx = GameMakerGameplayPainter.FontPixels(3f);
            var measure = new TextGenerator();
            var settings = new TextGenerationSettings
            {
                font = GameUiFonts.Body,
                fontSize = cushionPx,
                scaleFactor = 1f,
                lineSpacing = 1f,
                horizontalOverflow = HorizontalWrapMode.Overflow,
                verticalOverflow = VerticalWrapMode.Overflow,
                generateOutOfBounds = true
            };
            _ = measure.GetPreferredWidth("CUSHION 1   x2", settings);
            settings.font = GameUiFonts.Bold;
            settings.fontSize = GameMakerGameplayPainter.FontPixels(2.85f);
            _ = measure.GetPreferredWidth("+12345", settings);
        }

        static void RequestFont(Font font, string chars, int[] sizes)
        {
            if (font == null)
                return;
            foreach (var size in sizes)
            {
                font.RequestCharactersInTexture(chars, size, FontStyle.Normal);
                FontWarmupRequestCount++;
            }
        }

        static void WarmFxAndShaders()
        {
            // Invisible dry-run: build FX state then clear so nothing stays on the menu.
            // SilentWarmupMode keeps TryPresent from sounding or polluting play probes.
            var prevSilent = PortAudio.SilentWarmupMode;
            PortAudio.SilentWarmupMode = true;
            try
            {
                var fx = new GameplayUiFxStore();
                CushionHitPresentation.TryPresent(
                    acceptedByRules: true,
                    cushionCount: 1,
                    risk: false,
                    roomPos: new Vector2(-9999f, -9999f),
                    fx: fx);
                fx.AddCushionHit(-9999f, -9999f, 2, false);
                fx.StartScoreGain(0, 1000);
                fx.StartScoreVoid(100, -9999f, -9999f);
                fx.ClearShotFx();
            }
            finally
            {
                PortAudio.SilentWarmupMode = prevSilent;
            }

            // Touch common gameplay materials / white texture draw path.
            var mat = Resources.Load<Material>("GameArt/GameplayUnlit");
            if (mat != null)
            {
                _ = mat.shader;
                if (mat.HasProperty("_MainTex"))
                    _ = mat.mainTexture;
            }

            _ = Texture2D.whiteTexture;
            // OnGUI helpers only when a GUI event is active (avoid EditMode/preload spam).
            if (Event.current != null)
            {
                GameMakerPixelTextGui.DrawSolidRect(-10f, -10f, -9f, -9f, new Color(0, 0, 0, 0));
                GameMakerPixelTextGui.DrawRoundRect(-10f, -10f, -8f, -8f, new Color(0, 0, 0, 0), false);
                GameMakerPixelTextGui.DrawLine(-10f, -10f, -9f, -9f, 1f, new Color(0, 0, 0, 0));
            }
        }

        static void WarmRulesJit()
        {
            // Touch cushion rules without starting a real match or writing save data.
            var rules = new EndlessRulesEngine { Mode = GameModeKind.Endless };
            rules.ResetRun();
            rules.TryBeginShot();
            rules.OnCushionHit(1);
            _ = PortAudio.CushionPitch(1);
            _ = PortAudio.CushionPitch(2);
            _ = PortAudio.CushionPitch(3);
        }

        static void MarkComplete()
        {
            IsComplete = true;
            IsRunning = false;
            StopHost();
        }

        static void StopHost()
        {
            if (_host == null)
                return;
            var go = _host.gameObject;
            _host = null;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(go);
            else
                UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>DDOL host that spreads <see cref="MenuPreload"/> across frames.</summary>
    public sealed class MenuPreloadHost : MonoBehaviour
    {
        public void Begin() => StartCoroutine(MenuPreload.RunCoroutine(MenuPreload.BudgetSeconds));
    }
}
