# Shader / slot SFX / cue-drag verify (2026-11-10)

Branch: `unity-gms-report`. Unity 6000.3.10f1. GMS remains source of truth (read-only). No push.

## Status

| Item | Status |
|---|---|
| 1) Ball texture UV scroll | **Done** — GMS match confirmed; EditMode math tests; 4-frame capture + shadow |
| 2) Slot big-score SFX (`snd_slot_spin` / `snd_slot_payout`) | **Done** — assets copied; GMS remaining&gt;60 timing; stop on ClearShotFx / ESC / result |
| 3) Cue drag capture + full suites + Windows build | **Done** — ProcessRoomPointer capture; EditMode 110/0; PlayMode 23/0; build Succeeded |

## What already existed vs changed

### Already present
- `GameMakerBallScroll.shader` mirrors `shaders/sh_ball_scroll` (frac UV scroll + soft edge).
- `GameMakerBallScrollDriver` + `Resources/GameArt/GameMakerBallScroll.mat` wired via `GameMakerBallVisual.Configure` + `GameMakerBallShadow`.
- Cue aim direction fix (`CueAimController`, commit `bbf9418`) + PlayMode shot-direction tests.
- `PortAudio.PlaySfx` one-shot + play probes (no loop/stop).
- `GameplayUiFxStore.StartScoreGain` / `Tick` age big-score FX (no slot voices).
- Prior FX capture/test menus (`FxParityCaptureMenu` / `FxParityTestRunner`).

### Changed / added
- Extracted `GameMakerBallScrollDriver.AdvanceScroll` (vel/(2πr) + floor wrap) for EditMode tests.
- `PortAudio.PlayLoop` / `StopSfx` / `IsLoopPlaying` (+ loop probes).
- `ScoreGainSlotAudio` synced from `GameplayUiFxStore.Tick` (GMS obj_ui Step_0 remaining&gt;60 rule); stopped from `ClearShotFx`, `StartScoreVoid`, `SettingsPanel.Show` (ESC), `GameRoomController.ShowResultIfReady`.
- Copied GMS WAVs into `UnityPort/Assets/Resources/Audio/` (Unity import `.meta`).
- Editor: `ShaderSlotVerifyCaptureMenu`, `ShaderSlotVerifyTestRunner`.
- Tests: `BallScrollMathTests`, `ScoreGainSlotAudioTests`.

## Captures

Repo + machine-local mirror (`C:\Users\user\shader-slot-verify\…`):

**Ball scroll** (`docs/devlog/2026-11-10-shader-slot-verify/ball-scroll/`)
- `frame_00.png` … `frame_03.png`, `NOTES.txt`
- Endless seed 4242; player Shoot(right,12) friction=0
- NOTES: `gmVisual.shader=CushionChallenge/GameMakerBallScroll`, shadow=True, scroll UV advancing

**Cue drag** (`docs/devlog/2026-11-10-shader-slot-verify/cue-drag/`)
- `aim-guide-drag.png`, `after-release.png`, `NOTES.txt`
- `CueAimController.ProcessRoomPointer` press(600,360) → drag(460,360); expected aim **0°** east
- NOTES: dragging=True, aimDegWhileDrag=0.00, velocity=(13.500,0.000) matches expected

## Tests

| Suite | Result | Evidence |
|---|---|---|
| EditMode (full) | **110 passed / 0 failed / 0 skipped** | `tests/EditMode-full.log`, `EditMode-full.xml`, `EditMode-full.json` |
| PlayMode (full) | **23 passed / 0 failed / 0 skipped** | `tests/PlayMode-full.log`, `PlayMode-full.xml` (open-Editor `ShaderSlotVerifyTestRunner`) |

Focused new coverage: `BallScrollMathTests` (3), `ScoreGainSlotAudioTests` (3) — all green inside the full EditMode run.

## Build

`PortBuild.PerformBuild` / menu `CushionChallenge/Shader Slot Verify/Build Windows Player`:

- **Succeeded** (`tests/build.log`)
- Output: `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`
- Managed `CushionChallenge.dll` refreshed this session; player PE timestamp may stay unchanged on incremental rebuild (same note as 2026-11-09 FX parity).

## Commits

1. `937ee43` — Verify ball UV scroll math against GMS and record moving-ball frames.
2. `f743245` — Add GMS-timed slot spin/payout SFX during big score-gain FX.
3. `d99f20a` — Add cue-drag capture harness, full suite evidence, and shader-slot REPORT.

## Scope notes

Task-only files on `unity-gms-report`. Left alone: `TODO.md`, UI prefabs, ProjectSettings, InitTestScene*, `_Recovery`, old `docs/devlog` frame trees. No GMS source edits. No push.
