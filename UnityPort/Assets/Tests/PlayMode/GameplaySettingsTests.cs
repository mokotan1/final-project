using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using CushionChallenge.Rules;
using CushionChallenge.Story;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class GameplaySettingsTests
    {
        Mouse _fixtureMouse;

        [SetUp]
        public void CreateFixtureMouse() => _fixtureMouse = InputSystem.AddDevice<Mouse>();

        [TearDown]
        public void RemoveFixtureMouse()
        {
            GameMakerMenuScreenSize.ClearCaptureSize();
            if (_fixtureMouse != null) InputSystem.RemoveDevice(_fixtureMouse);
        }

        [UnityTest]
        public IEnumerator EndlessCueDragCrossesInventoryButSettingsCancelIt() =>
            VerifyItemDrag(GameModeKind.Endless);

        [UnityTest]
        public IEnumerator StoryCueDragCrossesShopButDialogueCancelsIt() =>
            VerifyItemDrag(GameModeKind.StoryFiftyRound);

        IEnumerator VerifyItemDrag(GameModeKind mode)
        {
            bool storyMode = mode == GameModeKind.StoryFiftyRound;
            SessionRequest.PendingMode = mode;
            SessionRequest.StoryIntroMatch = storyMode;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var room = Object.FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            var cue = room.GetComponentInChildren<CueAimController>();
            var ui = room.GetComponent<GameMakerGameplayUi>();
            var settings = room.GetComponentInChildren<SettingsPanel>();
            var player = room.transform.Find("PlayerBall").GetComponent<BilliardBallView>();
            player.Motor.Stop();
            player.transform.position = new Vector3(620, 450);
            cue.Bind(player);
            if (storyMode)
            {
                var story = room.StorySession;
                story.BreakPending = story.BreakAssignDialoguePending = false;
                story.Dialogue.Skip();
                story.AssignBreakBreaker(StoryTurnSide.Player);
                Assert.True(story.IsHumanTurn());
            }
            else
            {
                Assert.True(room.EndlessRules.TryFinishPlaceMode(player.transform.position, true));
                room.EndlessRules.Items.Inventory.AddRange(new[] { GameItemKind.Move, GameItemKind.RiskShot, GameItemKind.RemoveFoul });
            }

            // (620,670) lies in the third inventory slot and the second shop slot.
            // Feed both the room pointer and the GUI's real Mouse.current hit test.
            GameMakerMenuScreenSize.SetCaptureSize(1280, 720);
            void Pointer(int y, bool press = false, bool release = false)
            {
                var screen = new Vector2(620, 720 - y);
                InputState.Change(_fixtureMouse, new MouseState { position = screen }.WithButton(MouseButton.Left, !release),
                    InputUpdateType.Dynamic);
                _fixtureMouse.MakeCurrent();
                var pointer = new Vector2(620, y);
                Assert.AreEqual(pointer, GameMakerUiLayout.GuiMouse());
                cue.ProcessRoomPointer(pointer, press, !release, release);
            }

            Pointer(670, press: true);
            Assert.True(ui.BlocksCueDrag());
            Assert.False(cue.IsDragging);
            Pointer(540);
            Pointer(540, release: true);
            Assert.False(cue.WantsShoot, "Dragging out of an item never starts a shot.");

            Pointer(540, press: true);
            Assert.True(cue.IsDragging);
            try
            {
                if (storyMode) room.StorySession.Dialogue.ShowMain("TEST", "Bartender", "Wait", 5);
                else settings.Show();
                Pointer(670);
                Assert.True(ui.BlocksCueDrag(dragging: true));
                Assert.False(cue.IsDragging);
                Assert.Zero(cue.DragPower);
            }
            finally
            {
                if (storyMode) room.StorySession.Dialogue.Skip();
                else settings.Hide();
            }
            Pointer(540, release: true);
            Assert.False(cue.WantsShoot);

            Pointer(540, press: true);
            Assert.AreEqual(6.75f, cue.DragPower, .001f);
            Pointer(670);
            Assert.True(cue.IsDragging);
            Assert.True(cue.TryGetPowerNormalized(out var power));
            Assert.AreEqual(16.5f / 18f, power, .001f);
            Pointer(670, release: true);
            Assert.True(cue.WantsShoot, "Releasing over an item must still request a shot.");
            cue.ExecuteShot();
            Assert.AreEqual(-16.5f, player.Motor.Velocity.y, .001f);
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StoryDialogueBlocksCueAndMatchOverHidesIt()
        {
            SessionRequest.PendingMode = GameModeKind.StoryFiftyRound;
            SessionRequest.StoryIntroMatch = true; // Opening dialogue prevents an AI shot before the fixture holds the room.
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var room = Object.FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            var story = room.StorySession;
            story.BreakPending = story.BreakAssignDialoguePending = false;
            var ui = room.GetComponent<GameMakerGameplayUi>();
            var cue = room.transform.Find("Cue").GetComponent<CueAimController>();
            var canDrag = typeof(CueAimController).GetMethod("CanDragCue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var renderer = room.transform.Find("Cue/GmVisual").GetComponent<SpriteRenderer>();
            story.Dialogue.ShowMain("INPUT-LOCK", "Bartender", "Wait", 10);
            ui.Press.PressStart("shop2");
            yield return null;
            Assert.True(ui.BlocksCueDrag(), "Dialogue must block cue outside the shop strip too.");
            Assert.False((bool)canDrag.Invoke(cue, null));
            Assert.AreEqual(0, ui.Press.PressFrames, "Do not retain a queued shop purchase through dialogue.");
            story.Dialogue.Skip();
            yield return null;
            Assert.NotNull(cue.Player, "Fixture cue must be bound.");
            Assert.NotNull(Camera.main, "Fixture needs the gameplay camera.");
            Assert.False(story.PlaceMode);
            foreach (var ball in Object.FindObjectsByType<BilliardBallMotor>(FindObjectsSortMode.None))
                Assert.False(ball.IsMoving, "Fixture ball still moving: " + ball.name);
            Assert.NotNull(Mouse.current, "Batch runs need a synthetic pointer to draw the cue.");
            Assert.True(renderer.enabled, "Fixture must show cue before match ends.");
            typeof(CushionChallenge.Story.StoryVersusSession).GetProperty("MatchOver").SetValue(story, true);
            yield return null;
            Assert.False(renderer.enabled, "Result strip must not leave cue on table.");
            SceneManager.LoadScene("MainMenu");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsFreezeBallMotionAndBlockCueUntilClosed()
        {
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var room = Object.FindFirstObjectByType<GameRoomController>();
            var settings = room.GetComponentInChildren<SettingsPanel>();
            Assert.NotNull(settings);
            var motor = room.transform.Find("PlayerBall").GetComponent<BilliardBallMotor>();
            motor.Shoot(Vector2.right, 10);
            settings.Show();
            var position = motor.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(motor.transform.position, Is.EqualTo(position));
            Assert.True(room.GetComponent<GameMakerGameplayUi>().BlocksCueDrag());
            Assert.True(settings.GetComponentInChildren<GameMakerSettingsView>(true).gameObject.activeSelf);
            settings.Hide();
            yield return new WaitForFixedUpdate();
            Assert.Greater(motor.transform.position.x, position.x);
            SceneManager.LoadScene("MainMenu");
            yield return null;
            Assert.False(SettingsPanel.IsOpen, "Pause state must not survive scene unload.");
        }
    }
}
