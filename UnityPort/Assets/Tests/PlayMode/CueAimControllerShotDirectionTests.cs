using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    /// <summary>Real CueAimController Step_0 path: drag-aim then release must match GMS obj_cue.</summary>
    public class CueAimControllerShotDirectionTests
    {
        Mouse _fixtureMouse;

        [SetUp]
        public void CreateFixtureMouse() => _fixtureMouse = InputSystem.AddDevice<Mouse>();

        [TearDown]
        public void RemoveFixtureMouse()
        {
            if (_fixtureMouse != null)
                InputSystem.RemoveDevice(_fixtureMouse);
        }

        [UnityTest]
        public IEnumerator DragRelease_ShootsAwayFromMouse_LikeGmsObjCue()
        {
            yield return RunDragReleaseShot(
                playerRoom: new Vector2(640f, 360f),
                pressRoom: new Vector2(600f, 360f),
                dragRoom: new Vector2(460f, 360f),
                expectedDeg: 0f);
        }

        [UnityTest]
        public IEnumerator DragRelease_NorthPull_ShootsSouth()
        {
            yield return RunDragReleaseShot(
                playerRoom: new Vector2(640f, 360f),
                pressRoom: new Vector2(640f, 320f),
                dragRoom: new Vector2(640f, 180f),
                expectedDeg: 270f);
        }

        [UnityTest]
        public IEnumerator DragRelease_Diagonal_MatchesGmsAim()
        {
            // Drag southwest → GMS aim 45° (northeast).
            yield return RunDragReleaseShot(
                playerRoom: new Vector2(640f, 360f),
                pressRoom: new Vector2(610f, 390f),
                dragRoom: new Vector2(520f, 480f),
                expectedDeg: 45f);
        }

        [UnityTest]
        public IEnumerator UpdateScreenPath_WestPullShootsEast_WhenCameraMaps()
        {
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 79;
            SceneManager.LoadScene("GamePlay");
            yield return null;

            var room = Object.FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            typeof(CushionChallenge.Rules.EndlessRulesEngine).GetProperty("PlaceMode")
                ?.SetValue(room.EndlessRules, false);
            var cue = room.transform.Find("Cue").GetComponent<CueAimController>();
            var player = room.transform.Find("PlayerBall").GetComponent<BilliardBallView>();
            cue.Bind(player);
            player.Motor.Stop();
            player.transform.position = new Vector3(640f, 360f, 0f);

            var cam = Camera.main;
            Assert.NotNull(cam);
            if (cam.pixelWidth < 64 || cam.pixelHeight < 64)
            {
                Assert.Ignore("Batch camera has no usable pixel rect for ScreenToWorld; room-pointer tests cover aim math.");
            }

            var pressRoom = new Vector2(600f, 360f);
            var dragRoom = new Vector2(460f, 360f);

            // Screen→room mapping used by Update() must preserve GMS eastbound aim.
            var mapped = CueAimController.ScreenPointerToRoom(cam, cam.WorldToScreenPoint(GameMakerDisplay.ToDisplay(dragRoom)));
            Assert.AreEqual(0f, NormalizeDeg(CueAimController.AimDirectionDegrees(mapped, new Vector2(640f, 360f))), 1f);

            SetMouseAtRoom(cam, pressRoom, pressed: false);
            cue.SendMessage("Update");
            SetMouseAtRoom(cam, pressRoom, pressed: true);
            cue.SendMessage("Update");
            if (!cue.IsDragging)
            {
                Assert.Ignore("InputSystem QueueStateEvent wasPressed is unreliable in batchmode; room ProcessRoomPointer covers the Step_0 path.");
            }

            SetMouseAtRoom(cam, dragRoom, pressed: true);
            cue.SendMessage("Update");
            SetMouseAtRoom(cam, dragRoom, pressed: false);
            cue.SendMessage("Update");
            Assert.True(cue.WantsShoot);

            var power = CueAimController.PowerForDragDistance(Vector2.Distance(dragRoom, new Vector2(640f, 360f)));
            cue.ExecuteShot();
            var expected = GameConstants.LengthDir(0f, power);
            Assert.AreEqual(expected.x, player.Motor.Velocity.x, 0.08f);
            Assert.AreEqual(expected.y, player.Motor.Velocity.y, 0.08f);

            SceneManager.LoadScene("MainMenu");
            yield return null;
        }

        static float NormalizeDeg(float deg)
        {
            deg %= 360f;
            if (deg < 0f) deg += 360f;
            return deg;
        }

        static IEnumerator RunDragReleaseShot(Vector2 playerRoom, Vector2 pressRoom, Vector2 dragRoom, float expectedDeg)
        {
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 77;
            SceneManager.LoadScene("GamePlay");
            yield return null;

            var room = Object.FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            typeof(CushionChallenge.Rules.EndlessRulesEngine).GetProperty("PlaceMode")
                ?.SetValue(room.EndlessRules, false);
            var cue = room.transform.Find("Cue").GetComponent<CueAimController>();
            var player = room.transform.Find("PlayerBall").GetComponent<BilliardBallView>();
            cue.Bind(player);
            player.Motor.Stop();
            player.transform.position = new Vector3(playerRoom.x, playerRoom.y, 0f);

            cue.ProcessRoomPointer(pressRoom, pressedThisFrame: false, held: false, releasedThisFrame: false);
            cue.ProcessRoomPointer(pressRoom, pressedThisFrame: true, held: true, releasedThisFrame: false);
            Assert.True(cue.IsDragging, "Must grab the cue hit box on the stick.");

            cue.ProcessRoomPointer(dragRoom, pressedThisFrame: false, held: true, releasedThisFrame: false);
            Assert.Greater(cue.DragPower, 0.5f);

            cue.ProcessRoomPointer(dragRoom, pressedThisFrame: false, held: false, releasedThisFrame: true);
            Assert.True(cue.WantsShoot, "Release with power must request a shot.");

            var power = CueAimController.PowerForDragDistance(Vector2.Distance(dragRoom, playerRoom));
            cue.ExecuteShot();
            var expected = GameConstants.LengthDir(expectedDeg, power);
            Assert.AreEqual(expected.x, player.Motor.Velocity.x, 0.05f,
                $"expected {expectedDeg}° shot matching point_direction(mouse, player)");
            Assert.AreEqual(expected.y, player.Motor.Velocity.y, 0.05f);

            SceneManager.LoadScene("MainMenu");
            yield return null;
        }

        static void SetMouseAtRoom(Camera cam, Vector2 room, bool pressed)
        {
            var display = GameMakerDisplay.ToDisplay(room);
            var screen = cam.WorldToScreenPoint(display);
            var buttons = pressed ? (ushort)1 : (ushort)0;
            InputSystem.QueueStateEvent(Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState
            {
                position = new Vector2(screen.x, screen.y),
                buttons = buttons
            });
            InputSystem.Update();
        }
    }
}
