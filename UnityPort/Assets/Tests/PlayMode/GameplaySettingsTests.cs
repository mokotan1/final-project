using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using CushionChallenge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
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
            if (_fixtureMouse != null) InputSystem.RemoveDevice(_fixtureMouse);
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
