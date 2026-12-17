# 모드 선택 화면의 BACK·START 정렬

2026-12-14 · Windows 미리보기 · 1280×720

[기본 화면 전](before/mode.png) · [후](after/mode.png) / [스토리 선택 전](before/story.png) · [후](after/story.png) / [누른 상태 전](before/pressed.png) · [후](after/pressed.png)

버튼의 금색 테두리를 기준으로 측정했다. 두 버튼 모두 286×85px, 위쪽 y 좌표는 590을 유지했다. START 오른쪽은 모드 설명창의 금색 테두리에 맞췄다.

| 측정 항목 | 전 | 후 |
| --- | ---: | ---: |
| BACK 왼쪽 여백 | 20px | 44px |
| START 오른쪽 여백 | 214px | 44px |

편집용과 실행용 프리팹, 프리팹 생성 코드를 함께 수정했다. 마우스 판정은 각 버튼의 실제 사각형을 읽는다. [EditMode 테스트](EditMode.xml)에서 양쪽 여백과 높이, 새로 포함되거나 제외된 좌표를 두 프리팹에서 확인했다.

[수정 전 영상](before/first-launch.mp4) · [수정 후 영상](after/first-launch.mp4) · [전환 기록 전](before/route.csv) · [전환 기록 후](after/route.csv)

같은 Windows 환경에서 초당 24장씩 5초간 촬영했다. 시작, STORY, START 순서와 클릭 시점은 같고, START의 클릭 위치만 새 버튼 중앙에 맞춰 x=920에서 1093으로 옮겼다. 두 영상 모두 79프레임에 첫 대사로 진입했다.
