# 쿠션 챌린지 · UnityPort

[게임 소개와 조작법](../README.md) · [음원 출처](AUDIO_CREDITS.md) · [이식 초기 보고서](PORT_REPORT.md) · [개발 일지](../docs/devlog/)

## 에디터에서 실행하기

1. Unity Hub에서 이 폴더를 **Unity 6000.3.10f1**로 엽니다. [버전 정보](ProjectSettings/ProjectVersion.txt)와 [패키지 목록](Packages/manifest.json)을 확인할 수 있습니다.
2. **Play** 또는 **Ctrl+P**를 누릅니다. 기본 설정에서는 편집 중인 씬과 관계없이 `Boot`를 거쳐 야경 타이틀이 열립니다.
3. **시작**을 선택합니다. 바 입장은 클릭, Enter 또는 Space로 건너뜁니다. **Esc**는 설정창을 열고 닫습니다.

정지하면 편집하던 씬으로 돌아갑니다. 현재 씬만 실행하려면 정지 상태에서 **CushionChallenge → Play From Title**을 해제합니다. 이 선택은 해당 컴퓨터의 프로젝트에만 적용됩니다. Windows 빌드는 [PortScenes.BuildOrder](Assets/Scripts/Bootstrap/PortScenes.cs)의 첫 씬인 `Boot`에서 시작합니다.

<a id="visit-mode"></a>

## 첫 방문과 모드 선택 전환

[MainMenu 씬](Assets/Scenes/MainMenu.unity)을 열고 Hierarchy에서 **MainMenu** 오브젝트를 선택합니다. Inspector의 **GameMakerMainMenu → 첫 게임 플레이 여부** 아래에서 방문 방식을 고릅니다.

| 설정 | 시작을 누르면 | 방문 기록 |
| --- | --- | --- |
| **첫 플레이 강제** (현재 씬) | 바에서 주문하고 대화와 시범을 거쳐 스토리 경기를 시작합니다. | 읽지 않고 저장하지 않습니다. |
| **재방문 강제** | 바 입장 후 스토리·무한·클래식 중 하나를 고릅니다. | 읽지 않고 저장하지 않습니다. |
| **저장 기록 따르기** | 현재 도입부를 봤거나 첫 경기를 마쳤으면 모드를 고릅니다. 두 기록이 모두 없으면 주문합니다. | 대결을 수락해 경기를 시작할 때 도입 기록을 저장합니다. |

이 설정은 씬에 저장되므로 빌드에도 반영됩니다. 일반 플레이의 저장과 재방문을 확인하려면 **저장 기록 따르기**로 설정하고 씬을 저장한 뒤 실행하세요. 강제 모드에서도 최고 점수와 음량 설정은 유지됩니다. [방문 분기](Assets/Scripts/UI/GameMakerMainMenu.cs)와 [저장 키](Assets/Scripts/Core/PortSaveStore.cs)를 참고하세요.

## 첫 경기까지 확인할 동작

- **주문** — 1~5 또는 클릭으로 한 잔을 고릅니다. 제조와 서빙이 끝난 뒤 선택한 음료에 맞는 대사가 나옵니다. [다섯 주문 비교](../docs/devlog/2026-12-17-drink-spine/README.md)
- **대화와 시범** — 경험자와 초보자 답변은 서로 다른 설명을 거쳐 같은 내기로 이어집니다. 시범은 Space로 건너뜁니다. [두 경로의 영상과 테스트](../docs/devlog/2026-12-17-story-dialogue/README.md)
- **일시 정지** — 입장, 제조, 대화, 시범 도중 Esc로 설정을 열고 Tab으로 음향·화면을 전환합니다. Esc 또는 계속하기로 같은 지점에서 재개합니다. 재방문 후 스토리 경기 시작 화면에서 모드 선택으로 돌아갈 때는 Backspace를 누릅니다. [입력 검증](../docs/devlog/2026-12-17-intro-esc/README.md)
- **경기** — 넘길 수 있는 대사는 클릭 또는 Enter로 진행합니다. 큐대를 잡아당긴 거리로 힘을 정하고 놓아서 칩니다. 스토리 상점 단축키는 1 이동, 2 위험 샷, 3 파울 공 제거입니다.

## 테스트와 Windows 빌드

