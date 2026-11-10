#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Rules;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CushionChallenge.Editor
{
    public static class ScoreFxCaptureMenu
    {
        public const string RepoOutRoot = @"D:\final_project\docs\devlog\2026-11-10-score-fx";
        public const string MirrorRoot = @"C:\Users\user\score-fx";

        [MenuItem("CushionChallenge/Score FX/Capture Unity Gain+Loss")]
        public static void ArmCapture()
        {
            SessionState.SetBool("ScoreFxCapture.Run", true);
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            if (!EditorApplication.isPlaying)
                EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCapture()
        {
            if (!SessionState.GetBool("ScoreFxCapture.Run", false))
                return;
            SessionState.SetBool("ScoreFxCapture.Run", false);
            var go = new GameObject("ScoreFxCaptureRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ScoreFxCaptureRunner>().Run();
        }

        public static void EnsureDirs()
        {
            Directory.CreateDirectory(Path.Combine(RepoOutRoot, "unity"));
            Directory.CreateDirectory(Path.Combine(RepoOutRoot, "gms"));
            Directory.CreateDirectory(Path.Combine(MirrorRoot, "unity"));
            Directory.CreateDirectory(Path.Combine(MirrorRoot, "gms"));
        }

        public static void MirrorFile(string relativeUnderRoot)
        {
            var src = Path.Combine(RepoOutRoot, relativeUnderRoot);
            var dst = Path.Combine(MirrorRoot, relativeUnderRoot);
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            if (File.Exists(src))
                File.Copy(src, dst, true);
        }
    }

    public sealed class ScoreFxCaptureRunner : MonoBehaviour
    {
        public void Run() => StartCoroutine(Co());

        IEnumerator Co()
        {
            ScoreFxCaptureMenu.EnsureDirs();
            var unityDir = Path.Combine(ScoreFxCaptureMenu.RepoOutRoot, "unity");
            yield return new WaitForSecondsRealtime(0.4f);

            if (SceneManager.GetActiveScene().name != "GamePlay")
            {
                SessionRequest.PendingMode = GameModeKind.Endless;
                SessionRequest.EndlessSpawnSeed = 4242;
                var op = SceneManager.LoadSceneAsync("GamePlay");
                while (op != null && !op.isDone)
                    yield return null;
            }

            yield return null;
            yield return null;
            var room = FindFirstObjectByType<GameRoomController>();
            if (room == null)
            {
                Debug.LogError("ScoreFxCapture: no GameRoomController");
                EditorApplication.ExitPlaymode();
                yield break;
            }

            if (room.EndlessRules != null)
            {
                typeof(EndlessRulesEngine).GetProperty("PlaceMode")!.SetValue(room.EndlessRules, false);
                typeof(EndlessRulesEngine).GetProperty("ShotActive")!.SetValue(room.EndlessRules, false);
                typeof(EndlessRulesEngine).GetProperty("Score")!.SetValue(room.EndlessRules, 2400);
                typeof(EndlessRulesEngine).GetProperty("BestScore")!.SetValue(room.EndlessRules, 10000);
            }

            if (Mouse.current != null)
                InputSystem.DisableDevice(Mouse.current);

            var ui = GameMakerGameplayUi.Ensure(room);
            ui.Fx.ClearShotFx();

            // Small payout float (no big overlay).
            ui.OnEndlessTargetHit(new Vector2(640f, 300f), 400, 2, false, 2400);
            for (var i = 0; i < 18; i++)
            {
                ui.Fx.Tick();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            WriteShot(unityDir, "gain-small-payout.png");

            ui.Fx.ClearShotFx();
            // Big score gain mid-animation (age ~24).
            ui.OnEndlessTargetHit(new Vector2(700f, 280f), 1600, 4, false, 2400);
            for (var i = 0; i < 24; i++)
            {
                ui.Fx.Tick();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            WriteShot(unityDir, "gain-big-mid.png");

            ui.Fx.ClearShotFx();
            // Near PAYOUT! title window (remaining <= 60).
            ui.OnEndlessTargetHit(new Vector2(700f, 280f), 1600, 4, false, 2400);
            var life = ui.Fx.ScoreGainFx.Life;
            while (ui.Fx.ScoreGainFx.Active && life - ui.Fx.ScoreGainFx.Age > 50)
            {
                ui.Fx.Tick();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            WriteShot(unityDir, "gain-big-payout-title.png");

            ui.Fx.ClearShotFx();
            // Score void / FOUL mid-animation.
            ui.OnEndlessFoulHit(new Vector2(640f, 360f), riskActive: false, score: 2400, pending: 800);
            for (var i = 0; i < 16; i++)
            {
                ui.Fx.Tick();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            WriteShot(unityDir, "loss-void-mid.png");

            ui.Fx.ClearShotFx();
            ui.OnEndlessFoulHit(new Vector2(640f, 360f), riskActive: true, score: 2400, pending: 0);
            for (var i = 0; i < 12; i++)
            {
                ui.Fx.Tick();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            WriteShot(unityDir, "loss-risk-wipe-mid.png");

            var notes = new StringBuilder();
            notes.AppendLine("Unity score FX captures — Endless seed 4242, PlaceMode cleared.");
            notes.AppendLine("Injected via GameMakerGameplayUi.OnEndlessTargetHit / OnEndlessFoulHit (same path GameRoomController uses after rules accept).");
            notes.AppendLine("gain-small-payout: +400 x4 PAYOUT float age~18");
            notes.AppendLine("gain-big-mid: BIG SCORE overlay age~24, gain 1600 from 2400");
            notes.AppendLine("gain-big-payout-title: remaining<=50 → PAYOUT! title");
            notes.AppendLine("loss-void-mid: FOUL! void from pending 800 age~16");
            notes.AppendLine("loss-risk-wipe-mid: FOUL! risk wipe from 2400 age~12");
            File.WriteAllText(Path.Combine(unityDir, "NOTES.txt"), notes.ToString());
            ScoreFxCaptureMenu.MirrorFile(Path.Combine("unity", "NOTES.txt"));

            if (Mouse.current != null && !Mouse.current.enabled)
                InputSystem.EnableDevice(Mouse.current);

            Debug.Log("ScoreFxCapture wrote to " + unityDir);
            EditorApplication.ExitPlaymode();
        }

        static void WriteShot(string unityDir, string fileName)
        {
            var bytes = PortGameViewCapture.Capture(new Vector2Int(1280, 720));
            var path = Path.Combine(unityDir, fileName);
            File.WriteAllBytes(path, bytes);
            ScoreFxCaptureMenu.MirrorFile(Path.Combine("unity", fileName));
        }
    }
}
#endif
