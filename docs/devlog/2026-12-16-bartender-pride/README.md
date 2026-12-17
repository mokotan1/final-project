# 네 번이요

[게임에서 첫 대화 보기](after/conversation.mp4) · [Spine 대화와 당구대 시범 이어 보기](after/full-lesson.mp4) · [이전 견본과 레퍼런스 조사](../2026-12-16-bartender-cutscenes/README.md)

처음 온 손님은 바텐더가 맞힌 공을 계속 다시 치는 걸 봤다. 바텐더에게는 공이 멈추는 자리까지가 한 샷이다. 이 차이를 두 사람이 알아차리면서 첫 내기가 시작된다.

> **손님**　아까 그 공, 맞혔는데 왜 자꾸 다시 치셨어요?
>
> **바텐더**　맞긴 했죠. 근데 공이 요만큼 더 굴러갔어요.
>
> **손님**　그거 때문에 같은 걸 세 번이나 치신 거예요?
>
> **바텐더**　…네 번이요. 마지막엔 딱 거기 세웠죠.
>
> **손님**　그럼 한 번만 더요. 이번엔 저랑 어때요?

![일곱 번째 대사](after/fourth-shot.png)

## 첫 방문과 경기

첫 방문에만 기존 대화창으로 14줄을 진행한다. 클릭, Space, Enter로 넘긴다. 1~8번째 줄은 두 사람이 말을 트는 장면이다. 9~11번째 줄에서 술값을 걸고 12번째 줄에서 손님이 치는 법을 묻는다. 13번째 줄에서 빨간 공과 노란 공, 한 합의 뜻과 50합 승부를 설명한다. 14번째 줄에서 큐를 빌리고 기존 대결 그림을 거쳐 경기에 들어간다.

바텐더는 요만큼 더 굴렀다는 대목에서 어깨를 내리고, 네 번째에 성공했다는 대목에서 웃는다. 손님이 말할 때는 입을 다문다. 모드 선택에서는 큐를 빌려준다고 먼저 말한다. [대사표](../../../UnityPort/Assets/StreamingAssets/story_dialogue.csv)의 기존 ID를 유지하고 첫 방문에 8줄을 추가했다. 기존 100줄 중 38줄도 다듬었다. 후속 스테이지 전용 대사는 기존 연결 상태를 유지한다. 경기 규칙과 할인액은 그대로다.

| 상황 | 바텐더 |
| --- | --- |
| 손님이 크게 득점 | 그 길을 보셨네요. 저도 거길 봤는데. |
| 본인이 크게 득점 | 어때요? 딱 제가 본 대로죠. |
| 본인이 놓친 공 | 내가 이걸 놓치네. |
| 무승부 | 술값은 반만 받죠. 승부는 다시 보고요. |
| 손님 승리 | 제가 졌어요. 술값은 제가 낼게요. …한 판 더 하실래요? |

## Spine 연출 후보

세 편 모두 같은 [첫 만남](after/meeting.mp4)에서 시작한다. 이어 보기 영상에서는 첫 만남을 한 줄에 3초로 편집했다. 24초부터 아래 연출로 갈라진다. B안은 손님이 물었던 당구 실력을 바로 볼 수 있어 첫 방문에 추천한다.

| 이어 보기 | 대화 다음 부분만 보기 | 연출 |
| --- | --- | --- |
| [A · 카운터 44초](after/full-counter.mp4) | [20초](after/counter.mp4) | 칠판을 가리키며 내기와 큐 조작을 설명한다. |
| [B · 당구대 44초](after/full-lesson.mp4) | [20초](after/lesson.mp4) | 같은 배치에서 직격 100점, 두 쿠션 400점, 파울 0점을 직접 보여 준다. |
| [C · 계산서 48초](after/full-tab.mp4) | [24초](after/tab.mp4) | 길이 막혔을 때 손님이 다시 질문한다. 흰 공을 한 차례 치우는 비용을 계산서에 보여 준다. |

