using CushionChallenge.Core;
using CushionChallenge.UI;
using NUnit.Framework;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>GMS obj_ui Step_0 snd_slot_spin / snd_slot_payout timing on big score FX.</summary>
    public class ScoreGainSlotAudioTests
    {
        [SetUp]
        public void SetUp() => ScoreGainSlotAudio.ResetForTests();

        [TearDown]
        public void TearDown() => ScoreGainSlotAudio.ResetForTests();

        [Test]
        public void StartScoreGain_WithLifeAbove60_StartsSpinLoop()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 1500);
            Assert.Greater(fx.ScoreGainFx.Life, 60);

            // Age to 1 (reset window), then 2 (spin may start).
            fx.Tick();
            fx.Tick();

            Assert.IsTrue(fx.ScoreGainFx.Active);
            Assert.IsTrue(ScoreGainSlotAudio.SpinPlaying);
            Assert.AreEqual(ScoreGainSlotAudio.SpinName, PortAudio.LastPlayedName);
            Assert.AreEqual(ScoreGainSlotAudio.SpinVolume, PortAudio.LastPlayedVolume, 0.0001f);
            Assert.IsTrue(PortAudio.LastPlayedLoop);
        }

        [Test]
        public void RemainingAtOrBelow60_StopsSpin_AndPlaysPayoutOnce()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 1500);
            var life = fx.ScoreGainFx.Life;

            // Stop while remaining is still 61 so the next Tick crosses into payout.
            while (fx.ScoreGainFx.Active && life - fx.ScoreGainFx.Age > 61)
                fx.Tick();

            Assert.AreEqual(61, life - fx.ScoreGainFx.Age);
            Assert.IsTrue(ScoreGainSlotAudio.SpinPlaying);
            PortAudio.ResetPlayProbe();
            fx.Tick(); // remaining becomes 60 → payout branch

            Assert.IsFalse(ScoreGainSlotAudio.SpinPlaying);
            Assert.IsTrue(ScoreGainSlotAudio.PayoutStarted);
            Assert.AreEqual(ScoreGainSlotAudio.PayoutName, PortAudio.LastPlayedName);
            Assert.AreEqual(ScoreGainSlotAudio.PayoutVolume, PortAudio.LastPlayedVolume, 0.0001f);
            Assert.IsFalse(PortAudio.LastPlayedLoop);

            var plays = PortAudio.PlayProbeCount;
            fx.Tick();
            fx.Tick();
            Assert.AreEqual(plays, PortAudio.PlayProbeCount, "payout must not double-fire");
        }

        [Test]
        public void Inactive_StopsBoth_AndClearShotFxStops()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 2000);
            fx.Tick();
            fx.Tick();
            Assert.IsTrue(ScoreGainSlotAudio.SpinPlaying);

            // Drain until inactive.
            while (fx.ScoreGainFx.Active)
                fx.Tick();

            Assert.IsFalse(ScoreGainSlotAudio.SpinPlaying);
            Assert.IsFalse(ScoreGainSlotAudio.PayoutStarted);

            fx.StartScoreGain(10, 2000);
            fx.Tick();
            fx.Tick();
            Assert.IsTrue(ScoreGainSlotAudio.SpinPlaying);
            fx.ClearShotFx();
            Assert.IsFalse(fx.ScoreGainFx.Active);
            Assert.IsFalse(ScoreGainSlotAudio.SpinPlaying);
            Assert.IsFalse(ScoreGainSlotAudio.PayoutStarted);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        public void RealtimeTick_SlotPayoutFiresWhenRemainingCrosses60(float dt)
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 1000);
            var life = fx.ScoreGainFx.Life;
            Assert.AreEqual(150, life);

            // Spin while remaining > 60 → age < 90. Drive to remaining == 61 (age 89).
            var t = 0f;
            var target = 89f / 60f;
            while (t + 1e-8f < target)
            {
                var slice = System.Math.Min(dt, target - t);
                fx.Tick(slice);
                t += slice;
            }

            Assert.AreEqual(89, fx.ScoreGainFx.Age);
            Assert.AreEqual(61, life - fx.ScoreGainFx.Age);
            Assert.IsTrue(ScoreGainSlotAudio.SpinPlaying);
            PortAudio.ResetPlayProbe();

            // One more GMS step: remaining 60 → stop spin, one-shot payout.
            fx.Tick(1f / 60f);
            Assert.AreEqual(60, life - fx.ScoreGainFx.Age);
            Assert.IsFalse(ScoreGainSlotAudio.SpinPlaying);
            Assert.IsTrue(ScoreGainSlotAudio.PayoutStarted);
            Assert.AreEqual(ScoreGainSlotAudio.PayoutName, PortAudio.LastPlayedName);

            var plays = PortAudio.PlayProbeCount;
            fx.Tick(dt);
            fx.Tick(dt);
            Assert.AreEqual(plays, PortAudio.PlayProbeCount, "payout must not double-fire across realtime ticks");
        }

        [Test]
        public void LargeRealtimeDt_DoesNotSkipPayoutThreshold()
        {
            var fx = new GameplayUiFxStore();
            fx.StartScoreGain(0, 1000);
            // Jump across many steps including remaining==60 in one call; Sync per step.
            // 2.0s = 120 frames into life 150 → still active, but past the payout trigger.
            fx.Tick(2.0f);
            Assert.IsTrue(ScoreGainSlotAudio.PayoutStarted);
            Assert.IsFalse(ScoreGainSlotAudio.SpinPlaying);
            Assert.IsTrue(fx.ScoreGainFx.Active);
            Assert.AreEqual(120, fx.ScoreGainFx.Age);
            fx.Tick(0.5f); // remaining 30 frames → end
            Assert.IsFalse(fx.ScoreGainFx.Active);
        }
    }
}
