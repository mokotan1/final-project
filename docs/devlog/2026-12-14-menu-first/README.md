# 첫 실행은 야경 타이틀에서

2026-12-14 · 쿠션 챌린지 Unity판 · Windows x64 · 1280×720, 24fps

[수정 전 5초](before/first-launch.mp4) · [수정 후 5초](after/first-launch.mp4) · [전환 기록 전](before/route.csv) · [전환 기록 후](after/route.csv)

처음 실행해도 타이틀에서 입력을 기다린다. **시작 → STORY → START**를 누르면 처음 방문한 손님에게 바텐더가 기존 여섯 줄의 튜토리얼을 시작한다. 이어서 대결 시작 그림을 한 번 보여준다. 모드 선택 중 뒤로 가거나 무한·클래식을 플레이해도 스토리 안내를 본 것으로 저장하지 않는다. 이전에 안내를 마쳤거나 첫 대결을 끝낸 경우에는 스토리 대결 시작 그림으로 바로 넘어간다.

| 같은 입력에서 비교한 장면 | 수정 전 | 수정 후 |
| --- | --- | --- |
| 12프레임, 입력 전 | [바로 대사](before/launch.png) | [야경 타이틀](after/launch.png) |
| 40프레임, 시작 클릭 후 | [대사](before/mode.png) | [모드 선택](after/mode.png) |
| 66프레임, 스토리 선택 후 | [대사](before/story.png) | [스토리 설명](after/story.png) |
| 98프레임, START 클릭 후 | [대사](before/tutorial.png) | [실내 첫 인사](after/tutorial.png) |

## 재현과 검증

[촬영 코드](../../../UnityPort/Assets/Scripts/UI/FirstLaunchCapture.cs)가 첫 방문 상태로 Boot부터 실행해 가상 마우스로 24, 48, 72프레임에 같은 좌표를 클릭했다. 전후 모두 120장이다. 수정 전에는 줄곧 StoryIntro였고 수정 후에는 24프레임에 모드 화면, 54프레임에 스토리 선택, 79프레임에 StoryIntro를 확인했다. 최종 영상에는 [포즈와 실내 배경 수정](../2026-12-14-bartender-poses/README.md)도 들어 있다. 동시 실행 중 입력이 전달되지 않은 한 건은 단독 재촬영으로 확인했다.

- [PlayMode](PlayMode.xml)에서 28건 통과, 1건 제외. 첫 실행, 뒤로 가기, 방문 기록, 모드별 진입, 여섯 줄을 넘긴 뒤 대결 진입, 대화 자세와 결과 표정을 확인했다. 배치 실행의 가상 포인터 입력 테스트 한 건은 기존 제외 항목이다.
- [EditMode](EditMode.xml)에서 153건 통과, 1건 제외. 제외한 항목은 기준 데이터 수동 검토용 내보내기다.
- 테스트는 Unity 6000.3.10f1 기준이다. Windows 미리보기 빌드만 갱신했다.
