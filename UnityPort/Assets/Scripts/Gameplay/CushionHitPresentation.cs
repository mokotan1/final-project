using CushionChallenge.Core;
using CushionChallenge.UI;
using UnityEngine;

namespace CushionChallenge.Gameplay
{
    /// <summary>
    /// GMS cushion / payout / foul / shot SFX + cushion_fx push rules
    /// (scr_physics, scr_audio, rules_on_cushion_hit / story_versus_on_cushion_hit).
    /// </summary>
    public static class CushionHitPresentation
    {
        public const float CushionVolume = 0.42f;
        public const float ShotVolume = 0.65f;
        public const float PayoutVolume = 0.7f;
        public const float FoulVolume = 0.95f;

        public static bool TryPresent(
            bool acceptedByRules,
            int cushionCount,
            bool risk,
            Vector2 roomPos,
            GameplayUiFxStore fx)
        {
            if (!acceptedByRules || fx == null)
                return false;

            fx.AddCushionHit(roomPos.x, roomPos.y, cushionCount, risk);
            PortAudio.PlaySfx("snd_cushion", CushionVolume, PortAudio.CushionPitch(cushionCount));
            return true;
        }

        public static void PlayShotSfx() => PortAudio.PlaySfx("snd_shot", ShotVolume);

        public static void PlayTargetPayoutSfx() => PortAudio.PlaySfx("snd_payout", PayoutVolume);

        public static void PlayFoulSfx(bool riskWipe) =>
            PortAudio.PlaySfx(riskWipe ? "snd_risk_wipe" : "snd_foul", FoulVolume);
    }
}
