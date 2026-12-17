# FX parity — aim guide + cushion FX/SFX (2026-11-09)

Branch: `unity-gms-report`. Unity 6000.3.10f1. GMS remains source of truth. No GMS source files modified. No push.

## Goal

Port the GMS cue aim prediction guide (while charging) and cushion-hit presentation (VFX + SFX), plus audit/wire other general-play SFX that were missing in Unity.

## GMS references

| Behavior | Source |
|---|---|
| Aim guide line + cushion marker | `objects/obj_cue/Draw_0.gml` (aqua line, stopping-distance vs first cushion) |
| Cue drag / aim direction | `objects/obj_cue/Step_0.gml` |
| Cushion SFX + pitch | `scripts/scr_physics/scr_physics.gml` → `audio_sfx("snd_cushion", 0.42, audio_cushion_pitch(count))` |
| Cushion pitch curve | `scripts/scr_audio/scr_audio.gml` (`audio_cushion_pitch`: +1 semitone/hit, cap 8) |
| Cushion FX list + rules | `scripts/scr_game_rules/scr_game_rules.gml` `rules_on_cushion_hit`; story path in `scr_story_versus` |
| Cushion FX draw | `objects/obj_ui/Draw_64.gml` (rings, rays, `CUSHION N` label) |
| Shot / payout / foul / risk wipe | `scr_physics` + collision objects; volumes 0.65 / 0.7 / 0.95 |

## What was added (Unity)

- **Aim guide:** `CueAimGuideMath.cs`, `GameMakerCueAimGuide.cs` (LineRenderer), wired from `CueAimController.TryGetAimGuide`, `GameMakerCueVisual` / `PortSceneSetup` / `GameRoomController` cue bootstrap.
- **Cushion presentation:** `CushionHitPresentation.cs` pushes UI FX + plays cushion SFX; hooked from `GameRoomController` endless/story cushion paths.
- **Audio probe + pitch:** `PortAudio.CushionPitch` / play probes for tests; pitched one-shot path for cushion.
- **Assets (copies into Unity only):** `Resources/Audio/snd_payout.wav`, `snd_risk_wipe.wav` (alongside existing `snd_cushion` / `snd_shot` / `snd_foul` / …).
- **Editor helpers:** `FxParityCaptureMenu.cs`, `FxParityTestRunner.cs`.
- **GMS capture tool (temp copy only):** `tools/fx_parity_gms_capture.py`.

## Other SFX audited

| Clip | Unity action | Why |
|---|---|---|
| `snd_cushion` | Wired via `CushionHitPresentation` | File existed; no play call before |
| `snd_shot` | Wired on shot execute paths | Match GMS 0.65 |
| `snd_payout` | Copied + play on successful target score (when no big score-gain FX) | Was missing from Resources / unplayed |
| `snd_foul` / `snd_risk_wipe` | Wired on foul / risk wipe; risk wipe wav copied | Match GMS branch + volumes 0.95 |
| `snd_item` / `snd_ui_click` | Already present & used | No change |
| `snd_slot_spin` / `snd_slot_payout` | **Skipped** | Slot mini-game only (`obj_ui`); out of this aim/cushion FX scope; not in `audio_sfx` switch |

## Tests (evidence)

| Suite | Result | Evidence |
|---|---|---|
| EditMode (`CueAimGuideParityTests`, `CushionHitPresentationTests`) | **13 passed / 0 failed** | `tests/EditMode-fx.log`, `tests/EditMode-fx.xml` |
| PlayMode (`CueAimGuideVisibilityTests`) | **1 passed / 0 failed** | `tests/PlayMode-fx.log`, `tests/PlayMode-fx.xml` |

PlayMode initially failed because Endless starts in place-mode and live mouse Update cleared `ApplyCaptureDrag`. Test now clears `PlaceMode`/`ShotActive` and disables the mouse device (same approach as `FxParityCaptureMenu`).

Batchmode `-runTests` against a second Editor could not attach while the GUI Editor held the project lock (`PlayMode-fx.log` early attempt exited code 1). Final runs used open-Editor `FxParityTestRunner`.

## Build

`BuildPipeline.BuildPlayer` (StandaloneWindows64 → `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`) via open Editor: **Succeeded**, 0 errors / 0 warnings (`totalSize` ≈ 156.7 MB). Data under `CushionChallengeUnityPort_Data` refreshed during this session; player PE timestamp may remain unchanged on incremental rebuild.

## Comparison images

Unity before/after (injected Endless fixture, seed 4242, player 640,360, drag 480,360):

- `before/aim-guide-drag.png`, `before/cushion-hit-fx.png`
- `after/unity-aim-guide-drag.png`, `after/unity-cushion-hit-fx.png`

GMS reference (external temp Igor+Runner copy; **source hash check: 2357 files unchanged**):

- `gms/gms-aim-guide-drag.png`
- `gms/gms-cushion-hit-fx.png`
- `gms/capture-manifest.json`, `gms/NOTES.txt`, `gms/compile.log`, `gms/runner.log`

Paired copies:

- `gms/side-by-side/aim-guide-gms.png` ↔ `aim-guide-unity.png`
- `gms/side-by-side/cushion-fx-gms.png` ↔ `cushion-fx-unity.png`

Fixtures are deterministic presentation injections (guide drag + cushion FX age), not a full live physics rally.

## Commits / scope notes

Task-only files on `unity-gms-report`. Unrelated dirty trees left alone (`TODO.md`, UI prefabs, ProjectSettings, InitTestScene, `_Recovery`, old docs frames, `_bug_screens`). No push.