Unity CLI가 설치된 환경에서 **저장소 루트**를 기준으로 실행합니다. 같은 프로젝트를 에디터에서 열어 두었다면 에디터의 Test Runner를 사용하거나 에디터를 닫은 뒤 CLI를 실행합니다.

```powershell
unity test .\UnityPort --editor-version 6000.3.10f1 --mode EditMode
unity test .\UnityPort --editor-version 6000.3.10f1 --mode PlayMode
unity build .\UnityPort --editor-version 6000.3.10f1 --target StandaloneWindows64 --execute-method CushionChallenge.Editor.PortBuild.PerformBuild
```

[Windows 빌드 스크립트](Assets/Editor/PortBuild.cs)는 `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe`를 만듭니다. 스토리 AI 시뮬레이션은 저장소 루트에서 `python tools/story_ai_fixture_sim.py`로 실행합니다.

**방문 기록 테스트**는 **저장 기록 따르기**가 전제입니다. 2026-12-17 스토리 대사 통합 검사에서 [첫 플레이 강제](../docs/devlog/2026-12-17-story-dialogue/PlayMode-First.xml)는 34건 통과·6건 실패·1건 제외, [저장 기록 따르기](../docs/devlog/2026-12-17-story-dialogue/PlayMode-Saved.xml)는 40건 통과·1건 제외였습니다. 실패한 6건은 방문 기록을 읽거나 쓰는 검사입니다.

## 주요 파일

| 작업 | 확인할 파일 |
| --- | --- |
| 바 입장과 메뉴 | [GameMakerMainMenu](Assets/Scripts/UI/GameMakerMainMenu.cs) · [BarEntrySequence](Assets/Scripts/UI/BarEntrySequence.cs) |
| 주문과 대화 | [StoryIntroController](Assets/Scripts/UI/StoryIntroController.cs) · [대사표](Assets/StreamingAssets/story_dialogue.csv) · [런타임 데이터](Assets/StreamingAssets/story_dialogue.json) |
| 제조와 서빙 | [DrinkPreparationGraphic](Assets/Scripts/UI/DrinkPreparationGraphic.cs) · [CounterBartenderRig](Assets/Scripts/UI/CounterBartenderRig.cs) · [Spine 원본](../assets/art/drink-preparation/spine/README.md) |
| 당구 시범 | [StoryLesson](Assets/Scripts/UI/StoryLesson.cs) · [시범 영상](Assets/StreamingAssets/bar_lesson.mp4) |
| 샷과 경기 진행 | [CueAimController](Assets/Scripts/Gameplay/CueAimController.cs) · [GameRoomController](Assets/Scripts/Gameplay/GameRoomController.cs) · [StoryVersusSession](Assets/Scripts/Story/StoryVersusSession.cs) |
| 설정과 소리 | [SettingsTabs](Assets/Scripts/UI/SettingsTabs.cs) · [PortMusic](Assets/Scripts/Core/PortMusic.cs) · [PortAudio](Assets/Scripts/Core/PortAudio.cs) |

## GameMaker 이식 참고 자료

[좌표와 스폰 이식 기록](../docs/devlog/2026-11-05-unity-coordinate-port/README.md) · [초기 이식 범위](../docs/devlog/2026-11-03-unity-port/PORT_STATUS.md)

**CushionChallenge → Import Referenced GMS Sprites**는 GameMaker의 `scripts`, `objects`, `rooms`에서 참조한 `spr_*` 리소스를 루트의 `sprites/`에서 가져옵니다.

<details>
<summary>GameMaker 오브젝트와 Unity 클래스 대응표</summary>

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
| `rm_menu`, mode select | `GameMakerMainMenu`, `GameMakerMainMenuView` |
| Story intro room | `StoryIntroController`, `StoryIntroUiBuilder` |
| `obj_result` | `MatchResultPanel` |
| Options / save | `SettingsPanel`, `PortSaveStore` |
| `application_go_to_main_menu`, scenes | `SceneFlow`, `PortScenes`, `BootSceneController` |
| Runner / live trace harness | `BilliardLiveFixtureTrace`, `BilliardGmLiveTraceTests` |
| GMS sprite assets | `Resources/GameArt/**`, `PortReferencedSpriteImport` (Editor menu) |

</details>
