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
    }
}
