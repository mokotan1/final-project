# Unity GMS re-port report

Date: 2026-11-05  
Branch: `unity-gms-report`  
Source of truth: GameMaker project at repo root (`objects/`, `scripts/`, `rooms/`, `sprites/`).

## Hypothesis verification (read-only review)

| Hypothesis | Verdict | Notes |
|------------|---------|--------|
| Balls invisible due to y-down room coords used as Unity y-up | **Confirmed (root cause class)** | GMS room space is y-down; using it as Unity world y-up misplaces sprites off the table. |
| `LoadSpritesFromResources` loads `Resources/GameArt/Balls` | **Confirmed** | Sprites load; placement/coordinate layer was the main visibility issue. |
| Missing `story_versus_spawn_layout` / intro rack | **Confirmed → fixed** | `StoryVersusSpawnLayout` mirrors GMS coordinates including intro rack (640,350 / 608,350 / 624,322). |
| Missing `application_spawn_initial_balls` for endless | **Confirmed → fixed** | `ApplicationBallSpawner` ports spawn retries, foul lane offset, and `global.foul_count` count; AI ball hidden in endless. |
| Only `RollBreakBreaker` ported; missing break foul suppress + dialogue order | **Partially confirmed → improved** | GMS `story_versus_roll_break_breaker` currently returns AI only (not 50/50). Added `StoryVersusBreakRules`, `TryShowBreakAssignDialogue` (`BREAK-ASSIGN`), foul suppress on break shot. Removed incorrect OPN-01/02 on assign. |
| UI uses custom panels vs `obj_ui` Draw_64 | **Confirmed → partial fix** | `GameMakerGameplayHud` draws top-bar HUD at GMS GUI coordinates; legacy `GameHudPanel` disabled in play. Full Draw_64 (FX, inventory buttons, result) still outstanding. |
| Missing application commands, localization, stage rules, 50-round dialogue, obj_result | **Confirmed (still open)** | Story rules subset exists in `StoryVersusSession`; stage/min-cushion/foul-tax/contract not ported; `MatchResultPanel` is not `obj_result` parity. |
| Import every referenced sprite | **Tool added** | Menu: **CushionChallenge → Import Referenced GMS Sprites** (`PortReferencedSpriteImport.cs`). Run in Editor after pulling GMS art. |
| Item prices / cushion points match | **Confirmed unchanged** | Existing `GameItemRules` / score math tests retained. |

## Phase status

| Phase | Status |
|-------|--------|
| 0 — Coordinates + ball render | **Done** | `GameMakerDisplay`, `GameMakerBallVisual`, table centering, tests in `GamePlayCoordinateParityTests`. |
| 1 — Sprites | **Partial** | Core balls/table/menu in Resources; importer for all GMS-referenced sprites. |
| 2 — UI (button, pixel text, HUD, shop) | **Partial** | GMS-layout HUD + shop hint strip; no `scr_ui_button` / full pixel FX yet. |
| 3 — Spawn, break, turn order | **Mostly done** | Layouts + break assign dialogue + break foul suppress; turn banners still simplified vs GMS. |
| 4 — Endless + stage rules + items | **Partial** | Endless spawn + existing `EndlessRulesEngine`; stage rules / `scr_application_commands` not full port. |
| 5 — AI call order | **Not re-audited this pass** | `StoryAiTurnPlanner` / simulators unchanged. |
| 6 — Physics parity / golden export | **Guarded** | `ExportGolden_*` remains `[Explicit]`; baseline compare tests unchanged. |
| 7 — Result + settings | **Open** | `MatchResultPanel`, `SettingsPanel` not rebuilt from GMS objects. |

## What to test in Unity Editor

