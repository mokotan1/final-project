using System;
using System.Collections.Generic;
using CushionChallenge.Core;
using UnityEngine;

namespace CushionChallenge.UI
{
    public struct CushionFxEntry
    {
        public float X;
        public float Y;
        public int Count;
        public bool Risk;
        public int Age;
        public int Life;
    }

    public struct PayoutFxEntry
    {
        public float X;
        public float Y;
        public int Points;
        public float Multiplier;
        public int Age;
        public int Life;
    }

    public struct ScoreGainFxState
    {
        public bool Active;
        public int From;
        public int Gain;
        public int Age;
        public int Life;
    }

    public struct ScoreVoidFxState
    {
        public bool Active;
        public int From;
        public float X;
        public float Y;
        public int Age;
        public int Life;
    }

    /// <summary>global.cushion_fx / payout_fx / score_*_fx (obj_ui Step aging).</summary>
    public sealed class GameplayUiFxStore
    {
        public readonly List<CushionFxEntry> CushionFx = new();
        public readonly List<PayoutFxEntry> PayoutFx = new();
        public ScoreGainFxState ScoreGainFx;
        public ScoreVoidFxState ScoreVoidFx;

        /// <summary>Fractional GMS frames accrued from realtime deltas (1.0 == one Step).</summary>
        double _gmsFrameCredit;

        public void ClearShotFx()
        {
            ScoreGainFx.Active = false;
            ScoreVoidFx.Active = false;
            PayoutFx.Clear();
            CushionFx.Clear();
            _gmsFrameCredit = 0d;
            ScoreGainSlotAudio.StopAll();
        }

        /// <summary>Advance exactly one GMS Step (1/60 s). Used by EditMode tests and capture menus.</summary>
        public void Tick() => AdvanceOneGmsStep();

        /// <summary>
        /// Advance Age/life on the GMS 60 Hz wall clock, independent of render FPS.
        /// Accrues <c>deltaSeconds * TargetFps</c> frame credit and consumes whole steps,
        /// carrying the fractional remainder. Syncs slot audio after every consumed step.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
                deltaSeconds = 0f;
            // Promote float dt through double so e.g. 0.7f*60 does not stall at 41.99999 frames.
            _gmsFrameCredit += (double)deltaSeconds * GameConstants.TargetFps;
            const double wholeFrameEpsilon = 1e-4d;
            // Cap steps per call so a huge hitch cannot spin forever; leftover stays in credit.
            var maxSteps = 600;
            while (_gmsFrameCredit + wholeFrameEpsilon >= 1d && maxSteps-- > 0)
            {
                _gmsFrameCredit = Math.Max(0d, _gmsFrameCredit - 1d);
                AdvanceOneGmsStep();
            }
        }

        void AdvanceOneGmsStep()
        {
            for (var i = CushionFx.Count - 1; i >= 0; i--)
            {
                var fx = CushionFx[i];
                fx.Age++;
                if (fx.Age >= fx.Life)
                    CushionFx.RemoveAt(i);
                else
                    CushionFx[i] = fx;
            }

            for (var i = PayoutFx.Count - 1; i >= 0; i--)
            {
                var pay = PayoutFx[i];
                pay.Age++;
                if (pay.Age >= pay.Life)
                    PayoutFx.RemoveAt(i);
                else
                    PayoutFx[i] = pay;
            }

            if (ScoreVoidFx.Active)
            {
                ScoreVoidFx.Age++;
                if (ScoreVoidFx.Age >= ScoreVoidFx.Life)
                    ScoreVoidFx.Active = false;
            }

            if (ScoreGainFx.Active)
            {
                ScoreGainFx.Age++;
                if (ScoreGainFx.Age >= ScoreGainFx.Life)
                    ScoreGainFx.Active = false;
            }

            // GMS obj_ui Step_0: age score_gain_fx first, then drive slot spin/payout voices.
            ScoreGainSlotAudio.Sync(ScoreGainFx);
        }

        public void AddCushionHit(float guiX, float guiY, int count, bool risk)
        {
            CushionFx.Add(new CushionFxEntry
            {
                X = guiX,
                Y = guiY,
                Count = count,
                Risk = risk,
                Age = 0,
                Life = 84
            });
        }

        public void AddPayout(float guiX, float guiY, int points, float multiplier)
        {
            PayoutFx.Add(new PayoutFxEntry
            {
                X = guiX,
                Y = guiY,
                Points = points,
                Multiplier = multiplier,
                Age = 0,
                Life = 72
            });
        }

        public void StartScoreGain(int fromScore, int gain)
        {
            // GMS rules_on_target_hit / story_versus_on_target_hit: big overlay only when gain >= 1000.
            if (gain < 1000)
                return;
            var extraLife = Math.Min(180, (int)Math.Round(45 * Math.Log10(gain / 1000f)));
            ScoreGainFx = new ScoreGainFxState
            {
                Active = true,
                From = fromScore,
                Gain = gain,
                Age = 0,
                Life = 150 + extraLife
            };
        }

        public void StartScoreVoid(int fromPoints, float guiX, float guiY)
        {
            ScoreVoidFx = new ScoreVoidFxState
            {
                Active = true,
                From = fromPoints,
                X = guiX,
                Y = guiY,
                Age = 0,
                Life = 48
            };
            ScoreGainFx.Active = false;
            PayoutFx.Clear();
            CushionFx.Clear();
            ScoreGainSlotAudio.StopAll();
        }

        public int ResolveDisplayScore(int score, int shotPendingPoints)
        {
            var display = score + (shotPendingPoints > 0 ? shotPendingPoints : 0);
            if (ScoreGainFx.Active)
            {
                var t = Mathf.Clamp01(ScoreGainFx.Age / 42f);
                var eased = 1f - Mathf.Pow(1f - t, 4f);
                display = ScoreGainFx.From + Mathf.RoundToInt(ScoreGainFx.Gain * eased);
            }

            if (ScoreVoidFx.Active)
            {
                var t = Mathf.Clamp01(ScoreVoidFx.Age / (float)Mathf.Max(1, ScoreVoidFx.Life));
                display += Mathf.RoundToInt(ScoreVoidFx.From * (1f - t) * (1f - t));
            }

            return display;
        }
    }
}
