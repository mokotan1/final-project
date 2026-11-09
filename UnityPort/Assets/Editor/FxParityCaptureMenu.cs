#if UNITY_EDITOR
using System.Collections;
using System.IO;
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
    public static class FxParityCaptureMenu
    {
        const string OutDir = @"D:\final_project\docs\devlog\2026-11-09-fx-parity";

        [MenuItem("CushionChallenge/Capture FX Parity After")]
        public static void CaptureAfter() => EditorApplication.EnterPlaymode();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCapture()
        {
            if (!SessionState.GetBool("FxParityCapture.After", false)
                && !SessionState.GetBool("FxParityCapture.Before", false))
                return;
            var go = new GameObject("FxParityCaptureRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<FxParityCaptureRunner>().Run(
                SessionState.GetBool("FxParityCapture.Before", false));
            SessionState.SetBool("FxParityCapture.After", false);
            SessionState.SetBool("FxParityCapture.Before", false);
        }

        [MenuItem("CushionChallenge/Capture FX Parity After (arm)")]
        public static void ArmAfter()
        {
            SessionState.SetBool("FxParityCapture.After", true);
            SessionState.SetBool("FxParityCapture.Before", false);
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            if (!EditorApplication.isPlaying)
                EditorApplication.EnterPlaymode();
        }

        [MenuItem("CushionChallenge/Capture FX Parity Before (arm)")]
        public static void ArmBefore()
        {
            SessionState.SetBool("FxParityCapture.Before", true);
            SessionState.SetBool("FxParityCapture.After", false);
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            if (!EditorApplication.isPlaying)
                EditorApplication.EnterPlaymode();
        }

        public static string DirectoryFor(bool before) =>
            Path.Combine(OutDir, before ? "before" : "after");
    }

    public sealed class FxParityCaptureRunner : MonoBehaviour
    {
        public void Run(bool before) => StartCoroutine(Co(before));

        IEnumerator Co(bool before)
        {
            var dir = FxParityCaptureMenu.DirectoryFor(before);
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(0.5f);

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
                Debug.LogError("FxParityCapture: no GameRoomController");
                EditorApplication.ExitPlaymode();
                yield break;
            }

            // Exit ball-in-hand so cue + aim guide draw like normal play.
            if (room.EndlessRules != null)
            {
                typeof(EndlessRulesEngine).GetProperty("PlaceMode")
                    !.SetValue(room.EndlessRules, false);
                typeof(EndlessRulesEngine).GetProperty("ShotActive")
                    !.SetValue(room.EndlessRules, false);
            }

            var cue = room.GetComponentInChildren<CueAimController>();
            var guide = room.GetComponentInChildren<GameMakerCueAimGuide>();
            var player = room.transform.Find("PlayerBall");
            player.position = new Vector3(640f, 360f, 0f);
            var target = room.transform.Find("TargetBall");
            if (target != null)
                target.position = new Vector3(820f, 300f, 0f);

            if (before && guide != null)
                guide.enabled = false;

            // Freeze OS mouse so Update() cannot overwrite ApplyCaptureDrag / cue angle.
            if (Mouse.current != null)
                InputSystem.DisableDevice(Mouse.current);

            cue.Bind(player.GetComponent<BilliardBallView>());
            cue.ApplyCaptureDrag(new Vector2(480f, 360f));
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();

            var bytes = PortGameViewCapture.Capture(new Vector2Int(1280, 720));
            File.WriteAllBytes(Path.Combine(dir, before ? "aim-guide-drag.png" : "unity-aim-guide-drag.png"), bytes);

            if (before && guide != null)
                guide.enabled = true;

            var ui = GameMakerGameplayUi.Ensure(room);
            if (before)
                ui.OnEndlessCushionHit(new Vector2(640f, 360f), 2, false);
            else
                CushionHitPresentation.TryPresent(true, 2, false, new Vector2(640f, 360f), ui.Fx);

            for (var i = 0; i < 12; i++)
            {
                ui.Fx.Tick();
                yield return null;
            }

            yield return new WaitForEndOfFrame();
            bytes = PortGameViewCapture.Capture(new Vector2Int(1280, 720));
            File.WriteAllBytes(Path.Combine(dir, before ? "cushion-hit-fx.png" : "unity-cushion-hit-fx.png"), bytes);

            if (Mouse.current != null && !Mouse.current.enabled)
                InputSystem.EnableDevice(Mouse.current);

            File.WriteAllText(Path.Combine(dir, "NOTES.txt"),
                before
                    ? "BEFORE: guide component disabled; cushion UI FX injected without cushion SFX wiring.\n"
                    : "AFTER: aim guide LineRenderer active while dragging; cushion FX+SFX via CushionHitPresentation.\n");

            Debug.Log("FxParityCapture wrote to " + dir);
            EditorApplication.ExitPlaymode();
        }
    }
}
#endif