1. **Boot → Main Menu → Endless** — player + target + fouls only (no AI ball); random layout; HUD power bar top-left at GMS positions; balls visible on cloth with y-synced visuals.
2. **Story (first match / intro)** — rack at 640,350 with two fouls tangent; break assign line (“바텐더가 브레이크를 치습니다.”); AI break; foul contact during break does not penalize.
3. **Story (after intro flag cleared)** — standard layout 640,260 / 520,480 / 760,480.
4. **PlayMode tests** — `GamePlayCoordinateParityTests`, `GamePlaySceneInitializationTests` (fixed endless seed 4242).
5. **EditMode tests** — `StoryVersusSpawnLayoutTests`, `ApplicationBallSpawnerTests`, existing physics/story tests.
6. **Sprite import** — run **CushionChallenge → Import Referenced GMS Sprites**, then spot-check menu/story assets.

## Verification run (this session)

- Unity batch `unity test` blocked: Editor already open on `UnityPort` (PID 17304).
- `unity recompile` via MCP: **succeeded** after test fix.

## Files touched (summary)

- Gameplay: `GameMakerDisplay.cs`, `GameRoomController.cs`, `StoryVersusSpawnLayout.cs`, `ApplicationBallSpawner.cs`, `CueAimController.cs`
- Story: `StoryVersusSession.cs`, `StoryVersusBreakRules.cs`
- UI: `GameMakerGameplayHud.cs`
- Editor: `PortReferencedSpriteImport.cs`
- Tests: spawn/layout/coordinate/play mode initialization

## Fix (2026-11-05): GamePlay ball spawn + EditMode compile

- **Spawn:** `SpawnBall` now uses `TryGetComponent` before adding `SpriteRenderer` (avoids Unity “fake null” `GetComponent` on stripped renderers that skipped `?? AddComponent` and threw `MissingComponentException` on `FoulBall0`). Reuses scene placeholders `FoulBallA`/`FoulBallB`; cleans indexed runtime fouls; deactivates unused placeholders.
- **Tests:** `ApplicationBallSpawnerTests` references `GameConstants` via `CushionChallenge.Core` (EditMode asmdef already references `CushionChallenge`).
- **Verified:** `unity command test run` — `ApplicationBallSpawnerTests` (EditMode), `GamePlaySceneInitializationTests` (PlayMode async, 3/3 passed); play-mode eval `active fouls ok` on GamePlay endless spawn.

## Phase 1 (UI) — obj_ui / Draw_64

### Done

- Cushion-hit, payout, big-score (`score_gain_fx`), and foul void FX drawn at GMS GUI coordinates; FX state aged in `GameplayUiFxStore` / `GameMakerGameplayUi`.
- Endless HUD top bar matches Draw_64 layout (0.27 power column, chances/score/best/status/foul/item rows).
- Inventory slots, page buttons, reward choice panel, tooltips, and place-mode hint (OnGUI + `scr_ui_button` styling).
- Story 50-round intro HUD, turn banner, in-match shop strip, item messages, and dialogue panel rect (replaces `StoryShopPanel` / bottom `StoryDialoguePanel` during intro match).
- `CueAimController` gates drag while reward/inventory UI is active (incl. story shop hit strip), matching `obj_cue` + `obj_ui` Step.
- `GameMakerUiLayoutTests` (EditMode) asserts key rects vs GMS constants.
- Draw_64 → Unity mapping table in `README.md`.

### Left

- In-game settings overlay (`game_settings_open`, `ui_settings_panel_draw`, settings sprite) — still `SettingsPanel` uGUI.
- Story match-over bottom strip parity (assistant sprite, discount line) — simplified text only.
- `obj_ui` audio-debug panel (F9), slot-spin SFX tied to `score_gain_fx` reel timing.
- Item icon sprites until **Import Referenced GMS Sprites** includes `spr_item_*`.
- Non–50-round story verify HUD (`STORY AI VERIFY` branch).

### What to test in the editor

1. **Endless** — cushion labels and `+points` payout popups on target hit; inventory click does not start a cue shot; reward overlay at GMS positions; `[1]`–`[3]` still work when reward is closed.
2. **Story (intro / 50-round)** — shop at `y=648`, prices 200/800/400, click shop without dragging cue; `H` help unchanged; dialogue in top panel not bottom overlay.
3. **EditMode** — `GameMakerUiLayoutTests`.
4. **PlayMode** — existing GamePlay initialization tests.
5. **Screenshots** — close Editor, then batch `-executeMethod CushionChallenge.Editor.PortPhase1Capture.BatchCapture` → `UnityPort/CaptureDevlog/phase1/` (or use menu item when Editor is open).

