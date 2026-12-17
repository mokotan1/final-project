# 바텐더의 카운터 동작과 대화 자세

2026-12-14 · 쿠션 챌린지 Unity판 · Windows x64 · 1280×720, 24fps

[수정 전 21초](before/poses.mp4) · [수정 후 21초](after/poses.mp4) · [수정 전 기록](before/route.csv) · [수정 후 자세와 입 모양 기록](after/route.csv)

두 영상 모두 [타이틀 먼저 표시](../2026-12-14-menu-first/README.md)를 적용한 상태에서 시작한다. 이전에는 술집에서 스토리를 고르면 대사 뒤에 다시 야경이 나타났다. 이제 카운터 옆 술병과 전등을 확대해 같은 실내에서 첫 인사를 나눈다.

## 포즈별 움직임

[카운터 리그](../../../UnityPort/Assets/Scripts/UI/CounterBartenderRig.cs)는 각 그림에 맞춰 목, 머리끈, 팔꿈치, 손목 위치를 지정한다. 한 손을 들 때도 반대 팔과 팔꿈치는 카운터에 붙어 있다. 기존에는 서로 다른 그림에서 가져온 입 조각이 턱선에 겹쳤다. 이제 같은 도트 시트 안에서 입 위치를 맞춰 얼굴과 함께 움직인다. 소매와 손가락을 따라 그림을 잘라 원본의 파란 탁자가 카운터를 가리지 않도록 했다.

[대화 리그](../../../UnityPort/Assets/Scripts/UI/BartenderRig.cs)는 표정별로 목과 허리 기울기, 양팔과 손목, 시선, 머리카락의 움직임과 타이밍을 다르게 설정한다. 손님이 이기면 바텐더가 아쉬워하고 지면 기뻐한다. 무승부에는 미소를 짓는다. 두 리그는 Unity uGUI에서 원본 도트 시트를 초당 12단계로 움직인다. 입은 대사 글자와 공백을 따라 움직인다. 별도 음성 트랙이나 Spine 편집 파일은 없다.

| 번호 | 카운터 전후 | 대화·경기 전후 |
| --- | --- | --- |
| 0 | 대기 [전](before/idle.png) · [후](after/idle.png) | 경청 [전](before/listen.png) · [후](after/listen.png) |
| 1 | 눈 깜빡임 [전](before/blink.png) · [후](after/blink.png) | 인사 [전](before/speaking.png) · [후](after/speaking.png) |
| 2 | 설명 [전](before/classic.png) · [후](after/classic.png) | 기쁨 [전](before/happy.png) · [후](after/happy.png) |
| 3 | 손을 들어 권하기 [전](before/gesture.png) · [후](after/gesture.png) | 아쉬움 [전](before/miss.png) · [후](after/miss.png) |
| 4 | 손을 낮춰 설명하기 [전](before/endless.png) · [후](after/endless.png) | 놀람 [전](before/surprise.png) · [후](after/surprise.png) |
| 5 | 팔을 다시 얹기 [전](before/settle.png) · [후](after/settle.png) | 칭찬 [전](before/praise.png) · [후](after/praise.png) |

## 확인 방법

[미리보기 전용 촬영](../../../UnityPort/Assets/Scripts/UI/FirstLaunchCapture.cs)에서 전후 동일하게 504장을 기록했다. 가상 마우스로 시작, 무한, 클래식, 스토리, START 순으로 누르고 세 번째 대사까지 진행했다. 312프레임부터는 경기 화면을 별도로 불러와 진행을 멈추고 같은 대사와 무승부 상태를 지정했다. [결과 전](before/result.png)과 [결과 후](after/result.png)를 비교할 수 있다. 승패별 표정 연결과 실제 인트로 완료 후 경기 진입은 [PlayMode 테스트](../2026-12-14-menu-first/PlayMode.xml)에서 확인했다.

수정 후 기록의 counterPose와 dialoguePose에 각각 0부터 5까지 모두 나타난다. 기존 로그의 MenuPreload 11단계 GUI 호출 경고와 종료 시 ComputeBuffer 정리 경고는 전후 동일하게 남아 있다.
