using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>GMS scr_physics / rules_on_cushion_hit cushion SFX + FX once-per-impact rules.</summary>
    public class CushionHitPresentationTests
    {
        [Test]
        public void CushionPitch_RisesOneSemitonePerHit_CappedAtEight()
        {
            Assert.AreEqual(1f, PortAudio.CushionPitch(1), 0.0001f);
            Assert.AreEqual(Mathf.Pow(2f, 1f / 12f), PortAudio.CushionPitch(2), 0.0001f);
            Assert.AreEqual(Mathf.Pow(2f, 8f / 12f), PortAudio.CushionPitch(9), 0.0001f);
            Assert.AreEqual(Mathf.Pow(2f, 8f / 12f), PortAudio.CushionPitch(99), 0.0001f);
        }

        [Test]
        public void PresentCushionHit_PlaysCushionSfxOnce_WithGmsVolumeAndPitch()
        {
            PortAudio.ResetPlayProbe();
            var fx = new GameplayUiFxStore();
            Assert.IsTrue(CushionHitPresentation.TryPresent(
                acceptedByRules: true, cushionCount: 3, risk: false,
                roomPos: new Vector2(400f, 240f), fx: fx));

            Assert.AreEqual(1, PortAudio.PlayProbeCount);
            Assert.AreEqual("snd_cushion", PortAudio.LastPlayedName);
            Assert.AreEqual(0.42f, PortAudio.LastPlayedVolume, 0.0001f);
            Assert.AreEqual(PortAudio.CushionPitch(3), PortAudio.LastPlayedPitch, 0.0001f);
            Assert.AreEqual(1, fx.CushionFx.Count);
            Assert.AreEqual(3, fx.CushionFx[0].Count);
            Assert.AreEqual(400f, fx.CushionFx[0].X, 0.01f);
        }

        [Test]
        public void PresentCushionHit_Skipped_WhenRulesReject()
        {
            PortAudio.ResetPlayProbe();
            var fx = new GameplayUiFxStore();
            Assert.IsFalse(CushionHitPresentation.TryPresent(
                acceptedByRules: false, cushionCount: 1, risk: false,
                roomPos: new Vector2(1f, 1f), fx: fx));
            Assert.AreEqual(0, PortAudio.PlayProbeCount);
            Assert.AreEqual(0, fx.CushionFx.Count);
        }

        [Test]
        public void TargetAndFoulSfx_MatchGmsVolumes()
        {
            PortAudio.ResetPlayProbe();
            CushionHitPresentation.PlayTargetPayoutSfx();
            Assert.AreEqual("snd_payout", PortAudio.LastPlayedName);
            Assert.AreEqual(0.7f, PortAudio.LastPlayedVolume, 0.0001f);

            PortAudio.ResetPlayProbe();
            CushionHitPresentation.PlayFoulSfx(riskWipe: false);
            Assert.AreEqual("snd_foul", PortAudio.LastPlayedName);
            Assert.AreEqual(0.95f, PortAudio.LastPlayedVolume, 0.0001f);

            PortAudio.ResetPlayProbe();
            CushionHitPresentation.PlayFoulSfx(riskWipe: true);
            Assert.AreEqual("snd_risk_wipe", PortAudio.LastPlayedName);
            Assert.AreEqual(0.95f, PortAudio.LastPlayedVolume, 0.0001f);
        }

        [Test]
        public void ShotSfx_UsesGmsVolume()
        {
            PortAudio.ResetPlayProbe();
            CushionHitPresentation.PlayShotSfx();
            Assert.AreEqual("snd_shot", PortAudio.LastPlayedName);
            Assert.AreEqual(0.65f, PortAudio.LastPlayedVolume, 0.0001f);
        }

        [Test]
        public void AudioClips_PresentInResources()
        {
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/snd_cushion"));
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/snd_payout"));
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/snd_risk_wipe"));
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/snd_foul"));
            Assert.IsNotNull(Resources.Load<AudioClip>("Audio/snd_shot"));
        }
    }
}
