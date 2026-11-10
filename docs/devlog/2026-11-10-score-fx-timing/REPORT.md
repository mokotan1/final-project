# Score FX timing parity (2026-11-10)

Branch: `unity-gms-report`. Unity 6000.3.10f1. Tool: **Cursor CLI** (`cursor-agent`). GMS remains source of truth (read-only). No push.

## Verdict

Runtime score FX Age/life now advances on the GMS **60 Hz wall clock**, independent of render FPS. Drawing formulas stay in GMS frames; slot SFX thresholds (`remaining > 60`) stay on that same frame clock.

## Root cause

GMS `options/main/options_main.yy` sets `option_game_speed: 60`. `objects/obj_ui/Step_0.gml` ages `payout_fx` / `score_gain_fx` / `score_void_fx` by `+1` **once per Step** (1/60 s), then drives slot audio from `remaining = life - age`.

Unity previously called `GameplayUiFxStore.Tick()` from `GameMakerGameplayUi.Update()` with **one Age++ per render frame** and no `deltaTime` accumulation. At display refresh R Hz, wall duration was `life / R` instead of `life / 60`.

| Display Hz | BEFORE payout life 72 | AFTER |
|---|---|---|
| 60 | 72/60 = **1.20 s** (accidental match) | **1.20 s** |
| 144 | 72/144 = **0.50 s** (~2.4× too fast) | **1.20 s** |
| 30 | 72/30 = **2.40 s** (too slow) | **1.20 s** |

Evidence call sites (after fix):

- Runtime: `GameMakerGameplayUi.Update` → `Fx.Tick(Time.deltaTime)`  
  (`UnityPort/Assets/Scripts/UI/GameMakerGameplayUi.cs`)
- Accumulator: `GameplayUiFxStore.Tick(float)` accrues `deltaSeconds * TargetFps` frame credit, consumes whole GMS steps, carries remainder, `ScoreGainSlotAudio.Sync` after every step  
  (`UnityPort/Assets/Scripts/UI/GameplayUiFxStore.cs`)
- Parameterless `Tick()` still = exactly one GMS Step (EditMode / capture menus unchanged)

GMS citations (read-only): `options/main/options_main.yy` (`option_game_speed: 60`); `objects/obj_ui/Step_0.gml` (age += 1; slot `remaining > 60`); `objects/obj_ui/Draw_64.gml` (ease `/42`, title when `life-age <= 60`, payout hold 30).

## Timing table

All GMS seconds = frames / 60. Unity BEFORE = Age++ once per `Update` → duration = `life / displayHz` (examples at 60 Hz and 144 Hz). Unity AFTER = `life / 60` at any render FPS.

| Presentation | GMS frames | GMS seconds | Unity BEFORE @60 Hz | Unity BEFORE @144 Hz | Unity AFTER |
|---|---:|---:|---:|---:|---:|
| payout popup (life) | 72 | 1.20 | 1.20 | 0.50 | 1.20 |
| payout hold (opaque) | 30 | 0.50 | 0.50 | 0.208 | 0.50 |
| big-score base life | 150 | 2.50 | 2.50 | 1.042 | 2.50 |
| big-score extra life (cap) | ≤180 | ≤3.00 | ≤3.00 | ≤1.25 | ≤3.00 |
| count-up ease window | 42 | 0.70 | 0.70 | 0.292 | 0.70 |
| PAYOUT! title window | last 60 | 1.00 | 1.00 | 0.417 | 1.00 |
| slot-spin window | while remaining > 60 | life/60 − 1.00 | same /Hz | same /Hz | life/60 − 1.00 |
| slot-payout trigger | remaining hits 60 | 1.00 s before end | fire at Age on Update clock | earlier at high Hz | remaining==60 on 60 Hz clock |
| void / FOUL | 48 | 0.80 | 0.80 | 0.333 | 0.80 |
| risk-wipe void | 48 (same path, larger From) | 0.80 | 0.80 | 0.333 | 0.80 |

SFX note: `snd_slot_spin` / `snd_slot_payout` (and existing `snd_payout` / `snd_foul` / `snd_risk_wipe` start points) remain keyed to GMS **frame** remaining/age after the clock fix — no second retiming layer in seconds.

## What changed

| File | Change |
|---|---|
| `UnityPort/Assets/Scripts/UI/GameplayUiFxStore.cs` | `Tick()` = one GMS step; `Tick(float)` accumulator + Sync per step |
| `UnityPort/Assets/Scripts/UI/GameMakerGameplayUi.cs` | `Update` calls `Fx.Tick(Time.deltaTime)` |
| `UnityPort/Assets/Tests/EditMode/GameplayUiFxStoreTests.cs` | Wall-clock FPS-independence + title/count-up/risk-wipe |
| `UnityPort/Assets/Tests/EditMode/ScoreGainSlotAudioTests.cs` | Realtime dt + large-dt slot threshold |
| `UnityPort/Assets/Editor/ScoreFxTestRunner.cs` | Evidence out dir → `docs/devlog/2026-11-10-score-fx-timing/tests` |

Left alone: `TODO.md`, UI prefabs, ProjectSettings, InitTestScene*, `_Recovery`, old frame trees / leftover logs. No GMS source edits.

## Tests

Open-Editor menu `CushionChallenge/Score FX/…` (batchmode avoided; Editor left running).

| Suite | Result | Evidence |
|---|---|---|
| EditMode focused (`GameplayUiFxStoreTests` + `ScoreGainSlotAudioTests`) | **38 passed / 0 failed / 0 skipped** | `tests/EditMode-focused.log`, `.xml` |
| EditMode full | **145 passed / 0 failed / 1 skipped** | `tests/EditMode-full.log`, `.xml` |
| PlayMode full | **22 passed / 0 failed / 1 skipped** | `tests/PlayMode-full.log`, `.xml` |

## Build

Menu `CushionChallenge/Score FX/Build Windows Player`:

- **Succeeded** (`tests/build.log`)
- Output: `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`

## Mirror

Copy of this report: `C:\Users\user\score-fx-timing\REPORT.md` (parent CopyToBox cannot read `D:\`).

## Commits

1. `c016999` — Advance score FX on GMS 60 Hz wall clock, not render FPS.
2. (this note) — Point REPORT at the evidence commit hash.
