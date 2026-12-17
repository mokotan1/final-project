using System;
using System.Collections;
using System.IO;
using System.Reflection;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Rules;
using CushionChallenge.Story;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CushionChallenge.UI
{
    /// <summary>Opt-in standalone screenshot fixtures. No save writes or gameplay code substitutions.</summary>
    public sealed class PortFinishCapture : MonoBehaviour
    {
        string _directory;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartCapture()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-portFinishCapture");
            if (index < 0 || index + 1 >= args.Length) return;
            var go = new GameObject("PortFinishCapture");
            DontDestroyOnLoad(go);
            go.AddComponent<PortFinishCapture>()._directory = args[index + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(_directory);
            Application.runInBackground = true;
            Screen.SetResolution(1280, 720, false);
            yield return new WaitForSecondsRealtime(4f); // Let the standalone splash finish before sampling the backbuffer.
            if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
            var fixtureMouse = InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(fixtureMouse, new MouseState { position = new Vector2(0, 720) });
            InputSystem.Update(); // Fixed GUI pointer (0,0); never move the operating-system cursor.
            SceneManager.LoadScene("MainMenu");
            yield return Frames(8);
            var menu = FindFirstObjectByType<GameMakerMainMenu>();
            menu.TestShowTitleView();
            yield return Shot("menu");
            menu.TestShowModeSelectView();
            yield return Shot("mode-select");

            SessionRequest.PendingMode = GameModeKind.StoryFiftyRound;
            SessionRequest.StoryIntroMatch = true;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var room = FindFirstObjectByType<GameRoomController>();
            room.enabled = false; // Fixed snapshot state: prevent AI/timer races, leave presentation running.
            var story = room.StorySession;
            story.Dialogue.ShowMain("RULE-01", "Bartender", "50합 동안 더 높은 점수를 낸 쪽이 이깁니다.", 999f);
            yield return Shot("story-hud");
            story.Dialogue.Skip();
            Set(story, "PlayerScore", 2400);
            Set(story, "AiScore", 1600);
            Set(story, "CurrentTurn", StoryTurnSide.Player);
            story.BreakPending = false;
            yield return Shot("shop");
            var settings = SettingsPanel.Create(room.transform);
            settings.Show();
            yield return Shot("settings");
            settings.Hide();
            Set(story, "MatchOver", true);
            Set(story, "Winner", 0);
            Set(story, "CompletedPairs", 50);
            Set(story, "ResultDialogue", StoryVersusSession.BuildResultDialogue(0));
            yield return Shot("match-over");
            Set(story, "MatchOver", false);
            Set(story, "FiftyRoundMatch", false);
            story.IntroMatch = false;
            story.LastAiPredictedCushions = 3;
            Set(story, "LastAiActualCushions", 4);
            Set(story, "LastAiPoints", 1600);
            Set(story, "LastAiHasResult", true);
            yield return Shot("story-standard");

            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            room = FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            room.EndlessRules.Items.FoulCount = 2;
            room.GetType().GetMethod("ApplyEndlessSpawnLayout", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(room, new object[] { new System.Random(4242) });
            Set(room.EndlessRules, "PlaceMode", false);
            Set(room.EndlessRules, "Score", 2400);
            Set(room.EndlessRules, "BestScore", 1005370);
            room.EndlessRules.Items.Inventory.AddRange(new[] { GameItemKind.Move, GameItemKind.RiskShot, GameItemKind.RemoveFoul });
            room.transform.Find("PlayerBall").position = new Vector3(380, 350);
            room.transform.Find("TargetBall").position = new Vector3(640, 260);
            room.transform.Find("FoulBallA").position = new Vector3(520, 480);
            room.transform.Find("FoulBallB").position = new Vector3(760, 480);
            yield return Shot("inventory");
            Set(room.EndlessRules, "RewardChoiceOpen", true);
            yield return Shot("reward");
            Set(room.EndlessRules, "RewardChoiceOpen", false);
            var ui = room.GetComponent<GameMakerGameplayUi>();
            ui.OnEndlessCushionHit(new Vector2(400, 240), 3, false);
            ui.OnEndlessTargetHit(new Vector2(640, 260), 1600, 4, false, 2400);
            yield return Shot("score-fx");
            var motionDirectory = Path.Combine(_directory, "motion-frames");
            Directory.CreateDirectory(motionDirectory);
            room.transform.Find("PlayerBall").GetComponent<CushionChallenge.Physics.BilliardBallMotor>().Shoot(Vector2.right, 12);
            for (var frame = 0; frame < 30; frame++)
            {
                yield return new WaitForSecondsRealtime(1f / 15f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(motionDirectory, frame.ToString("D3") + ".png"));
            }
            File.WriteAllText(Path.Combine(_directory, "CAPTURE.txt"), "Unity standalone, 1280x720. Deterministic injected presentation fixtures; room update disabled to hold state. Menu/mode use normal view methods. Not a natural full-match playthrough.\n");
            Application.Quit(0);
        }

        static void Set(object target, string property, object value) =>
            target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance).SetValue(target, value);

        IEnumerator Shot(string name)
        {
            yield return Frames(4);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_directory, name + ".png"));
            var room = FindFirstObjectByType<GameRoomController>();
            if (room != null)
            {
                var diagnostic = "";
                foreach (var renderer in room.GetComponentsInChildren<SpriteRenderer>(true))
                    diagnostic += renderer.transform.parent.name + "/" + renderer.name + " active=" + renderer.gameObject.activeInHierarchy
                        + " enabled=" + renderer.enabled + " visible=" + renderer.isVisible + " position=" + renderer.transform.position
                        + " bounds=" + renderer.bounds + " sprite=" + renderer.sprite?.name + " tint=" + renderer.color + "\n";
                File.WriteAllText(Path.Combine(_directory, name + "-renderers.txt"), diagnostic);
            }
            yield return Frames(4);
        }

        static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++) yield return null;
        }
    }
}
