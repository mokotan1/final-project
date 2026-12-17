#if BARTENDER_CAPTURE
using System;
using System.Collections;
using System.IO;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace CushionChallenge.UI
{
    // Preview build only. Exercise the actual Boot scene and menu input without desktop clicks.
    public sealed class FirstLaunchCapture : MonoBehaviour
    {
        string _output;
        const string Seen = "story.story_intro_seen", Done = "story.story_first_match_done";
        int? _seen, _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-firstLaunchCapture");
            if (index < 0 || index + 1 == args.Length) return;
            var go = new GameObject("FirstLaunchCapture");
            DontDestroyOnLoad(go);
            var driver = go.AddComponent<FirstLaunchCapture>();
            driver._output = args[index + 1];
            if (PlayerPrefs.HasKey(Seen)) driver._seen = PlayerPrefs.GetInt(Seen);
            if (PlayerPrefs.HasKey(Done)) driver._done = PlayerPrefs.GetInt(Done);
            // Only returning guests have a mode board for the optional pose tour.
            PlayerPrefs.SetInt(Seen, Array.IndexOf(args, "-poseTour") >= 0 ? PortSaveStore.CurrentStoryIntroVersion : 0);
            if (driver._done.GetValueOrDefault() != 0) PlayerPrefs.SetInt(Done, 0);
        }

        void OnApplicationQuit()
        {
            if (_seen.HasValue) PlayerPrefs.SetInt(Seen, _seen.Value);
            else PlayerPrefs.DeleteKey(Seen);
            if (_done.HasValue) PlayerPrefs.SetInt(Done, _done.Value);
            else PlayerPrefs.DeleteKey(Done);
            PlayerPrefs.Save();
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Directory.CreateDirectory(Path.Combine(_output, "frames"));
            if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
            var pointer = InputSystem.AddDevice<Mouse>();
            yield return new WaitForSecondsRealtime(4);
            Time.captureFramerate = 24;
            var trace = new System.Text.StringBuilder("frame,scene,title,mode,storyOpening,selection,counterPose,dialoguePose,mouth\n");
            bool tour = Array.IndexOf(Environment.GetCommandLineArgs(), "-poseTour") >= 0;
            // Keep the original tour cues relative to the seated menu at 24 fps.
            const int entryFrames = 132;
            for (int frame = 0; frame < (tour ? 504 : 120) + entryFrames; frame++)
            {
                int f = frame <= 24 ? frame : Mathf.Max(25, frame - entryFrames);
                int start = tour ? 204 : 72;
                var p = f < 36 ? new Vector2(500, 720 - 490) : f >= start - 9 ? new Vector2(1093, 720 - 630) :
                    new Vector2(885, 720 - (tour && f < 95 ? 250 : tour && f < 145 ? 350 : 140));
                var state = new MouseState { position = p };
                bool mode = tour && (f == 51 || f == 103 || f == 155);
                state = state.WithButton(MouseButton.Left, f == 24 || mode || (tour && (f == start || f == 250 || f == 276)));
                InputSystem.QueueStateEvent(pointer, state);
                if (f >= 312) PoseFixture(f);
                yield return null;
                yield return new WaitForEndOfFrame();
                var view = FindFirstObjectByType<GameMakerMainMenuView>();
                var counter = FindFirstObjectByType<CounterBartenderRig>();
                var portrait = FindFirstObjectByType<BartenderRig>();
                trace.AppendLine($"{frame},{SceneManager.GetActiveScene().name},{view?.titleViewRoot.activeSelf},{view?.modeSelectRoot.activeSelf},{view?.storyOpeningRoot.activeSelf},{view?.infoTitle.text},{counter?.PoseIndex},{portrait?.PoseIndex},{counter?.MouthFrame ?? portrait?.MouthFrame}");
                ScreenCapture.CaptureScreenshot(Path.Combine(_output, "frames", $"{frame:D3}.png"));
            }
            File.WriteAllText(Path.Combine(_output, "route.csv"), trace.ToString());
            for (int f = 0; f < 4; f++) yield return null;
            Application.Quit();
        }

        static void PoseFixture(int frame)
        {
            if (frame == 312)
            {
                SessionRequest.PendingMode = GameModeKind.StoryFiftyRound;
                SessionRequest.StoryIntroMatch = true;
                SceneManager.LoadScene("GamePlay");
                return;
            }
            if (frame < 314 || (frame - 314) % 30 != 0) return;
            var room = FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            var story = room.StorySession;
            switch (frame)
            {
                case 314: story.Dialogue.ShowMain("BREAK-ASSIGN", "Bartender", "첫 공은 제가 칠게요. 잘 보세요.", 10); break;
                case 344: story.Dialogue.ShowMain("EVT-BARTENDER-HIGH-01", "Bartender", "어때요? 딱 제가 본 대로죠.", 10); break;
                case 374: story.Dialogue.ShowMain("EVT-BARTENDER-MISS-01", "Bartender", "내가 이걸 놓치네.", 10); break;
                case 404: story.Dialogue.ShowMain("EVT-PLAYER-HIGH-01", "Bartender", "그 길을 보셨네요. 저도 거길 봤는데.", 10); break;
                case 434: story.Dialogue.ShowMain("EVT-PLAYER-SCORE-01", "Bartender", "잘 치셨어요.", 10); break;
                case 464:
                    story.Dialogue.Skip();
                    typeof(StoryVersusSession).GetProperty("CompletedPairs").SetValue(story, 50);
                    typeof(StoryVersusSession).GetProperty("MatchOver").SetValue(story, true);
                    break;
            }
        }
    }
}
#endif