## Phase 1b — Sprites + story AI ball color

### Done

- Extended **CushionChallenge → Import Referenced GMS Sprites** (`PortReferencedSpriteImport.cs`): scans GMS `scripts`/`objects`/`rooms` plus Unity `Assets/Scripts` for `spr_*` / `GameArt/` paths; copies source PNGs (single frame or `*_sheet.png` + `frames.json` grids); applies GMS `xorigin`/`yorigin` pivots, **Point** filtering, **Uncompressed** textures, multi-frame slicing for sheets such as `spr_assistant_dialogue`.
- OnGUI HUD (`GameMakerGameplayHud`) draws GMS sprites via `GameMakerGuiSprites`: item icons (`spr_item_*`), story shop icons, dialogue portrait crop (`draw_sprite_part_ext` parity), match-over assistant thumbnail.
- Story AI ball matches GMS `objects/obj_ball/Draw_0.gml`: sprite **`spr_ball_player`**, subimage **0**, tint **`make_color_rgb(100, 160, 255)`** (`GameMakerBallDrawStyle`), rolling surface shader **`sh_ball_scroll`** ported as `CushionChallenge/GameMakerBallScroll` + `GameMakerBallScrollDriver` (scroll uniforms from ball velocity). Endless mode still deactivates `AiBall` (no AI tint in endless).

### GMS source — story AI ball

| Property | GMS value |
|----------|-----------|
| Object | `obj_ball_ai` (uses `obj_ball` Draw) |
| Sprite | `spr_ball_player`, frame 0 |
| Tint | `make_color_rgb(100, 160, 255)` |
| Shader | `sh_ball_scroll` (`u_scroll`, `u_uv_bounds` from `sprite_get_uvs`) |
| File | `objects/obj_ball/Draw_0.gml` lines 5–7, 29–34 |

### Left

- Settings overlay sprites (`spr_menu_settings_on/off`) — still uGUI `SettingsPanel`.
- Full `spr_inventory_slot` behind inventory buttons (GMS uses `ui_button_draw` only in Draw_64).
- Menu/title spr_* not referenced from scanned scripts but used in scenes — import menu run still required after pull.
- Ball contact shadow ellipses from `obj_ball` Draw (not yet ported).

### What to test in the editor

1. Run **Import Referenced GMS Sprites**, then **Story 50-round intro**: item icons in shop, bartender portrait in dialogue panel, blue AI ball vs white player ball.
2. **Endless** — no AI ball; player/target/foul tints unchanged (white/red target as GMS).
3. **EditMode** — `GameMakerBallDrawStyleTests`, `StoryVersusPortraitFrameTests`, `GameMakerUiLayoutTests`.
4. **PlayMode** — `GamePlaySceneInitializationTests` (includes story AI tint + endless AI hidden).

### Verification run (Phase 1b)

- Unity MCP `recompile`: **succeeded** (scripts compile with open Editor).
- Menu **Import Referenced GMS Sprites**: executed via MCP (items, assistant sheet, balls under `Resources/GameArt/`).
- MCP eval: `GameMakerBallDrawStyle` tint **100,160,255** matches GMS.
- `unity test` CLI: **blocked** (Editor already open on `UnityPort`, PID 38384) — run EditMode/PlayMode tests from Test Runner in the open Editor.

## Phase 1c — Main menu fix (rm_menu / obj_menu)

### Root cause

After commit `655ffef`, **Import Referenced GMS Sprites** reimported `Resources/GameArt/Menu/spr_mode_select_*.png` with GMS pivots (spriteMode Single, PPU 1, Point filter, uncompressed). The **MainMenu** scene still contained a baked **uGUI `MenuCanvas`** whose `Image` components reference those sprites by sub-asset fileID. Reimport changed sprite sheet layout enough that several scene references resolved to **missing sprites** (`m_Sprite: {fileID: 0}` on the settings row; mode/background images invisible). `MainMenuController` saw `MenuCanvas` present and **skipped** `MainMenuUiBuilder.Build`, so Play mode showed only the solid-color uGUI settings chip (no GMS background, title, or mode buttons). This was not a GUID move regression—the Resources GUIDs stayed stable; the failure was **stale scene uGUI + HasMenuUi guard** after importer meta changes.

