# 쿠션 챌린지 · Cushion Challenge

강변의 바에서 술값을 걸고 바텐더와 당구를 칩니다. 목표 공을 바로 맞히면 100점, 쿠션을 두 번 거쳐 맞히면 400점입니다. 욕심을 내다 흰 공에 닿으면 그 샷의 점수를 잃습니다.

| 첫 방문 · 오늘의 한 잔 | 스토리 · 첫 브레이크 |
| --- | --- |
| ![바텐더가 다섯 가지 음료가 적힌 메뉴판을 건네는 장면](docs/devlog/2026-12-17-menu-turn/after/order.png) | ![바텐더가 첫 샷의 파울 예외를 설명하는 경기 화면](docs/devlog/2026-12-17-story-dialogue/after/break.png) |

[Unity 실행과 빌드](UnityPort/README.md) · [음료 5종 제조 영상](docs/devlog/2026-12-17-drink-spine/after/orders.mp4) · [당구 시범](UnityPort/Assets/StreamingAssets/bar_lesson.mp4) · [개발 일지](docs/devlog/)

## 바로 플레이하기

1. Unity Hub에서 [UnityPort](UnityPort/) 폴더를 **Unity 6000.3.10f1**로 엽니다.
2. 에디터에서 **Play**를 누르고 야경 타이틀에서 **시작**을 선택합니다.
3. 칵테일, 맥주, 위스키, 보드카, 진 중 한 잔을 주문합니다. 당구 경험을 묻는 질문에 답하고 시범을 본 뒤 대결을 수락하면 첫 경기가 시작됩니다.

