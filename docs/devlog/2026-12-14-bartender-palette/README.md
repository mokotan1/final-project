# 바텐더의 피부와 금발 색 정리

[보정 전 영상](before/preview.mp4) · [보정 후 영상](after/preview.mp4) · [아트 바이블](../../design/cushion-challenge-art-bible.md)

[카운터](../../../UnityPort/Assets/Scripts/UI/CounterBartenderRig.cs)와 [대화·경기](../../../UnityPort/Assets/Scripts/UI/BartenderRig.cs) 두 리그에만 [공통 팔레트](../../../UnityPort/Assets/Resources/GameArt/BartenderPalette.shader)를 적용했다. 원본 PNG와 리그 좌표는 유지했다. 넓은 면의 근접색을 같은 색으로 묶어 도트가 움직일 때 색이 자잘하게 바뀌는 현상을 줄였다. 이웃 픽셀을 섞지 않아 눈·입과 외곽 위치가 유지된다.

| 동일 장면 | 전 | 후 |
| --- | --- | --- |
| 대기 | [전](before/view01.png) | [후](after/view01.png) |
| 손을 들어 설명 | [전](before/view10.png) | [후](after/view10.png) |
| 인사 | [전](before/view32.png) | [후](after/view32.png) |
| 경청 | [전](before/view47.png) | [후](after/view47.png) |
| 대결 제안 | [전](before/view55.png) | [후](after/view55.png) |

Unity 에디터 검증 복사본에서 모드 선택, 스토리 설명, 첫 세 줄을 같은 프레임에 지정했다. 카메라로 1280×720, 12fps, 64프레임을 렌더링했다. 창을 직접 녹화한 영상과 글꼴 선명도가 조금 다를 수 있다.

10번 화면의 볼 (270,244)부터 17×20px 범위에서 서로 다른 색은 89개에서 1개로, 앞머리 (282,145)부터 28×40px 범위는 359개에서 3개로 줄었다. 인사 화면의 볼 (867,196)부터 18×19px 범위는 81개에서 2개로 줄었다. 표본 영역의 색 수이며 전체 캐릭터에 적용되는 색 수는 아니다.