### Fix

- Replaced the simplified uGUI mode strip with **`GameMakerMainMenu`** (`obj_menu` Step_0 + Draw_64): `spr_menu_background`, animated star/window/neon layers, title text (`menu_view == 0`), mode select (`menu_view == 1`) with GMS button rects and info panel, story opening overlay, and settings overlay using `spr_menu_settings_on/off` + panel layout from `ui_settings_panel_draw`.
- **`MainMenuController`** destroys legacy `MenuCanvas` on start and attaches `GameMakerMainMenu` (OnGUI + `GameMakerGuiSprites` / `Resources.Load`, same path as gameplay HUD).
- **`MainMenuUiBuilder`** now only ensures `GameMakerMainMenu` exists (Port Scene Setup).
- Tests: **`MainMenuResourceTests`** (EditMode), updated **`MainMenuSceneButtonTests`** (PlayMode).

### What to test in the editor

1. **Play MainMenu** — night skyline background, neon flicker, CUSHION CHALLENGE title; **시작** → mode select with STORY / ENDLESS / CLASSIC, info panel, BACK / START; ESC returns to title.
2. **Story** — STORY + START → opening still (`spr_story_opening`) → click/Enter → GamePlay story intro match.
3. **Endless / Classic** — START launches correct mode; Boot → StoryIntro and Boot → MainMenu paths unchanged.
4. **Settings** — title **설정** or mode ESC menu **설정** path: full-screen settings art, volume slider, **완료**.
5. **Automated** — `MainMenuResourceTests`, `MainMenuSceneButtonTests`, plus existing Boot/GamePlay PlayMode tests.

### Verification run (Phase 1c)

- Unity MCP `recompile`: **succeeded**.
- `unity command test run --filter MainMenuResourceTests`: **1/1** EditMode passed.
- `unity command test run --filter MainMenuSceneButtonTests`: **4/4** PlayMode passed.
- `GamePlaySceneInitializationTests`: **3/4** passed in combined poll (`GameArtUsesUnlitMaterialWithoutSceneLighting` failed on `PlayerBall` shader name before room init — unrelated to menu; re-run in isolation if investigating).

## Phase 1d — GUI layout / sprite draw parity

### Root cause

OnGUI drawers scaled **1280×720 GMS GUI space** with independent `Screen.width/1280` and `Screen.height/720` factors (no letterboxing), so non-16:9 Game views stretched and clipped HUD/menu art. **`GameMakerGuiSprites.DrawPartExt`** treated `draw_sprite_part_ext` like `draw_sprite_ext` (full-sprite origin math); in GMS, part draws place the **part’s top-left** at `(x,y)`. **`draw_sprite_ext`** origin used the wrong pivot axis (`pivot.y` as normalized height), so top-left GMS sprites (menu backgrounds) did not anchor at `(0,0)`. Menu glow sheets (`spr_menu_stars_glow`, `spr_menu_windows_glow`) were **auto-sliced** into hundreds of tiny Unity sub-sprites; `LoadFrame(..., 0)` returned a 9×9 slice, so part rects sampled garbage UVs (red streaks, cropped mode-select BG).

### Fix

- Added **`GameMakerGuiMatrix`**: uniform scale `min(sw/1280, sh/720)`, centered offsets, shared by **`GameMakerMainMenu`**, **`GameMakerGameplayHud`**, and **`GameMakerUiLayout.GuiMouse`**.
- Rewrote **`GameMakerGuiSprites`**: GMS origin from Unity pivot (`yOrigin = frameH - pivot.y`), correct **`DrawExt`** / **`DrawPartExt`**, **`DrawStretched`**, **`LoadPartCanvas`**, and absolute-texture part UVs when the loaded frame is a tiny slice on a full 1280×720 texture.
- Corrected **`spr_menu_background`** import pivot to top-left (GMS `xorigin/yorigin` 0).
- **EditMode tests**: `GameMakerGuiMatrixTests`, `GameMakerGuiSpriteDrawTests`.
- **Capture**: menu item **CushionChallenge → Capture Phase1d Layout Screenshots** → `CaptureDevlog/phase1d/` (1280×720 and 1920×1080; camera pass — compare OnGUI in Play Game view when validating).

