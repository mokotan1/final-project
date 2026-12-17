#if BARTENDER_CAPTURE
using System;
using System.IO;
using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CushionChallenge.UI
{
    // Only the opt-in preview player includes this driver. No PlayerPrefs writes or desktop input.
    public sealed class BartenderPreviewCapture : MonoBehaviour
    {
        string _directory;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bartenderPreview");
            if (i < 0 || i + 1 >= args.Length) return;
            var root = new GameObject("BartenderPreview");
            DontDestroyOnLoad(root);
            root.AddComponent<BartenderPreviewCapture>()._directory = args[i + 1];
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Path.Combine(_directory, "frames"));
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(3);
            Time.captureFramerate = 24;
            SceneManager.LoadScene("StoryIntro");
            yield return null;
            var intro = FindFirstObjectByType<StoryIntroController>();
            for (int f = 0; f < 144; f++)
            {
                if (f == 48) intro.Choose(0);
                if (f == 132) intro.Advance();
                yield return Grab(f);
            }
            SessionRequest.PendingMode = GameModeKind.StoryFiftyRound;
            SessionRequest.StoryIntroMatch = true;
            SceneManager.LoadScene("GamePlay");
            yield return null;
            var room = FindFirstObjectByType<GameRoomController>();
            room.enabled = false;
            var lines = room.StorySession.Dialogue;
            for (int f = 144; f < 264; f++)
            {
                if (f == 144) lines.ShowMain("BREAK-ASSIGN", "Bartender", "첫 공은 제가 칠게요. 잘 보세요.", 10);
                if (f == 192) lines.ShowMain("EVT-PLAYER-HIGH-01", "Bartender", "그 길을 보셨네요. 저도 거길 봤는데.", 10);
                if (f == 228) lines.ShowMain("EVT-BARTENDER-MISS-01", "Bartender", "내가 이걸 놓치네.", 10);
                yield return Grab(f);
            }
            for (int i = 0; i < 4; i++) yield return null;
            Application.Quit();
        }

        IEnumerator Grab(int f)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_directory, "frames", f.ToString("D3") + ".png"));
        }
    }
}
#endif
