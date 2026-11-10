# Cue direction alignment — 2026-11-10

Tool: **Codex CLI** (not Cursor). Branch: `unity-gms-report`. No push.

## Cause and GMS reference

In `objects/obj_cue/Step_0.gml`, `aim_direction` is `point_direction(mouse_x, mouse_y, player.x, player.y)` and is passed to `physics_shoot`; `scripts/scr_physics/scr_physics.gml` sets velocity with `lengthdir_x/y`. `objects/obj_cue/Draw_0.gml` places and rotates the cue at `point_direction(player.x, player.y, mouse_x, mouse_y)`, with its near end at 28 + pullback pixels, and draws the cyan guide along `aim_direction`. The sprite (`sprites/spr_cue/spr_cue.yy`) has origin (0,8): its body extends from the tip toward the mouse, so the tip pushes in the opposite direction. These are GMS degrees in y-down room coordinates.

Commit `bbf9418` correctly aligned the shot with GMS mouse-to-player aim, but its report was incomplete: it did not verify the actual rendered cue. `GameMakerCueVisual` independently sampled `Mouse.current` in LateUpdate while the guide and shot used the controller's sampled aim. The supplied reproduction injected a westward pointer through `ProcessRoomPointer` while leaving a stale mouse device present; the renderer used the stale mouse position and put the cue on the wrong side. This proves the supplied simulation mismatch, not a persistent inversion during every ordinary interactive drag.

## Change

`GameMakerCueVisual.cs` now uses the controller's aim during dragging, turning it 180 degrees to place the sprite body toward the pointer; both placement and rotation use the shared GMS degree convention and `GameConstants.LengthDir`. At exactly zero drag distance it uses GMS's zero-degree cue angle. Idle positioning uses `CueAimController.PointDirectionDegrees`. Existing guide and shot calculations already use the correct GMS direction and were retained.

`CueAimControllerShotDirectionTests.cs` checks actual sprite tip position and body rotation, guide direction and motor velocity for west, north and diagonal drags, plus the zero-distance case. `CueDirectionFix2CaptureMenu.cs` provides an Editor capture fixture. Implementation and evidence commit: `d1de90d`; this report is in the following documentation commit.

## Verification

- Full EditMode: **110 passed, 0 failed, 1 skipped**. The skipped test `ExportGolden_312x15_ForPythonMirror` is an explicit manual export. `tests/CueDirection-final-edit.xml` and `.log`.
- Full PlayMode: **23 passed, 0 failed, 0 skipped**. `tests/CueDirection-final-play.xml` and `.log`.
- Before the fix the new rendered-cue assertions failed in three drag cases; zero-distance assertions also failed before the edge-case correction. Red logs are in `tests/`.
- The first full EditMode invocation overlapped PlayMode teardown and failed before running tests with Unity's scene-restoration error; a subsequent run and the final run completed as above.
- Windows Standalone64: `PortFinishBatch.BuildPlayer()` completed successfully in the open Unity 6000.3.10f1 Editor; Editor log: `Build Finished, Result: Success.` Output: `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`. The Unity player executable itself can retain its old timestamp when unchanged; the build pipeline returned success.
- Independent read-only review checked the diff and captures and identified the zero-distance case, which was fixed and retested.

## Evidence and limitations

- `before/`: supplied prior Unity screenshots from `2026-11-10-shader-slot-verify/cue-drag`, captured before this change. `after/` and `unity/`: new matching 1280x720 Unity simulation frames. Mouse is west of player: press (600,360), drag (460,360), player (640,360); cue body 180 degrees, push/guide/velocity 0 degrees. Recorded shot velocity `(13.5, 0)`.
- `gms/`: actual GMS reference frames from an instrumented temporary copy with the same player, pointer, direction and power; the release uses an injected `physics_shoot` rather than simulated button release, and the target layout differs. The capture manifest reports 2,357 source files checked with none changed. The GMS source was not edited.
- Mirrors: `C:\Users\user\cue-direction-fix2\unity\` and `C:\Users\user\cue-direction-fix2\gms\` contain the corresponding frames and notes.
- No before/after video clip was recorded. The supplied pre-change evidence was still images only, and no pre-change motion clip was captured before editing. The two frames and recorded velocity show the tested direction, but do not replace a paired motion recording.
