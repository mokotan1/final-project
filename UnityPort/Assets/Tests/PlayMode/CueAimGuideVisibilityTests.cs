using System.Collections;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CushionChallenge.Tests.PlayMode
{
    public class CueAimGuideVisibilityTests
    {
        [UnityTest]
        public IEnumerator AimGuide_VisibleOnlyWhileDraggingWithPower()
        {
            SessionRequest.PendingMode = GameModeKind.Endless;
            SessionRequest.EndlessSpawnSeed = 4242;
            yield return SceneManager.LoadSceneAsync("GamePlay");
            yield return null;
            yield return null;

            var room = Object.FindFirstObjectByType<GameRoomController>();
            Assert.IsNotNull(room);
            var cue = room.GetComponentInChildren<CueAimController>();
            var guide = room.GetComponentInChildren<GameMakerCueAimGuide>();
            Assert.IsNotNull(cue);
            Assert.IsNotNull(guide);

            // Match FxParityCaptureMenu: leave ball-in-hand so CanDragCue stays true,
            // and freeze OS mouse so Update cannot overwrite ApplyCaptureDrag.
            if (room.EndlessRules != null)
            {
                typeof(EndlessRulesEngine).GetProperty("PlaceMode")!
                    .SetValue(room.EndlessRules, false);
                typeof(EndlessRulesEngine).GetProperty("ShotActive")!
                    .SetValue(room.EndlessRules, false);
            }

            var player = room.transform.Find("PlayerBall");
            player.position = new Vector3(640f, 360f, 0f);
            cue.Bind(player.GetComponent<BilliardBallView>());
            yield return null;

            if (Mouse.current != null)
                InputSystem.DisableDevice(Mouse.current);

            try
            {
                Assert.IsFalse(cue.TryGetAimGuide(out _));
                Assert.IsFalse(guide.IsVisible);

                cue.ApplyCaptureDrag(new Vector2(480f, 360f));
                yield return null; // LateUpdate draws
                yield return null;

                Assert.IsTrue(cue.IsDragging);
                Assert.IsTrue(cue.TryGetAimGuide(out var result));
                Assert.Greater(result.Distance, 0f);
                Assert.IsTrue(guide.IsVisible);

                cue.ProcessRoomPointer(new Vector2(480f, 360f), false, false, true);
                yield return null;
                yield return null;

                Assert.IsFalse(cue.IsDragging);
                Assert.IsFalse(cue.TryGetAimGuide(out _));
                Assert.IsFalse(guide.IsVisible);
            }
            finally
            {
                if (Mouse.current != null && !Mouse.current.enabled)
                    InputSystem.EnableDevice(Mouse.current);
            }
        }
    }
}
