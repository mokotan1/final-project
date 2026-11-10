using CushionChallenge.Core;

namespace CushionChallenge.UI
{
    /// <summary>
    /// GMS obj_ui Step_0 big-score slot voices: snd_slot_spin (loop) while remaining &gt; 60,
    /// then snd_slot_payout once. Also stopped on ClearShotFx / ESC settings / result overlay.
    /// </summary>
    public static class ScoreGainSlotAudio
    {
        public const string SpinName = "snd_slot_spin";
        public const string PayoutName = "snd_slot_payout";
        public const float SpinVolume = 0.75f;
        public const float PayoutVolume = 0.95f;

        static bool _payoutStarted;
        static bool _armed;

        public static bool PayoutStarted => _payoutStarted;
        public static bool SpinPlaying => PortAudio.IsLoopPlaying(SpinName);

        public static void ResetForTests()
        {
            StopAll();
            PortAudio.ResetPlayProbe();
        }

        public static void StopAll()
        {
            if (!_armed && !_payoutStarted && !PortAudio.IsLoopPlaying(SpinName))
            {
                _payoutStarted = false;
                return;
            }

            PortAudio.StopSfx(SpinName);
            PortAudio.StopSfx(PayoutName);
            _payoutStarted = false;
            _armed = false;
        }

        /// <summary>Call after ScoreGainFx age step (matches GMS Step order).</summary>
        public static void Sync(in ScoreGainFxState fx)
        {
            var visible = fx.Active;
            if (visible && fx.Age <= 1)
            {
                PortAudio.StopSfx(SpinName);
                PortAudio.StopSfx(PayoutName);
                _payoutStarted = false;
                _armed = true;
            }

            if (visible)
            {
                _armed = true;
                var remaining = fx.Life - fx.Age;
                if (remaining > 60 && !_payoutStarted)
                {
                    if (!PortAudio.IsLoopPlaying(SpinName))
                        PortAudio.PlayLoop(SpinName, SpinVolume);
                }
                else
                {
                    if (PortAudio.IsLoopPlaying(SpinName))
                        PortAudio.StopSfx(SpinName);
                    if (!_payoutStarted)
                    {
                        PortAudio.PlaySfx(PayoutName, PayoutVolume);
                        _payoutStarted = true;
                    }
                }
            }
            else if (_armed || _payoutStarted || PortAudio.IsLoopPlaying(SpinName))
            {
                StopAll();
            }
        }
    }
}