[Spine 4.3 데이터](spine/Bartender.json)와 [대사](dialogue.json)는 meeting 다음에 counter, lesson, tab 중 하나를 고르는 구성이다. 원본 트랙은 4초 간격의 line 이벤트를 쓴다. 대사 데이터 맨 앞의 물음표는 손님을 뜻하며 화면에 표시되지 않는다. [제작 스크립트](../../../tools/cutscene_samples/bartender.py)가 게임 대사표에서 첫 8줄을 읽는다. 영상에는 프로젝트 효과음을 사용했다. 성우 녹음은 없다. 실제 게임은 기존 Unity 리그를 쓰며 Spine 견본은 별도 비교 영상이다.

## 비교 기록

| 장면 | 수정 전 | 수정 후 |
| --- | --- | --- |
| 첫 대화 전체와 대결 그림 | [6줄, 19.5초](before/conversation.mp4) | [14줄, 43.5초](after/conversation.mp4) |
| 세 번째 대사 | [내기 제안](before/third.png) | [질문 받기](after/third.png) |
| 규칙을 설명하는 시점 | [5번째](before/intro-rules.png) | [13번째](after/intro-rules.png) |
| 경기 중 반응 | [고득점](before/high.png) · [실수](before/miss.png) | [고득점](after/high.png) · [실수](after/miss.png) |
| 메뉴와 경기 결과 | [메뉴](before/mode.png) · [무승부](before/draw.png) | [메뉴](after/mode.png) · [무승부](after/draw.png) |
| 대사 표시 점검 | [경기](before/unity-game.mp4) · [진입](before/unity-tour.mp4) | [경기](after/unity-game.mp4) · [진입](after/unity-tour.mp4) |
| 기존 세 안 | [칠판](before/counter.mp4) · [시범](before/lesson.mp4) · [계산서](before/tab.mp4) | [칠판](after/counter.mp4) · [시범](after/lesson.mp4) · [계산서](after/tab.mp4) |

첫 대화 전체는 변경 전후 모두 검증용 Unity 복사본에서 1280×720, 24fps로 별도 촬영했다. 대사마다 72프레임 후 다음 줄로 넘기고 대결 그림에서 36프레임을 유지했다. 실제 게임은 입력을 기다린다. 그 밖의 변경 전 자료는 같은 세션에서 직전에 촬영한 이전 견본의 after 폴더에서 가져왔다. 메뉴 진입 영상에는 별도로 작업 중인 바 입장 연출도 들어 있어 변경 후 시간이 5.5초 늘었다. 경기와 진입 점검 영상 후반부는 표정과 대사를 비교할 수 있도록 촬영용으로 지정한 상황이다.

## 확인 결과

- [영상 확인 기록](verification/videos.json)에 비교 영상 16편의 해상도, 시간, 디코딩한 프레임 수를 남겼다. 대화창 높이, 화자, 진행 숫자, 표정, 대결 그림과 실제 경기로의 전환은 [테스트](../../../UnityPort/Assets/Tests/PlayMode/StoryIntroParityTests.cs)에서 확인한다.
- JSON과 CSV 108행이 일치하고 ID 중복이 없다. Spine 4개 트랙 24개 대사 이벤트가 자막과 일치한다. 손님 대사 240개 표본 프레임에서 바텐더 입이 닫혀 있다.
- [첫 만남](verification/meeting.json), [칠판](verification/counter.json), [시범](verification/lesson.json), [계산서](verification/tab.json) 모두 원화의 머리카락 사이 투명 영역이 기본 검사 기준인 12픽셀을 넘어 경고가 남았다. 원화 좌표와 대조한 결과 다른 틈은 최대 2픽셀이다. 초당 60회 검사에서 뒤집힌 삼각형은 없었다.
- Unity 검증 복사본에서 [PlayMode](verification/PlayMode.xml) 36개와 [EditMode](verification/EditMode.xml) 159개가 통과했다. 배치 모드에서 입력이 불안정한 테스트와 수동 비교 자료를 내보내는 테스트는 각각 한 건씩 건너뛰었다. 출입문 구성 요소가 이전 상태였던 검증본에서 입장 테스트 2건이 실패해, 프로젝트에 이미 반영된 출입문 수정을 동기화하고 재검사했다.
