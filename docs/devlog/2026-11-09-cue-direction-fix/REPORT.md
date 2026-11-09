# Cue shot direction fix (2026-11-09)

Branch: `unity-gms-report`. Unity 6000.3.10f1. GMS remains source of truth. No GMS files modified. No push.

## Symptom

Dragging the cue and releasing in Unity sent the cue ball in a strange/wrong direction relative to GMS.

## Root cause (evidence)

GMS `objects/obj_cue/Step_0.gml`:

- `aim_direction = point_direction(mouse_x, mouse_y, player.x, player.y);` — direction **from mouse to player**
- On release: `physics_shoot(player, _shot_direction, _shot_power);`
- `physics_shoot` sets `hspeed/vspeed = lengthdir_*(power, direction)` (`scripts/scr_physics/scr_physics.gml`)

Unity `CueAimController.ExecuteShot()` previously did:

```csharp
var dir = roomMouse - playerPos; // player → mouse (inverted)
_player.Motor.Shoot(dir, _charge);
```

So a west pull (cue dragged left) produced a westbound shot, while GMS produces an eastbound shot (0°). Cue stick hit-testing already used `point_direction(player, mouse)` correctly; only the release velocity vector was inverted.

Failing EditMode suite before the fix (`tests/EditMode-red.xml`): **9 failed / 4 passed** on cardinal, diagonal, and drag-release direction assertions against the inverted `ShotDirectionRoom` stub.

## Fix

- Added GMS-aligned helpers: `PointDirectionDegrees`, `AimDirectionDegrees`, `ShotDirectionRoom`, `ScreenPointerToRoom`
- `ProcessRoomPointer` mirrors obj_cue Step_0 (aim while dragging, capture power+direction on release)
- `ExecuteShot()` uses the pending release direction (`lengthdir` of mouse→player), not mouse−player

## Files changed

- `UnityPort/Assets/Scripts/Gameplay/CueAimController.cs`
- `UnityPort/Assets/Tests/EditMode/CueAimDirectionParityTests.cs` (+ `.meta`)
- `UnityPort/Assets/Tests/PlayMode/CueAimControllerShotDirectionTests.cs` (+ `.meta`)
- `docs/devlog/2026-11-09-cue-direction-fix/` (this report + test/build logs)

## Test evidence

| Suite | Result | Notes |
|---|---|---|
| EditMode cue filter (red, pre-fix) | 4 passed, **9 failed** | `tests/EditMode-red.xml` |
| EditMode cue filter (green) | **13 passed**, 0 failed | `tests/EditMode-green.xml` |
| EditMode full | **91 passed**, 0 failed, 1 skipped | `tests/EditMode-full.xml` |
| PlayMode cue filter / full | **21 passed**, 0 failed, 1 skipped | `tests/PlayMode-full.xml` |

Coverage:

- Cardinal N/E/S/W aim (GMS degrees)
- Diagonal aim
- Drag-then-release via `CueAimController.ProcessRoomPointer` (real Step_0 path)
- Screen→room mapping under multiple view sizes (EditMode)
- Screen Update path: mapping asserted; full InputSystem `wasPressed` ignored in batchmode when QueueStateEvent edges are unreliable (`UpdateScreenPath_…` skipped)

## Standalone rebuild

`PortFinishBatch.BuildPlayer` → **Build Finished, Result: Success.** Exit 0.  
Player present at `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`. Log: `tests/Build.log`.

## Remaining limits

- No paired live GMS vs Unity screenshot/video of a human mouse drag was captured in this pass; automated direction/power math and the CueAimController input path are the verification.
- Batchmode InputSystem `wasPressedThisFrame` via `QueueStateEvent` remains flaky; room-space `ProcessRoomPointer` is the reliable regression path.
- Unrelated dirty/untracked trees (ProjectSettings, InitTestScene, `_Recovery`, old docs frames, `_bug_screens`, etc.) were left untouched and not committed.
