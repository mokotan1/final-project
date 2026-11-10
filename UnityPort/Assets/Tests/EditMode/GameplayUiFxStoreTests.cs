using System;
using CushionChallenge.Core;
using CushionChallenge.Rules;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>GMS score_gain_fx / score_void_fx / payout_fx / display_score math (obj_ui + rules).</summary>
    public class GameplayUiFxStoreTests
    {
        const float Step = 1f / GameConstants.TargetFps;

        [SetUp]
        public void SetUp() => ScoreGainSlotAudio.ResetForTests();

        [TearDown]
        public void TearDown() => ScoreGainSlotAudio.ResetForTests();

        static void SimulateSeconds(GameplayUiFxStore fx, float seconds, float dt)
        {
            // Use double wall time so float slice rounding cannot drop the final GMS frame.
            double t = 0d;
            double target = seconds;
            while (t + 1e-12d < target)
            {
                var slice = (float)Math.Min(dt, target - t);
                if (slice <= 0f)
                    break;
                fx.Tick(slice);
                t += slice;
            }
        }

        static string GainTitle(in ScoreGainFxState big) =>
            big.Life - big.Age <= 60 ? "PAYOUT!" : "BIG SCORE";

        [Test]
        public void StartScoreGain_Below1000_DoesNotActivate()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(100, 800);
            Assert.IsFalse(fx.ScoreGainFx.Active);
        }

        [Test]
        public void StartScoreGain_At1000_UsesBaseLife150_NoExtra()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(50, 1000);
            Assert.IsTrue(fx.ScoreGainFx.Active);
            Assert.AreEqual(50, fx.ScoreGainFx.From);
            Assert.AreEqual(1000, fx.ScoreGainFx.Gain);
            Assert.AreEqual(0, fx.ScoreGainFx.Age);
            Assert.AreEqual(150, fx.ScoreGainFx.Life);
        }

        [Test]
        public void StartScoreGain_Above1000_AddsExtraLifeFromLog10()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 10000);
            // extra = min(180, round(45 * log10(10))) = 45 → life 195
            Assert.AreEqual(195, fx.ScoreGainFx.Life);
        }

        [Test]
        public void AddPayout_UsesLife72()
        {
            var fx = new GameplayUiFxStore();
            fx.AddPayout(640f, 360f, 400, 4f);
            Assert.AreEqual(1, fx.PayoutFx.Count);
            Assert.AreEqual(72, fx.PayoutFx[0].Life);
            Assert.AreEqual(400, fx.PayoutFx[0].Points);
            Assert.AreEqual(4f, fx.PayoutFx[0].Multiplier, 0.0001f);
        }

        [Test]
        public void StartScoreVoid_ClearsGainPayoutCushion_AndAgesOut()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(10, 2000);
            fx.AddPayout(100f, 200f, 2000, 16f);
            fx.AddCushionHit(100f, 200f, 2, false);
            fx.StartScoreVoid(500, 320f, 400f);

            Assert.IsTrue(fx.ScoreVoidFx.Active);
            Assert.AreEqual(500, fx.ScoreVoidFx.From);
            Assert.AreEqual(48, fx.ScoreVoidFx.Life);
            Assert.IsFalse(fx.ScoreGainFx.Active);
            Assert.AreEqual(0, fx.PayoutFx.Count);
            Assert.AreEqual(0, fx.CushionFx.Count);

            for (var i = 0; i < 48; i++)
                fx.Tick();
            Assert.IsFalse(fx.ScoreVoidFx.Active);
        }

        [Test]
        public void ResolveDisplayScore_GainCountUp_MatchesGmsEaseOutQuartic()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(1000, 1600);
            // Age 0 before Tick: progress 0 → display 1000
            Assert.AreEqual(1000, fx.ResolveDisplayScore(1000, 1600));

            for (var i = 0; i < 21; i++)
                fx.Tick();
            // age 21 / 42 = 0.5; eased = 1 - (0.5)^4 = 0.9375 → 1000 + round(1600*0.9375)=1000+1500=2500
            Assert.AreEqual(21, fx.ScoreGainFx.Age);
            Assert.AreEqual(2500, fx.ResolveDisplayScore(1000, 1600));

            for (var i = 0; i < 21; i++)
                fx.Tick();
            Assert.AreEqual(2600, fx.ResolveDisplayScore(1000, 1600));
        }

        [Test]
        public void ResolveDisplayScore_VoidDrain_QuadraticDecay()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreVoid(400, 0f, 0f);
            // age 0: display score + 400
            Assert.AreEqual(400, fx.ResolveDisplayScore(0, 0));

            for (var i = 0; i < 24; i++)
                fx.Tick();
            // t=0.5 → from*(0.5)^2 = 100
            Assert.AreEqual(100, fx.ResolveDisplayScore(0, 0));
        }

        [Test]
        public void OnEndlessTargetHit_SmallGain_PayoutOnly_NoBigOverlay()
        {
            var ui = new GameObject("fx-ui").AddComponent<GameMakerGameplayUi>();
            try
            {
                ui.OnEndlessTargetHit(new Vector2(640f, 260f), 400, 2, false, 100);
                Assert.AreEqual(1, ui.Fx.PayoutFx.Count);
                Assert.AreEqual(400, ui.Fx.PayoutFx[0].Points);
                Assert.AreEqual(4f, ui.Fx.PayoutFx[0].Multiplier, 0.0001f);
                Assert.IsFalse(ui.Fx.ScoreGainFx.Active);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ui.gameObject);
            }
        }

        [Test]
        public void OnEndlessTargetHit_BigGain_StartsScoreGain()
        {
            var ui = new GameObject("fx-ui").AddComponent<GameMakerGameplayUi>();
            try
            {
                ui.OnEndlessTargetHit(new Vector2(640f, 260f), 1600, 4, false, 2400);
                Assert.IsTrue(ui.Fx.ScoreGainFx.Active);
                Assert.AreEqual(2400, ui.Fx.ScoreGainFx.From);
                Assert.AreEqual(1600, ui.Fx.ScoreGainFx.Gain);
                Assert.AreEqual(1, ui.Fx.PayoutFx.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ui.gameObject);
            }
        }

        [Test]
        public void OnStoryTargetHit_FiftyRoundMultiplier_IsPendingOver100()
        {
            var ui = new GameObject("fx-ui").AddComponent<GameMakerGameplayUi>();
            try
            {
                ui.OnStoryTargetHit(new Vector2(500f, 300f), 800, 3, false, 100);
                Assert.AreEqual(1, ui.Fx.PayoutFx.Count);
                Assert.AreEqual(8f, ui.Fx.PayoutFx[0].Multiplier, 0.0001f);
                Assert.IsFalse(ui.Fx.ScoreGainFx.Active);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ui.gameObject);
            }
        }

        [Test]
        public void OnEndlessFoulHit_RiskWipe_VoidsScorePlusPending()
        {
            var ui = new GameObject("fx-ui").AddComponent<GameMakerGameplayUi>();
            try
            {
                ui.OnEndlessTargetHit(new Vector2(1f, 1f), 1600, 4, false, 0);
                ui.OnEndlessFoulHit(new Vector2(10f, 20f), riskActive: true, score: 500, pending: 200);
                Assert.IsTrue(ui.Fx.ScoreVoidFx.Active);
                Assert.AreEqual(700, ui.Fx.ScoreVoidFx.From);
                Assert.IsFalse(ui.Fx.ScoreGainFx.Active);
                Assert.AreEqual(0, ui.Fx.PayoutFx.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ui.gameObject);
            }
        }

        [Test]
        public void EndlessRules_SecondTargetHit_DoesNotChangePending()
        {
            var rules = new EndlessRulesEngine();
            rules.ResetRun(0);
            typeof(EndlessRulesEngine).GetProperty("PlaceMode")!.SetValue(rules, false);
            Assert.IsTrue(rules.TryBeginShot());
            rules.OnTargetHit(2);
            var pending = rules.ShotPendingPoints;
            Assert.Greater(pending, 0);
            rules.OnTargetHit(3);
            Assert.AreEqual(pending, rules.ShotPendingPoints);
            Assert.AreEqual(2, rules.ShotCushionCount);
        }

        [Test]
        public void SlotAudio_StillOnlyTiedToBigGainFx()
        {
            var fx = new GameplayUiFxStore();
            fx.AddPayout(0f, 0f, 400, 4f);
            fx.Tick();
            fx.Tick();
            Assert.IsFalse(ScoreGainSlotAudio.SpinPlaying);

            fx.StartScoreGain(0, 1500);
            fx.Tick();
            fx.Tick();
            Assert.IsTrue(ScoreGainSlotAudio.SpinPlaying);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 59.94f)]
        public void WallClock_PayoutLife72_EndsAt1_20s_IndependentOfDt(float dt)
        {
            var fx = new GameplayUiFxStore();
            fx.AddPayout(0f, 0f, 400, 4f);
            const int life = 72;
            // Still alive one step before end (±1 step tolerance window).
            SimulateSeconds(fx, (life - 2) * Step, dt);
            Assert.AreEqual(1, fx.PayoutFx.Count);
            Assert.GreaterOrEqual(fx.PayoutFx[0].Age, life - 2);
            Assert.LessOrEqual(fx.PayoutFx[0].Age, life - 1);
            SimulateSeconds(fx, 2 * Step, dt);
            Assert.AreEqual(0, fx.PayoutFx.Count);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 59.94f)]
        public void WallClock_VoidLife48_EndsAt0_80s_IndependentOfDt(float dt)
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreVoid(500, 0f, 0f);
            const int life = 48;
            SimulateSeconds(fx, (life - 2) * Step, dt);
            Assert.IsTrue(fx.ScoreVoidFx.Active);
            SimulateSeconds(fx, 2 * Step, dt);
            Assert.IsFalse(fx.ScoreVoidFx.Active);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        public void WallClock_GainLife150_EndsAt2_50s_IndependentOfDt(float dt)
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 1000);
            Assert.AreEqual(150, fx.ScoreGainFx.Life);
            SimulateSeconds(fx, 148 * Step, dt);
            Assert.IsTrue(fx.ScoreGainFx.Active);
            SimulateSeconds(fx, 2 * Step, dt);
            Assert.IsFalse(fx.ScoreGainFx.Active);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        public void WallClock_GainWithExtraLife_EndsAtLifeOver60(float dt)
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 10000);
            // extra = round(45*log10(10))=45 → life 195 → 3.25s
            var life = fx.ScoreGainFx.Life;
            Assert.AreEqual(195, life);
            SimulateSeconds(fx, (life - 2) * Step, dt);
            Assert.IsTrue(fx.ScoreGainFx.Active);
            SimulateSeconds(fx, 2 * Step, dt);
            Assert.IsFalse(fx.ScoreGainFx.Active);
        }

        [Test]
        public void WallClock_VariableDt_StillHitsPayoutEnd()
        {
            var fx = new GameplayUiFxStore();
            fx.AddPayout(0f, 0f, 100, 2f);
            var dts = new[] { 0.008f, 0.021f, 0.004f, 0.0167f, 0.033f, 0.011f };
            double t = 0d;
            var i = 0;
            const double end = 72d / GameConstants.TargetFps;
            while (t + 1e-12d < end)
            {
                var dt = dts[i++ % dts.Length];
                var slice = (float)Math.Min(dt, end - t);
                fx.Tick(slice);
                t += slice;
            }

            // ±1 GMS step tolerance for messy dt / float slice noise.
            if (fx.PayoutFx.Count > 0)
                fx.Tick(Step);
            Assert.AreEqual(0, fx.PayoutFx.Count);
        }

        [Test]
        public void WallClock_CountUpCompletesAt0_70s()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(1000, 1600);
            // One realtime burst equal to 42/60 s (also covered by 144 Hz slicing).
            fx.Tick(42f / GameConstants.TargetFps);
            Assert.AreEqual(42, fx.ScoreGainFx.Age);
            // age/42 = 1 → eased = 1 → display = 1000+1600
            Assert.AreEqual(2600, fx.ResolveDisplayScore(1000, 1600));

            var fx2 = new GameplayUiFxStore();
            fx2.StartScoreGain(1000, 1600);
            SimulateSeconds(fx2, 42f / GameConstants.TargetFps, 1f / 144f);
            Assert.AreEqual(42, fx2.ScoreGainFx.Age);
            Assert.AreEqual(2600, fx2.ResolveDisplayScore(1000, 1600));
        }

        [Test]
        public void WallClock_TitleSwitchesToPayoutWhenRemainingLe1_00s()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 1000);
            Assert.AreEqual(150, fx.ScoreGainFx.Life);
            // remaining > 60 until age reaches 90 (life-60)
            SimulateSeconds(fx, 89 * Step, 1f / 120f);
            Assert.AreEqual("BIG SCORE", GainTitle(fx.ScoreGainFx));
            Assert.AreEqual(61, fx.ScoreGainFx.Life - fx.ScoreGainFx.Age);
            SimulateSeconds(fx, Step, 1f / 120f);
            Assert.AreEqual("PAYOUT!", GainTitle(fx.ScoreGainFx));
            Assert.AreEqual(60, fx.ScoreGainFx.Life - fx.ScoreGainFx.Age);
        }

        [Test]
        public void WallClock_RiskWipeUsesSameVoidLife48()
        {
            var ui = new GameObject("fx-ui").AddComponent<GameMakerGameplayUi>();
            try
            {
                ui.OnEndlessFoulHit(new Vector2(10f, 20f), riskActive: true, score: 500, pending: 200);
                Assert.IsTrue(ui.Fx.ScoreVoidFx.Active);
                Assert.AreEqual(48, ui.Fx.ScoreVoidFx.Life);
                SimulateSeconds(ui.Fx, 48 * Step, 1f / 144f);
                Assert.IsFalse(ui.Fx.ScoreVoidFx.Active);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(ui.gameObject);
            }
        }

        [Test]
        public void ParameterlessTick_StillAdvancesExactlyOneGmsFrame()
        {
            var fx = new GameplayUiFxStore();
            fx.AddPayout(0f, 0f, 10, 1f);
            fx.Tick();
            Assert.AreEqual(1, fx.PayoutFx[0].Age);
            fx.Tick(Step * 0.4f);
            Assert.AreEqual(1, fx.PayoutFx[0].Age, "partial realtime tick must not advance Age yet");
            fx.Tick(Step * 0.6f);
            Assert.AreEqual(2, fx.PayoutFx[0].Age);
        }
    }
}
