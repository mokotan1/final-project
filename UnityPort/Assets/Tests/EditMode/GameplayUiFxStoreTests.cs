using CushionChallenge.Rules;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>GMS score_gain_fx / score_void_fx / payout_fx / display_score math (obj_ui + rules).</summary>
    public class GameplayUiFxStoreTests
    {
        [SetUp]
        public void SetUp() => ScoreGainSlotAudio.ResetForTests();

        [TearDown]
        public void TearDown() => ScoreGainSlotAudio.ResetForTests();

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
    }
}