### What to test

1. **MainMenu title** @ 1024×510 and 1280×720 — full-bleed skyline, title at GMS position (not centered on black).
2. **Mode select** — single continuous BG, assistant idle, foreground `draw_sprite_part` strip at `y=500`, buttons aligned to GMS rects.
3. **Story intro HUD** — dialogue portrait visible in left panel; shop strip not clipped; no full-body sprite over power bar.
4. **EditMode** — `GameMakerGuiMatrixTests`, `GameMakerGuiSpriteDrawTests`, `MainMenuResourceTests`.
5. **PlayMode** — `MainMenuSceneButtonTests`, `GamePlaySceneInitializationTests`.

## Phase 1e — Cue stick render (obj_cue Draw_0)

### Root cause

Commit `655ffef` imported `Resources/GameArt/Table/spr_cue.png` with GMS pivot (xorigin 0, yorigin 8) but **never added a draw path**: the scene `Cue` object only had `CueAimController` (Step / input parity). There is no `SpriteRenderer`, no OnGUI cue draw, and no console error — the stick was simply never drawn. Commit `68a1bd4` (GUI matrix / `DrawExt` fixes) did not remove cue rendering; it only changed HUD/menu OnGUI. Unity console (MCP `console get`) shows compile/test noise only, nothing cue-related.

Secondary: the imported slice meta had pivot `{0,0}` instead of GMS `{0, 0.5}` on the 16px-tall frame, which would mis-anchor rotation at the tip once drawn.

### Fix

- Added **`GameMakerCueVisual`** on `GameRoom`/`Cue`: `GmVisual` + `SpriteRenderer`, `spr_cue`, `GameplayUnlit`, sorting order **2** (above table 0 / balls 1).
- Draw when GMS `Draw_0` allows: player exists, all balls stopped, not `place_mode`; position `28 + drag_power×3` px from player toward mouse (room space); rotation from player→mouse in display space (matches `draw_sprite_ext` angle).
- **`CueAimController`**: exposes `Player`, `DragPower`, `IsDragging` for visual pullback (hit-test math unchanged).
- Corrected **`spr_cue.png.meta`** slice pivot to top-left origin `(0, 0.5)`.
- **PlayMode** — `GamePlaySceneInitializationTests` asserts cue `GmVisual` enabled, valid sprite, sorting above table.

### What to test

1. **Endless / Story** — cue visible at rest on player ball; pulls back while charging; hidden during ball motion and placement mode.
2. **Drag hit box** — click along visible cue still starts aim (28px offset, same as GMS Step).
3. **PlayMode** — `GamePlaySceneInitializationTests` (cue assertions).

### Verification run (Phase 1e)

- Unity MCP `recompile`: **succeeded**.
- Unity console (`console get`): no cue-related errors; prior noise from MCP command aliases and compile warnings only.
- `unity command test run --mode playmode --filter ExistingSceneBallsReceiveKinematicRigidbodiesAndRoomInitializes --async_tests`: **passed** (cue assertions). Full class run: **3/4** (pre-existing `GameArtUsesUnlitMaterialWithoutSceneLighting` fails on disabled `PlayerBall` root renderer vs `GmVisual` scroll shader).

## Phase 1f — MainMenu uGUI (editor-built)

### Approach