**바로 모드를 고르려면** `MainMenu` 씬의 `MainMenu` 오브젝트에서 `GameMakerMainMenu`의 방문 설정을 **재방문 강제**로 바꿉니다. 현재 씬은 **첫 플레이 강제**로 저장돼 매번 주문부터 시작합니다. [방문 설정과 저장 방식](UnityPort/README.md#visit-mode)을 참고하세요.

## 게임 모드

| 모드 | 목표 | 특징 |
| --- | --- | --- |
| 스토리 | 바텐더와 50합을 겨뤄 더 높은 점수 얻기 | 이기면 술값 무료, 비기면 반값, 지면 제값입니다. 점수로 아이템을 삽니다. |
| 무한 | 기회가 떨어질 때까지 최고 기록에 도전하기 | 쿠션을 거쳐 아이템을 얻습니다. 파울 공은 최대 6개입니다. |
| 클래식 | 아이템 없이 최고 기록에 도전하기 | 파울 공은 최대 4개입니다. 무한 모드와 기록을 따로 저장합니다. |

## Unity 조작

| 상황 | 조작 |
| --- | --- |
| 바 입장 건너뛰기 | 클릭, Enter 또는 Space |
| 주문과 답변 | 항목 클릭, 해당 번호 키 또는 ↑↓로 고른 뒤 Enter |
| 대화 넘기기 | 클릭 또는 Enter |
| 당구 시범 건너뛰기 | Space |
| 조준과 샷 | 큐대를 마우스 왼쪽 버튼으로 잡고 공에서 멀리 당길수록 강해집니다. 버튼을 놓으면 공이 마우스 반대쪽으로 나갑니다. |
| 스토리 상점과 무한 모드 아이템 | 1 이동 · 2 위험 샷 · 3 파울 공 제거 |
| 무한 모드 인벤토리 | 슬롯을 클릭해 사용합니다. 화살표 버튼이나 마우스 휠로 페이지를 넘깁니다. |
| 인트로와 경기 중 설정 | Esc로 열고 닫습니다. Tab으로 음향과 화면 탭을 바꿉니다. |

스토리의 첫 브레이크에만 흰 공에 닿아도 파울이 되지 않습니다. 이후에는 목표 공을 먼저 맞혀도 공이 멈추기 전에 파울이 나면 해당 샷의 득점이 취소됩니다.

<details>
<summary>무한 모드의 득점과 아이템 규칙</summary>

- 기회 3회와 파울 공 1개로 시작합니다. 파울 없이 득점하면 기회가 3회로 돌아옵니다. 실패하거나 파울이 나면 1회를 잃습니다.
- 기본 점수는 100점입니다. 목표 공에 닿기 전 쿠션을 한 번 거칠 때마다 2배가 됩니다. 쿠션 없이 연속으로 맞히면 100 → 100 → 70 → 40 → 10 → 0점으로 줄어듭니다. 쿠션을 거치거나 실패하거나 파울이 나면 연속 횟수가 초기화됩니다. 누적 점수 상한은 999,999,999점입니다.
- 아이템 게이지는 쿠션 0회, 1회, 2회 이상 득점에 각각 0, 1, 2칸 오릅니다. 일반 파울도 1칸을 채웁니다. 처음 세 보상은 3칸에 이동, 5칸에 파울 공 제거, 7칸에 위험 샷입니다. 이후에는 8칸마다 보상을 선택합니다. 한 샷에 하나만 받고 남은 칸은 이월됩니다.
- 위험 샷은 다음 한 번에 적용됩니다. 쿠션마다 10배로 계산해 1쿠션은 1,000점, 2쿠션은 10,000점입니다. 쿠션이 없으면 일반 연속 득점 규칙을 따릅니다. 성공하면 게이지가 1칸 더 차고, 파울이 나면 누적 점수와 게이지가 0이 됩니다. 보유 아이템, 보상 단계와 최고 기록은 유지됩니다.

</details>

## 개발 자료

- [스토리 대사와 분기](docs/devlog/2026-12-17-story-dialogue/README.md) · [대사 CSV](UnityPort/Assets/StreamingAssets/story_dialogue.csv) · [게임에서 읽는 JSON](UnityPort/Assets/StreamingAssets/story_dialogue.json)
- [바 입구](docs/devlog/2026-12-17-bar-window/README.md) · [메뉴판 회전](docs/devlog/2026-12-17-menu-turn/README.md) · [음료 제조](docs/devlog/2026-12-17-drink-spine/README.md) · [잔별 서빙 동작](docs/devlog/2026-12-17-serving-grips/README.md)
- [아트 가이드](docs/design/cushion-challenge-art-bible.md) · [음료 원화와 Spine 자료](assets/art/drink-preparation/README.md) · [음원 출처와 제작 방법](UnityPort/AUDIO_CREDITS.md)
- [설정창](docs/devlog/2026-12-16-settings-tabs/README.md) · [인트로 일시 정지 검증](docs/devlog/2026-12-17-intro-esc/README.md)

## GameMaker 원본

저장소 루트의 [final_project.yyp](final_project.yyp)를 GameMaker 2026.0에서 열고 기본 구성으로 실행합니다. 화면은 1280×720, 기준 속도는 60 FPS입니다. 위의 바 입장과 음료 제조 장면은 Unity판에서 볼 수 있습니다.

첫 룸은 `rm_story_intro`입니다. 도입부를 봤거나 첫 경기를 마친 기록이 있으면 `rm_menu`로 넘어갑니다. 경기와 결과는 `rm_game`에서 처리합니다. 경기 중에는 R로 다시 시작합니다. 결과 화면에서 R 또는 Enter로 다시 시작하고 Esc로 메뉴에 돌아갑니다. GameMaker의 `cushion_foul_void_save.ini`와 Unity의 `PlayerPrefs`는 별개입니다.

<details>
<summary>GameMaker 명령줄 컴파일과 정적 검사</summary>

아래는 Windows의 LTS 2026 런타임 설치 예시입니다. 설치 위치와 저장소 경로를 환경에 맞게 바꿉니다.

```powershell
& 'C:\ProgramData\GameMakerStudio2-LTS2026\Cache\runtimes\runtime-2026.0.0.23\bin\igor\windows\x64\Igor.exe' `
  '--projectool=C:\ProgramData\GameMakerStudio2-LTS2026\Plugins\@gm-tools-project-tool-win-x64\ProjectTool.exe' `
  '--runtimePath=C:\ProgramData\GameMakerStudio2-LTS2026\Cache\runtimes\runtime-2026.0.0.23' `
  '--project=D:\final_project\final_project.yyp' '--runtime=VM' `
  '--cache=D:\final_project\Build\cache' '--temp=D:\final_project\Build\temp' `
  '--of=D:\final_project\Build\prototype.win' windows Compile
```

이 구성에서는 `--projectool`로 ProjectTool을 지정해야 하며, 실제 출력은 `Build/final_project.win`입니다.

저장소 루트에서 Python으로 다음 정적 검사를 실행할 수 있습니다. `validate_project.py`는 GameMaker가 생성하는 `final_project.resource_order` 파일을 읽으므로 새로 복제했다면 먼저 IDE에서 프로젝트를 열고 저장하세요.

```powershell
python tools/validate_project.py
python tools/validate_presentation_resources.py
python tools/test_game_mode_rules.py
```

정적 검사는 리소스 등록, 룸 구성, 참조와 모드 규칙을 확인합니다. 실제 컴파일과 플레이는 GameMaker에서 확인합니다. 별도 검사인 [validate_modes.py](tools/validate_modes.py)는 결과 화면의 예전 좌표 판정 방식을 전제하므로 현재 [버튼 판정 코드](objects/obj_result/Step_0.gml)에서 실패합니다.

당구대 스프라이트의 위치는 `(160, 90)`이며, 플레이 영역은 `(210, 140)`부터 `(1070, 560)`까지입니다. `rm_game`은 인스턴스를 만들기 전에 이 영역을 `global.table_left`, `global.table_top`, `global.table_right`, `global.table_bottom`에 설정합니다.

</details>
