using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>GMS obj_cue Draw_0 first-cushion aim guide while charging.</summary>
    public class CueAimGuideParityTests
    {
        static readonly Vector2 Player = new(640f, 360f);

        [Test]
        public void GuideInactive_WhenNotDraggingOrZeroPower()
        {
            Assert.IsFalse(CueAimGuideMath.TryCompute(Player, aimDirectionDeg: 0f, dragPower: 0f, out _));
            Assert.IsFalse(CueAimGuideMath.TryCompute(Player, 0f, 8f, out _, dragging: false));
        }

        [Test]
        public void GuideEast_EndsAtRightCushionInset_WhenPowerHighEnough()
        {
            // High power → stopping distance exceeds table; line ends at right cloth edge − radius.
            Assert.IsTrue(CueAimGuideMath.TryCompute(Player, aimDirectionDeg: 0f, dragPower: 18f, out var guide));
            Assert.IsTrue(guide.HitsCushion);
            Assert.AreEqual(GameConstants.TableRight - GameConstants.BallRadius, guide.End.x, 0.01f);
            Assert.AreEqual(Player.y, guide.End.y, 0.01f);
            Assert.AreEqual(Player, guide.Start);
        }

        [Test]
        public void GuideWest_EndsAtLeftCushionInset()
        {
            Assert.IsTrue(CueAimGuideMath.TryCompute(Player, 180f, 18f, out var guide));
            Assert.IsTrue(guide.HitsCushion);
            Assert.AreEqual(GameConstants.TableLeft + GameConstants.BallRadius, guide.End.x, 0.01f);
        }

        [Test]
        public void GuideNorth_EndsAtTopCushionInset_UsingLengthDirYDown()
        {
            // GMS aim 90° → lengthdir_y negative in math, room y decreases toward table top.
            Assert.IsTrue(CueAimGuideMath.TryCompute(Player, 90f, 18f, out var guide));
            Assert.IsTrue(guide.HitsCushion);
            Assert.AreEqual(GameConstants.TableTop + GameConstants.BallRadius, guide.End.y, 0.01f);
            Assert.AreEqual(Player.x, guide.End.x, 0.01f);
        }

        [Test]
        public void LowPower_StopsShortOfCushion_NoHitMarker()
        {
            // drag_power just above stop_speed → tiny stopping distance, no cushion mark.
            Assert.IsTrue(CueAimGuideMath.TryCompute(Player, 0f, 0.2f, out var guide));
            Assert.IsFalse(guide.HitsCushion);
            Assert.Less(guide.End.x, GameConstants.TableRight - GameConstants.BallRadius - 1f);
            Assert.Greater(guide.Distance, 0f);
        }

        [Test]
        public void StoppingDistance_MatchesGmsFrictionSeries()
        {
            const float power = 12f;
            const float friction = GameConstants.BallFriction;
            const float stop = GameConstants.BallStopSpeed;
            var steps = Mathf.Max(0, Mathf.CeilToInt((power - stop) / Mathf.Max(friction, 0.0001f)));
            var expected = Mathf.Max(0f, steps * power - friction * steps * (steps + 1) * 0.5f);
            Assert.AreEqual(expected, CueAimGuideMath.StoppingDistance(power, friction, stop), 0.0001f);
        }

        [Test]
        public void CueAimController_ExposesGuideOnlyWhileDraggingWithPower()
        {
            var go = new GameObject("GuideCue");
            try
            {
                var cue = go.AddComponent<CueAimController>();
                var ball = new GameObject("Player");
                ball.transform.position = Player;
                var view = ball.AddComponent<BilliardBallView>();
                cue.Bind(view);

                Assert.IsFalse(cue.TryGetAimGuide(out _));

                cue.ApplyCaptureDrag(Player + new Vector2(-160f, 0f));
                Assert.IsTrue(cue.IsDragging);
                Assert.Greater(cue.DragPower, 0f);
                Assert.IsTrue(cue.TryGetAimGuide(out var guide));
                Assert.AreEqual(0f, Mathf.Atan2(-(guide.End.y - Player.y), guide.End.x - Player.x) * Mathf.Rad2Deg, 1f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                var leftover = GameObject.Find("Player");
                if (leftover != null)
                    Object.DestroyImmediate(leftover);
            }
        }
    }
}
