#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using CushionChallenge.Rules;
using CushionChallenge.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CushionChallenge.Editor
{
    public static class ShaderSlotVerifyCaptureMenu
    {
        public const string RepoOutRoot = @"D:\final_project\docs\devlog\2026-11-10-shader-slot-verify";
        public const string MirrorRoot = @"C:\Users\user\shader-slot-verify";

        [MenuItem("CushionChallenge/Shader Slot Verify/Capture Ball Scroll")]
        public static void ArmBallScroll()
        {
            SessionState.SetBool("ShaderSlotVerify.BallScroll", true);
            SessionState.SetBool("ShaderSlotVerify.CueDrag", false);
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            if (!EditorApplication.isPlaying)
                EditorApplication.EnterPlaymode();
        }

        [MenuItem("CushionChallenge/Shader Slot Verify/Capture Cue Drag")]
        public static void ArmCueDrag()
        {
            SessionState.SetBool("ShaderSlotVerify.CueDrag", true);
            SessionState.SetBool("ShaderSlotVerify.BallScroll", false);
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            if (!EditorApplication.isPlaying)
                EditorApplication.EnterPlaymode();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCapture()
        {
            var ball = SessionState.GetBool("ShaderSlotVerify.BallScroll", false);
            var cue = SessionState.GetBool("ShaderSlotVerify.CueDrag", false);
            if (!ball && !cue)
                return;
            SessionState.SetBool("ShaderSlotVerify.BallScroll", false);
            SessionState.SetBool("ShaderSlotVerify.CueDrag", false);
            var go = new GameObject("ShaderSlotVerifyCaptureRunner");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ShaderSlotVerifyCaptureRunner>().Run(ball, cue);
        }
    }

    public sealed class ShaderSlotVerifyCaptureRunner : MonoBehaviour
    {
        public void Run(bool ballScroll, bool cueDrag) => StartCoroutine(Co(ballScroll, cueDrag));

        IEnumerator Co(bool ballScroll, bool cueDrag)
        {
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
                Debug.LogError("ShaderSlotVerifyCapture: no GameRoomController");
                EditorApplication.ExitPlaymode();
                yield break;
            }

            if (room.EndlessRules != null)
            {
                typeof(EndlessRulesEngine).GetProperty("PlaceMode")!.SetValue(room.EndlessRules, false);
                typeof(EndlessRulesEngine).GetProperty("ShotActive")!.SetValue(room.EndlessRules, false);
            }

            if (Mouse.current != null)
                InputSystem.DisableDevice(Mouse.current);

            if (ballScroll)
                yield return CaptureBallScroll(room);
            if (cueDrag)
                yield return CaptureCueDrag(room);

            if (Mouse.current != null && !Mouse.current.enabled)
                InputSystem.EnableDevice(Mouse.current);

            Debug.Log("ShaderSlotVerifyCapture done");
            EditorApplication.ExitPlaymode();
        }

        static IEnumerator CaptureBallScroll(GameRoomController room)
        {
            var repoDir = Path.Combine(ShaderSlotVerifyCaptureMenu.RepoOutRoot, "ball-scroll");
            var mirrorDir = Path.Combine(ShaderSlotVerifyCaptureMenu.MirrorRoot, "ball-scroll");
            Directory.CreateDirectory(repoDir);
            Directory.CreateDirectory(mirrorDir);

            var player = room.transform.Find("PlayerBall");
            var motor = player.GetComponent<BilliardBallMotor>();
            var scroll = player.GetComponent<GameMakerBallScrollDriver>();
            var shadow = player.GetComponent<GameMakerBallShadow>();
            var visualSr = player.Find("GmVisual")?.GetComponent<SpriteRenderer>();
            player.position = new Vector3(640f, 360f, 0f);
            motor.Friction = 0f;
            motor.Stop();
            motor.Shoot(Vector2.right, 12f);

            var notes = new StringBuilder();
            notes.AppendLine("Endless seed=4242; player at 640,360; Shoot(right, 12); friction=0.");
            notes.AppendLine("Expect UV scroll via GameMakerBallScroll + soft shadow present.");
            notes.AppendLine($"gmVisual.material={visualSr?.sharedMaterial?.name}");
            notes.AppendLine($"gmVisual.shader={visualSr?.sharedMaterial?.shader?.name}");
            notes.AppendLine($"shadow={(shadow != null)} scrollDriver={(scroll != null)}");

            for (var i = 0; i < 4; i++)
            {
                for (var s = 0; s < 8; s++)
                    yield return null;
                yield return new WaitForEndOfFrame();
                var name = $"frame_{i:00}.png";
                var bytes = PortGameViewCapture.Capture(new Vector2Int(1280, 720));
                File.WriteAllBytes(Path.Combine(repoDir, name), bytes);
                File.WriteAllBytes(Path.Combine(mirrorDir, name), bytes);
                notes.AppendLine($"frame_{i:00}: pos=({player.position.x:F1},{player.position.y:F1}) vel=({motor.Velocity.x:F2},{motor.Velocity.y:F2}) scroll=({scroll.Scroll.x:F4},{scroll.Scroll.y:F4})");
            }

            File.WriteAllText(Path.Combine(repoDir, "NOTES.txt"), notes.ToString());
            File.WriteAllText(Path.Combine(mirrorDir, "NOTES.txt"), notes.ToString());
            motor.Friction = GameConstants.BallFriction;
            motor.Stop();
        }

        static IEnumerator CaptureCueDrag(GameRoomController room)
        {
            var repoDir = Path.Combine(ShaderSlotVerifyCaptureMenu.RepoOutRoot, "cue-drag");
            var mirrorDir = Path.Combine(ShaderSlotVerifyCaptureMenu.MirrorRoot, "cue-drag");
            Directory.CreateDirectory(repoDir);
            Directory.CreateDirectory(mirrorDir);

            room.enabled = false;
            var ui = room.GetComponent<GameMakerGameplayUi>();
            if (ui != null)
                ui.enabled = false; // prevent BlocksCueDrag() inventory hit via leftover mouse pos
            var cue = room.GetComponentInChildren<CueAimController>();
            var player = room.transform.Find("PlayerBall").GetComponent<BilliardBallView>();
            var motor = player.GetComponent<BilliardBallMotor>();
            cue.Bind(player);
            cue.enabled = false; // stop Update() from overwriting ProcessRoomPointer aim with OS mouse
            motor.Friction = 0f;
            motor.Stop();
            player.transform.position = new Vector3(640f, 360f, 0f);

            var pressRoom = new Vector2(600f, 360f);
            var dragRoom = new Vector2(460f, 360f);
            const float expectedDeg = 0f;

            // Same Step_0 sequence as CueAimControllerShotDirectionTests.
            // Re-feed drag each frame so CueAimController.Update() cannot overwrite aim
            // from a leftover OS mouse sample while the device is merely disabled.
            cue.ProcessRoomPointer(pressRoom, false, false, false);
            cue.ProcessRoomPointer(pressRoom, true, true, false);
            for (var i = 0; i < 4; i++)
            {
                cue.ProcessRoomPointer(dragRoom, false, true, false);
                yield return null;
            }

            cue.ProcessRoomPointer(dragRoom, false, true, false);
            yield return new WaitForEndOfFrame();

            var aimBytes = PortGameViewCapture.Capture(new Vector2Int(1280, 720));
            File.WriteAllBytes(Path.Combine(repoDir, "aim-guide-drag.png"), aimBytes);
            File.WriteAllBytes(Path.Combine(mirrorDir, "aim-guide-drag.png"), aimBytes);

            var aimDegWhileDrag = cue.AimDirectionDeg;
            var dragging = cue.IsDragging;
            var dragPower = cue.DragPower;

            cue.ProcessRoomPointer(dragRoom, false, false, true);
            var power = CueAimController.PowerForDragDistance(Vector2.Distance(dragRoom, new Vector2(640f, 360f)));
            var wants = cue.WantsShoot;
            cue.ExecuteShot();
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();

            var shotBytes = PortGameViewCapture.Capture(new Vector2Int(1280, 720));
            File.WriteAllBytes(Path.Combine(repoDir, "after-release.png"), shotBytes);
            File.WriteAllBytes(Path.Combine(mirrorDir, "after-release.png"), shotBytes);

            var expectedVel = GameConstants.LengthDir(expectedDeg, power);
            var notes =
                $"CueAimController ProcessRoomPointer path.\n" +
                $"player=(640,360) press={pressRoom} drag={dragRoom}\n" +
                $"expected aim degrees={expectedDeg} (east / away from mouse)\n" +
                $"dragging={dragging} dragPower={dragPower:F3} aimDegWhileDrag={aimDegWhileDrag:F2}\n" +
                $"wantsShoot={wants} power={power:F3}\n" +
                $"velocity after release=({motor.Velocity.x:F3},{motor.Velocity.y:F3})\n" +
                $"expected vel=({expectedVel.x:F3},{expectedVel.y:F3})\n";
            File.WriteAllText(Path.Combine(repoDir, "NOTES.txt"), notes);
            File.WriteAllText(Path.Combine(mirrorDir, "NOTES.txt"), notes);
            motor.Friction = GameConstants.BallFriction;
            cue.enabled = true;
            if (ui != null)
                ui.enabled = true;
            room.enabled = true;
        }
    }
}
#endif
