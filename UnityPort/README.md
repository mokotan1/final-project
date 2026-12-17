# Cushion Challenge — UnityPort

GameMaker `final_project`의 Unity 이식 프로토타입입니다. 원본과 **별도 프로젝트**이며, GameMaker 소스/미커밋 변경은 건드리지 않습니다.

**진행 상황:** `PORT_REPORT.md`  
**좌표/스폰 작업 일지:** `docs/devlog/2026-11-05-unity-coordinate-port/`

## 요구 사항

- Unity **6000.3.10f1** (Universal 2D 템플릿으로 생성됨)

## 열기

```powershell
unity open D:\final_project\UnityPort
```

또는 Hub에서 `UnityPort` 폴더를 선택합니다.

## 에디터에서 플레이

상단 ▶ 또는 Ctrl+P로 야경 타이틀에서 시작합니다. **시작**을 누르면 바에 들어가 자리에 앉습니다. 클릭, Enter, Space 또는 Esc로 입장 연출만 건너뛸 수 있습니다. 정지하면 편집하던 씬으로 돌아옵니다.

첫 방문이거나 이전 버전의 도입 기록만 있으면 바텐더와 바로 대화합니다. 대결 그림을 넘겨 스토리 경기를 시작하면 다음 입장부터 모드를 고를 수 있습니다. 이미 첫 경기를 끝낸 기록이 있으면 기존처럼 모드 선택이 열립니다.

현재 씬을 직접 테스트하려면 정지 상태에서 **CushionChallenge → Play From Title** 체크를 끕니다. 이 선택은 이 컴퓨터의 해당 프로젝트에만 저장됩니다. 빌드의 시작 씬은 Boot로 유지됩니다.

## 검증

```powershell
unity test D:\final_project\UnityPort --editor-version 6000.3.10f1 --mode EditMode
unity test D:\final_project\UnityPort --editor-version 6000.3.10f1 --mode PlayMode
unity build D:\final_project\UnityPort --editor-version 6000.3.10f1 --target StandaloneWindows64 --execute-method CushionChallenge.Editor.PortBuild.PerformBuild
python D:\final_project\tools\story_ai_fixture_sim.py
```

빌드 결과: `Builds/Windows/CushionChallengeUnityPort.exe`

Editor가 이미 열려 있으면 CLI `unity test`는 실패합니다. Editor를 닫거나 Test Runner에서 실행하세요.

## GMS → Unity 매핑 (주요)

| GameMaker | Unity |
|-----------|--------|
| `scr_physics` / `obj_ball_*` Step | `BilliardBallMotor`, `BilliardCushionPhysics`, `BilliardPhysicsWorld` |
| `physics_table_bounds`, rm_game table | `GameConstants`, `TableCushionLayout` |
| Room x/y (y-down) | `GameMakerDisplay`, `GameMakerBallVisual` |
| `application_spawn_ball`, `application_spawn_initial_balls` | `ApplicationBallSpawner`, `GameRoomController.ApplyEndlessSpawnLayout` |
| `story_versus_spawn_layout`, `story_versus_spawn_ball_at` | `StoryVersusSpawnLayout`, `GameRoomController.ApplyStorySpawnLayout` |
| `story_versus_init`, `story_versus_*` shot/turn | `StoryVersusSession` |
| `story_versus_break_foul_rules_suppressed` | `StoryVersusBreakRules` |
| `story_versus_show_break_assign_dialogue` | `StoryVersusSession.TryShowBreakAssignDialogue` |
| `scr_story_ai` / simulate | `StoryAiSimulator`, `StoryAiTurnPlanner`, `StoryAiShotPicker` |
| `scr_game_rules`, endless items | `EndlessRulesEngine`, `EndlessItemProgression`, `EndlessScoreMath` |
| `scr_application_commands` (subset) | `GameRoomController` input handlers, `PortSaveStore` |
| `obj_ui` Create_0 layout | `GameMakerUiLayout` |
| `obj_ui` Step_0 (FX age, inventory/shop input) | `GameMakerGameplayUi` |
| `obj_ui` Draw_64 — `global.cushion_fx` | `GameMakerGameplayHud.DrawCushionFx`, `GameplayUiFxStore` |
| `obj_ui` Draw_64 — `global.payout_fx` | `GameMakerGameplayHud.DrawPayoutFx` |
| `obj_ui` Draw_64 — `global.score_gain_fx` | `GameMakerGameplayHud.DrawScoreGainFx` |
| `obj_ui` Draw_64 — `global.score_void_fx` | `GameMakerGameplayHud.DrawScoreVoidFx` |
| `obj_ui` Draw_64 — endless top bar (power + status) | `GameMakerGameplayHud.DrawEndlessHud` |
| `obj_ui` Draw_64 — `place_mode` hint | `GameMakerGameplayHud.DrawPlaceModeHint` |
| `obj_ui` Draw_64 — inventory slots / paging | `GameMakerGameplayHud.DrawInventory`, `GameMakerGameplayUi.HandleEndlessInventoryInput` |
| `obj_ui` Draw_64 — `reward_choice_open` | `GameMakerGameplayHud.DrawRewardChoice` |
| `obj_ui` Draw_64 — item tooltip | `GameMakerGameplayHud.DrawItemTooltip` |
| `obj_ui` Draw_64 — `story_versus_draw_hud()` | `GameMakerGameplayHud.DrawStoryHud` (+ shop/banner/dialogue) |
| `scr_ui_button` | `GameMakerUiButton`, `GameMakerUiPressTracker` |
| `scr_ui_pixel_text` / `ui_text_fit_px` | `GameMakerPixelTextGui`, `GameUiFonts` (Galmuri) |
| `obj_cue` Step (cue drag gate, shop strip) | `CueAimController.CanDragCue`, `GameMakerGameplayUi.BlocksCueDrag` |
| Legacy Unity overlay panels | `GameHudPanel`, `StoryShopPanel`, `EndlessRewardChoicePanel` *(disabled in play)* |
| `obj_cue` | `CueAimController` |
| `obj_story_versus_game` / `obj_game` | `GameRoomController` |
| `rm_menu`, mode select | `MainMenuController`, `MainMenuUiBuilder` |
| Story intro room | `StoryIntroController`, `StoryIntroUiBuilder` |
| `obj_result` | `MatchResultPanel` *(레이아웃 비동등)* |
| Options / save | `SettingsPanel`, `PortSaveStore` |
| `application_go_to_main_menu`, scenes | `SceneFlow`, `PortScenes`, `BootSceneController` |
| Runner / live trace harness | `BilliardLiveFixtureTrace`, `BilliardGmLiveTraceTests` |
| GMS sprite assets | `Resources/GameArt/**`, `PortReferencedSpriteImport` (Editor menu) |

## 스프라이트

Unity 메뉴 **CushionChallenge → Import Referenced GMS Sprites** — GMS `scripts`/`objects`/`rooms`에서 참조된 `spr_*`만 `sprites/`에서 복사합니다.

## 조작 (현재)

- 메인 메뉴: Story / Endless / Classic
- 플레이: 마우스 조준, 좌클릭 홀드로 차지 후 릴리즈
- Story: `[1]` 이동 `[2]` Risk `[3]` 파울 제거, `Space` 대사 스킵
- Endless: 인벤/보상 키 — `GameRoomController` / `EndlessRulesEngine` 참고

## 이식 범위 (레거시)

`docs/devlog/2026-11-03-unity-port/PORT_STATUS.md` — 초기 프로토타입 범위; 최신 상태는 `PORT_REPORT.md` 우선.
