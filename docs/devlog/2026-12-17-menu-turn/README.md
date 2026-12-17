# 메뉴판을 건네고 뒤집는 동작

[게임 영상과 효과음](after/game.mp4) · [전후 비교 영상](comparison.mp4) · [메뉴판 3면도](../../../assets/art/drink-preparation/turnarounds/menu.png)

![게임에서 촬영한 표지와 책등, 주문 면](sequence.png)

기존 당구공 문양과 가죽 표지를 유지하고, 반대쪽을 주문 면으로 쓰는 양면 메뉴판으로 그렸다. [3면도 제작 기록](../../../assets/art/drink-preparation/turnarounds/menu-source.json)을 남기고 [픽셀 원화 생성 코드](../../../tools/cutscene_samples/order_card.cjs)에 황동 띠 네 개와 중앙 마름모가 있는 책등을 추가했다. 표지 왼쪽에 보이는 제본은 뒤집으면 주문 면 오른쪽에 온다. 글자와 아이콘은 기존 위치를 유지한다.

[회전 연출](../../../UnityPort/Assets/Scripts/UI/StoryIntroView.cs)에서 메뉴판을 가로폭 그대로 세운다. 회전 중 앞뒤 면이 좁아질수록 책등이 넓어진다. [손목](../../../UnityPort/Assets/Scripts/UI/CounterBartenderRig.cs)이 가장자리에 머무는 동안 [손끝](../../../UnityPort/Assets/Scripts/UI/CounterPoseGraphic.cs)이 표지를 감쌌다가 새끼손가락부터 풀린다.

| 장면 | 수정 전 | 수정 후 |
| --- | --- | --- |
| 메뉴판을 내미는 순간 | [45프레임](before/hold.png) | [45프레임](after/hold.png) |
| 측면 | [59프레임](before/profile.png) | [59프레임](after/profile.png) |
| 주문 화면 | [89프레임](before/order.png) | [89프레임](after/order.png) |
| 회전 과정 | [연속 화면](before/motion.jpg) | [연속 화면](after/motion.jpg) |
| 전체 장면 | [영상](before/offer.mp4) | [영상](after/offer.mp4) |

## 기록과 검증

Windows 검증 플레이어에서 같은 첫 방문 장면을 1280×720, 초당 48프레임으로 112장씩 녹화했다. [수정 전](before/trace.csv)과 [수정 후](after/trace.csv) 모두 13프레임에 메뉴 효과음을 한 번 호출했고 74프레임에 다섯 주문 선택지와 첫 대사가 활성화됐다. 기록의 width는 해당 면의 가로 배율이며 별도 책등의 폭은 포함하지 않는다.

48fps 녹화에서는 오디오 샘플이 저장되지 않았다. 전후 비교 영상은 왼쪽에 수정 전, 오른쪽에 수정 후를 배치하고 원래 속도와 절반 속도로 한 번씩 무음 재생한다. [효과음이 있는 영상](after/game.mp4)은 같은 장면을 24fps로 다시 녹화했다.

[Unity PlayMode 테스트 18개](PlayMode.xml)와 Windows 빌드가 통과했다. 손을 놓는 시점과 측면의 두께, 주문 시 책등 숨김 및 메뉴 크기 복원을 검사했다. 재방문 검사 때만 검증 복사본에서 저장된 방문 기록을 따르게 했고 빌드에는 원래 첫 방문 설정을 사용했다.
