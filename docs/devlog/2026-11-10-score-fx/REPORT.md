# Score gain / score void FX parity (2026-11-10)

Branch: `unity-gms-report`. Tool: **Cursor CLI** (`cursor-agent`). Unity 6000.3.10f1. GMS read-only. No push.

## Goal

Port every GMS score-gain and score-loss/void presentation path into Unity: floating payout numbers, HUD display-score count-up/down, big BIG SCORE/PAYOUT overlay, FOUL void overlay, colors/timing/life, and SFX coexistence with existing slot/cushion voices.

## GMS references (read)

| Path | Role |
|---|---|
| `objects/obj_ui/Draw_64.gml` | `_display_score` lerp; payout float; score_gain overlay; score_void FOUL |
| `objects/obj_ui/Step_0.gml` | age FX; slot spin/payout when remaining&gt;60 |
| `scripts/scr_game_rules/scr_game_rules.gml` | `rules_on_target_hit` / `rules_on_foul_hit` structs |
| `scripts/scr_story_versus/scr_story_versus.gml` | story equivalents + fifty-round payout multiplier |
| `scripts/scr_physics/scr_physics.gml` | `snd_payout` only when gain FX inactive; foul/risk wipe SFX |

## Gaps found (Unity before this pass)

1. **Story target/foul never pushed payout / gain / void FX** — `GameRoomController` story branch played SFX only.
2. **Endless target/foul FX fired even when rules rejected a second contact** — duplicate payouts possible; GMS returns false from `rules_on_target_hit` after first score.
3. **Big-score title/+number drawn white** — GMS keeps `make_color_rgb(255, 207, 78)` for title and gain number; TOTAL is white.
4. **`StartScoreGain` activated for any gain** if called — GMS only arms when `gain >= 1000`.
5. **Story shot begin did not clear prior FX** — endless already called `ClearShotFx`.
6. **No EditMode coverage** for life formulas, void clear, `ResolveDisplayScore` ease, or UI trigger helpers.

Already present and left intact: `GameplayUiFxStore` aging/life, payout float draw, void draw, endless HUD `ResolveDisplayScore`, `ScoreGainSlotAudio` (remaining&gt;60), `snd_payout`/`snd_foul`/`snd_risk_wipe` volumes.

## Changes

- `GameplayUiFxStore.StartScoreGain` — no-op when `gain < 1000`; extra life = `min(180, round(45*log10(gain/1000)))`.
- `GameMakerGameplayHud.DrawScoreGainFx` — gold title/number; white TOTAL.
- `GameMakerGameplayUi.OnStoryTargetHit` — fifty-round multiplier `pending/100` (risk uses `10^min(6,cushions)`).
- `GameRoomController` — gate endless + story FX to newly accepted score/foul; wire story FX; clear FX on story shot begin; striker position for story void.
- Editor: `ScoreFxCaptureMenu`, `ScoreFxTestRunner`.
- Tests: `GameplayUiFxStoreTests` (+ existing `ScoreGainSlotAudioTests` regression).

## Captures

Repo: `docs/devlog/2026-11-10-score-fx/`  
Mirror: `C:\Users\user\score-fx\` (CopyToBox cannot read `D:\`)

**Unity** (`unity/`)

| File | Fixture |
|---|---|
| `gain-small-payout.png` | +400 / x4 PAYOUT float ~age 18 |
| `gain-big-mid.png` | BIG SCORE +1600 overlay ~age 24 |
| `gain-big-payout-title.png` | PAYOUT! title window (remaining≤50) |
| `loss-void-mid.png` | FOUL! pending void ~age 16 |
| `loss-risk-wipe-mid.png` | FOUL! risk wipe ~age 12 |
| `NOTES.txt` | injection notes |

**GMS** (`gms/`)

- Automated GMS PNGs **not produced** this session: would require an instrumented temp project copy (as in `tools/fx_parity_gms_capture.py`) and a long Igor/Runner pass; source tree left untouched per hard rule.
- `gms/NOTES.txt` records the block. Unity fixtures use the same UI APIs the live rules path calls after accept.

## Tests

| Suite | Result | Evidence |
|---|---|---|
| Focused EditMode (`GameplayUiFxStoreTests`, `ScoreGainSlotAudioTests`) | **16 passed / 0 failed** | `tests/EditMode-focused.log`, `.xml` |
| Full EditMode | **123 passed / 0 failed / 1 skipped** | `tests/EditMode-full.log`, `.xml` |
| Full PlayMode | **22 passed / 0 failed / 1 skipped** | `tests/PlayMode-full.log`, `.xml` |

Open-Editor `ScoreFxTestRunner` (batchmode avoided while Editor holds project lock).

## Build

`CushionChallenge/Score FX/Build Windows Player` → `PortBuild.PerformBuild` StandaloneWindows64:

- **Succeeded** (`tests/build.log`)
- Output: `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`
- Same incremental note as prior FX sessions: managed assemblies refreshed; player PE timestamp may stay unchanged.

## Commits

1. `df1ce63` — Wire score gain/void FX triggers and GMS gold overlay colors.
2. `cb8d5fc` — Score FX captures, suite evidence, REPORT.

## Scope notes

Task-only files. Left alone: `TODO.md`, UI prefabs, ProjectSettings, InitTestScene*, `_Recovery`, old `docs/devlog` frame trees, `_bug_screens`. No GMS source edits. No push.