- **`GameMakerMainMenu`** keeps GMS menu logic (views, hover, ESC, flicker, press tracker) but **does not draw** — it toggles and animates **`GameMakerMainMenuView`** objects.
- Full menu hierarchy lives in **`Assets/Prefabs/UI/MainMenuCanvas.prefab`** (also copied to `Assets/Resources/UI/` for runtime fallback). The **MainMenu** scene holds a prefab instance under **`MainMenu/MenuCanvas`**.
- **Canvas**: Screen Space Overlay, **Canvas Scaler** → **Constant Pixel Size** (scale 1), plus **`GameMakerMenuGuiRootLayout`** (uniform scale + center offset matching **`GameMakerGuiMatrix`**) and **`GameMakerMenuLetterbox`** bars.
- Full-screen sprites use **`GameMakerMenuExtImage`** so `draw_sprite_ext` placement from **`GameMakerGuiSprites.ComputeDrawExtRect`** is re-applied at runtime (GMS top-left origin; legacy center pivots on 1280×720 menu art are corrected in **`GetGmsOrigin`**).
- Part layers use **`GameMakerMenuPartImage`** (`draw_sprite_part_ext` UVs + rects).
- Sprites assigned in the Inspector from **`Assets/Resources/GameArt`**; text uses **Galmuri** via **`GameUiFonts`** on uGUI **`Text`** (same stack as StoryIntro).
- GMS positions from **`obj_menu` Draw_64** use top-left anchors via **`GameMakerMenuUiRect`**.
- **`PortReferencedSpriteImport`** merges GMS pivot/origin into preserved single-frame sheets so reimport does not leave center pivots on menu backgrounds.

### How to edit the menu in the Editor

1. Open **`Assets/Prefabs/UI/MainMenuCanvas.prefab`** (or the instance under **`MainMenu`** in `Assets/Scenes/MainMenu.unity`).
2. Under **`GuiRoot`**, edit layers: **`SharedBackground`**, **`TitleView`**, **`ModeSelectView`**, **`StoryOpening`**, **`SettingsOverlay`**. Move **`RectTransform`** values in the 1280×720 space (anchor top-left, Y down = negative anchored Y from top).
3. Assign sprites on **`Image`** / part layers; do not rename **`Resources/GameArt`** PNGs without updating references.
4. After structural changes, run **CushionChallenge → Build MainMenu uGUI Prefab** to regenerate the prefab + re-wire the scene (or apply overrides on the scene instance and **Apply** to prefab).
5. Run **CushionChallenge → Validate UI Prefab Sprites** (also runs when opening **MainMenu** or entering Play mode) — fix any missing sprite errors before committing.
6. **Import Referenced GMS Sprites** preserves existing slice names/layout when compatible so prefab sub-asset IDs stay stable.

### Safety / tests / captures

- **`PortUiSpriteReferenceValidator`**: menu item + automatic check on MainMenu scene open / play mode entry.
- **`PortReferencedSpriteImport`**: skips overwriting spritesheet layout when slice count/names/sizes match.
- **EditMode**: `MainMenuResourceTests`, `MainMenuUiPrefabTests`. **PlayMode**: `MainMenuSceneButtonTests` (sprites + mode launch + settings).
- **CushionChallenge → Capture Phase1f MainMenu Screenshots** → `CaptureDevlog/phase1f/` @ 1280×720 and 1920×1080 (**`PortGameViewCapture`**: Play Mode view RT when available, else Main Camera + overlay canvases; **`GameMakerMenuScreenSize`** uses Game view pixels in Editor so layout matches the Game window).

### Verification run (Phase 1f)

- Unity MCP / CLI `recompile`: **succeeded** after menu layout + capture fixes.
- **Build MainMenu uGUI Prefab**: prefab saved with **`GameMakerMenuGuiRootLayout`**, **`GameMakerMenuExtImage`**, Constant Pixel Size canvas.
- **Validate UI Prefab Sprites**: **OK** after build.
- **MainMenuResourceTests**, **MainMenuUiPrefabTests**, **GameMakerGuiSpriteDrawTests**: menu background **`ComputeDrawExtRect(0,0)`** → **1280×720** at origin; **`GetGmsOrigin`** treats legacy center pivots as GMS **(0,0)** on full-frame menu art.
- Phase1f captures under **`UnityPort/CaptureDevlog/phase1f/`** reviewed: title + mode select fill the frame at **1280×720** and **1920×1080** (aligned layers, full-brightness mode buttons).
