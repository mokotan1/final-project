using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using NUnit.Framework;
using UnityEngine;

namespace CushionChallenge.Tests.EditMode
{
    /// <summary>
    /// GMS obj_cue Step_0: aim_direction = point_direction(mouse, player);
    /// physics_shoot uses lengthdir_x/y(power, aim_direction).
    /// </summary>
    public class CueAimDirectionParityTests
    {
        static readonly Vector2 Player = new(640f, 360f);

        // mouse = player + (dragDx, dragDy); room y-down. GMS aim = point_direction(mouse, player).
        [TestCase(-1f, 0f, 0f, TestName = "East_DragWest")]
        [TestCase(0f, 1f, 90f, TestName = "North_DragSouth")]
        [TestCase(1f, 0f, 180f, TestName = "West_DragEast")]
        [TestCase(0f, -1f, 270f, TestName = "South_DragNorth")]
        public void CardinalAim_MatchesGmsPointDirectionMouseToPlayer(float dragDx, float dragDy, float expectedDeg)
        {
            var mouse = Player + new Vector2(dragDx, dragDy) * 120f;
            var deg = CueAimController.AimDirectionDegrees(mouse, Player);
            Assert.AreEqual(expectedDeg, NormalizeDeg(deg), 0.01f);
            AssertShotVelocity(mouse, expectedDeg, 12f);
        }

        [TestCase(-1f, 1f, 45f, TestName = "NE_DragSW")]
        [TestCase(1f, 1f, 135f, TestName = "NW_DragSE")]
        [TestCase(1f, -1f, 225f, TestName = "SW_DragNE")]
        [TestCase(-1f, -1f, 315f, TestName = "SE_DragNW")]
        public void DiagonalAim_MatchesGmsPointDirectionMouseToPlayer(float dragDx, float dragDy, float expectedDeg)
        {
            var mouse = Player + new Vector2(dragDx, dragDy) * 100f;
            var deg = CueAimController.AimDirectionDegrees(mouse, Player);
            Assert.AreEqual(expectedDeg, NormalizeDeg(deg), 0.01f);
            AssertShotVelocity(mouse, expectedDeg, 9f);
        }

        [Test]
        public void DragReleaseShotDirection_UsesMouseToPlayerNotPlayerToMouse()
        {
            // Pull cue to the left of the ball → GMS sends the ball right (0°).
            var mouse = new Vector2(Player.x - 160f, Player.y);
            var dir = CueAimController.ShotDirectionRoom(mouse, Player);
            Assert.Greater(dir.x, 0f, "Release must shoot away from the drag (mouse→player), not toward the mouse.");
            Assert.AreEqual(0f, dir.y, 0.001f);

            var go = new GameObject("CueDirBall", typeof(CircleCollider2D), typeof(BilliardBallMotor));
            try
            {
                var motor = go.GetComponent<BilliardBallMotor>();
                motor.Shoot(dir, 10f);
                var expected = GameConstants.LengthDir(0f, 10f);
                Assert.AreEqual(expected.x, motor.Velocity.x, 0.001f);
                Assert.AreEqual(expected.y, motor.Velocity.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(1600, 900)]
        [TestCase(1280, 800)]
        public void ScreenToRoomAim_PreservesCardinalShotUnderViewScaling(int screenW, int screenH)
        {
            var camGo = new GameObject("CueAimCam");
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = GameConstants.TargetHeight * 0.5f;
                cam.transform.position = new Vector3(GameConstants.TargetWidth * 0.5f, GameConstants.TargetHeight * 0.5f, -10f);
                cam.pixelRect = new Rect(0, 0, screenW, screenH);

                // Display-space point left of the player visual → room mouse west → shot east.
                var playerDisp = GameMakerDisplay.ToDisplay(Player);
                var displayMouse = new Vector3(playerDisp.x - 150f, playerDisp.y, 0f);
                var screen = DisplayPointToScreen(cam, displayMouse);
                var roomMouse = CueAimController.ScreenPointerToRoom(cam, screen);

                Assert.AreEqual(0f, NormalizeDeg(CueAimController.AimDirectionDegrees(roomMouse, Player)), 0.5f,
                    $"screen {screenW}x{screenH} must keep eastbound GMS aim");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
            }
        }

        static void AssertShotVelocity(Vector2 mouse, float expectedDeg, float power)
        {
            var dir = CueAimController.ShotDirectionRoom(mouse, Player);
            var go = new GameObject("CueAssertBall", typeof(CircleCollider2D), typeof(BilliardBallMotor));
            try
            {
                var motor = go.GetComponent<BilliardBallMotor>();
                motor.Shoot(dir, power);
                var expected = GameConstants.LengthDir(expectedDeg, power);
                Assert.AreEqual(expected.x, motor.Velocity.x, 0.001f);
                Assert.AreEqual(expected.y, motor.Velocity.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static Vector2 DisplayPointToScreen(Camera cam, Vector3 displayPoint)
        {
            var sp = cam.WorldToScreenPoint(displayPoint);
            return new Vector2(sp.x, sp.y);
        }

        static float NormalizeDeg(float deg)
        {
            deg %= 360f;
            if (deg < 0f) deg += 360f;
            return deg;
        }
    }
}
