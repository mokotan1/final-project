# 2026-11-06 UI parity fix

GMS remains source of truth. Branch `unity-gms-report`. No push.

## Bugs (user screenshots in `_bug_screens/` and `before/user-*.png`)

1. Mode select labels stuck top-left; hovered ENDLESS filled solid white; hover/press/idle motion off.
2. Story HUD missing rounded score/power panels vs `story_versus_draw_hud`.
3. Power gauge: only `파워` label, no track/fill while cue pulled back.

## Root causes

| Issue | Cause | Fix |
| --- | --- | --- |
| Labels top-left | Label `RectTransform` was a small top-left box, not the full button | `GameMakerUiButtonGraphic.Apply` places label over full `bw×bh` with MiddleCenter |
| White hover fill | Inner border used filled `Image` while GMS `draw_rectangle(..., true)` is outline-only | `GameMakerMenuOutlineImage` on InnerBorder |
| Idle motion | Missing 3-frame `spr_assistant_bar_idle` sheet | `PortMenuIdleImport` + Resources sheet |
| Info panel corners | GMS triangles were solid rects | `GameMakerMenuTriangle` |
| Missing HUD panels / empty power track | Roundrects not authored as GMS `draw_roundrect`; inventory slot chrome used stretch sprites | `GameMakerGameplayShapes.RoundRectangle` + CanvasRenderer; inventory/shop use `Button()` chrome; rebuild GameplayCanvas |
| Power fill | Cue drag fixture never armed in capture; conversion was 0.08 | `PowerPerPixel=0.075`; capture injects GMS `power_normalized=0.65` rack |

## Verification

- EditMode: **78 passed / 0 failed** (includes `MenuParityRegressionTests`, `GameplayHudParityTests`).
- PlayMode: **18 passed / 0 failed** (async pipeline run).
- Standalone `-uiParityCapture` 1280×720:
  - `after/mode-select-hover.png` — hover fill ≈ GMS `(18,102,82)`; label centroid within ~5px of button center (same as GMS).
  - `after/story-hud-idle.png` — empty power track + panels present.
  - `after/story-hud-dragging.png` — gold fill ≈2820px vs GMS 2872; `drag-state.txt`: `power=0.65 charge=11.7`.
  - `after/menu-state.csv` — press frames 5→1 on 30–34; talk tick starts after press (GMS 6-frame press).
- Side-by-sides: `compare/*.png`.

## Limits

- Capture uses injected story scores/rack and holds room simulation (same class of fixture as GMS runner).
- Cue drag screenshot uses `ApplyCaptureDrag` when InputSystem `wasPressed` does not arm against QueueStateEvent timing; charge math matches GMS distance fixture.
- Menu press in motion CSV is started with `PressStart("endless")` for the same reason; hover/idle/talk still driven by live menu state.
- Story portraits appear in dialogue only (GMS `story_versus_draw_hud`), not on the idle shooting HUD.
- Pixel diffs remain from font rasterization, roundrect tessellation, and shop icon AA; layout/colors match the audited draw branches.

## Provenance

- GMS refs: `gms/` (external runner; `capture-manifest.json`).
- Unity before: `before/` (+ `before/visible/` readable frames).
- Unity after: `after/` from rebuilt `Builds/Windows/CushionChallengeUnityPort.exe`.
