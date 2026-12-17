# 인트로에서 ESC로 설정 열기

[변경 전 영상](before/intro.mp4) · [변경 후 영상](after/intro.mp4) · [시범 영상과 경기 시작 화면](after/lesson/intro.mp4)

바 입장 연출, 주문과 제조, 대화, 당구 시범, 경기 시작 화면에서 ESC로 기존 설정창을 열고 닫는다. 계속하기로 닫아도 같은 지점에서 이어진다. 설정창이 열려 있는 동안 선택, 대사 넘기기, 시범 건너뛰기, 경기 시작 입력이 뒤로 전달되지 않는다.

| 시점 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 입장 27프레임 | [입장을 건너뜀](before/entry.png) | [문 앞에서 설정](after/entry.png) |
| 주문 122프레임 | [메뉴판](before/order.png) | [음향 탭](after/order.png) |
| Tab 입력 뒤 | [메뉴판](before/screen.png) | [화면 탭](after/screen.png) |
| 맥주 제조 207프레임 | [제조](before/drink.png) | [설정과 일시 정지](after/drink.png) |
| 서빙 뒤 356프레임 | [대화](before/dialogue.png) | [대화 위 설정](after/dialogue.png) |

입장을 빠르게 넘길 때는 클릭, Enter 또는 Space를 쓴다. [당구 시범](after/lesson/lesson.png)은 Space로 건너뛴다. 재방문 때 모드 선택에서 진입한 경기 시작 화면에서 이전 화면으로 돌아가는 키는 Backspace다. 메인 메뉴로 나갈 때 중단한 제조음은 종료한다. 설정을 열어도 배경음과 설정 버튼 소리는 들린다.

## 검증 기록

기존 Windows 검증 플레이어의 독립 복사본에 각 버전의 게임 스크립트와 촬영 코드를 컴파일해 넣었다. 두 영상 모두 1280×720, 24fps이며 같은 가상 키보드 입력을 사용했다. 60프레임에 StoryIntro를 다시 열어 입장 건너뛰기의 영향을 분리했다. 변경 후에는 Unity AudioRenderer로 소리도 녹음했다.

- [변경 전 입력](before/trace.csv)과 [변경 후 입력](after/trace.csv)을 비교했다. 193~221프레임은 설정창을 연 29프레임 동안 같은 화면을 유지했다. 녹음에서 원본 맥주 효과음의 앞뒤 파형을 대조하니 재생이 약 29.2프레임 늦춰졌다.
- [시범 입력](after/lesson/trace.csv)의 motion 열은 영상 프레임 번호다. 72프레임에 ESC를 눌러 영상이 65번에서 멎었다. 설정 중 Space를 무시했고, 105프레임에 계속하기를 눌러 112프레임부터 영상 66번으로 이어졌다. 142프레임에 Space로 시범을 건너뛰고 160프레임에 [경기 시작 화면의 설정](after/lesson/opening.png)을 열었다.
- [PlayMode 테스트](PlayMode.xml) 22개가 통과했다. 방문 기록에 의존하는 검사에 맞춰 검증 복사본만 저장 기록 모드로 실행했다. 원본의 첫 플레이 강제 설정은 유지했다.
