# 바텐더가 알려 주는 첫 판

**첫 방문에는 [B · 당구대 시범](after/lesson.mp4)을 추천한다.** 같은 자리에 공을 놓고 바로 치면 100점, 위아래 쿠션을 거치면 400점이다. 이어서 흰 공을 건드리는 순간까지 보면 어떤 공을 피해야 하는지 알 수 있다. 마지막에 기존 브레이크 일러스트로 넘어간다.

| 견본 영상 | 정지 화면 | 장면과 대사 |
| --- | --- | --- |
| [A · 카운터의 내기](after/counter.mp4) · 20초 | [칠판 장면](after/counter.png) | “저랑 한 판 어때요?” 바텐더의 손이 향하는 칠판에서 술값, 큐를 당기는 방향, 득점과 파울, 한 합의 순서를 보여 준다. |
| [B · 당구대 시범](after/lesson.mp4) · 20초 | [두 쿠션 장면](after/lesson.png) | “저기 노란 공 보이죠?” 4초부터 마우스가 큐를 당긴다. 8초부터 두 쿠션, 12초부터 파울을 시범 보인다. |
| [C · 술값 계산서](after/tab.mp4) · 24초 | [아이템 장면](after/tab.png) | “그럼 이건 어떻게 쳐요?” 손님이 묻는 동안 바텐더는 입을 다문다. 16초부터 예시 점수 800점에서 400점을 써서 길을 열고, 다음 차례에 흰 공이 돌아온다. |

세 편은 각각 독립된 후보이다. 총 64초를 연달아 첫 방문에 넣으면 같은 설명이 반복된다. 첫 대화에서 내기를 받아들인 뒤 B를 한 번 보여 주고, C의 12~20초는 상점에서 처음 길이 막혔을 때 쓰는 편이 좋다. 이 배치와 게임 내 재생은 제안 단계다.

![쿠션 두 번으로 400점을 얻는 시범](after/lesson.png)

## Unity 대사 수정과 전후 비교

[Unity 대사표](../../../UnityPort/Assets/StreamingAssets/story_dialogue.csv)의 100줄을 다시 썼다. 공백과 문장부호를 포함한 대사 길이가 3,365자에서 2,241자로 줄었다. 별도 코드에 있는 모드 선택, 첫 인사, 브레이크, 샷 반응, 아이템, 경기 결과도 함께 고쳤다. 바텐더는 손님에게 존댓말을 쓰고, 혼잣말은 짧게 끊는다. “점수 차가 1,600점 이내네요”처럼 내부 기준을 읽지 않고 “이거 끝까지 가 봐야겠는데요?”라고 반응한다. 흰 공에 닿아 파울이 났을 때 빨간 공을 지목하던 문구도 고쳤다.

첫 방문에는 기존 여섯 줄과 대결 그림이 그대로 이어진다. 대사표의 RULE-01~03이 자동 재생되지 않으므로 이 장면에서는 50합을 “50번씩 쳐서 점수가 높으면 이겨요”라고 풀었다. 미연결 캠페인 대사는 해당 스테이지 전용 조건을 유지했다. 기존 GameMaker판, 점수 계산, 입력 방식은 변경하지 않았다. 샷 반응의 표시 시간은 기존 로직이 문장 길이에 따라 계산한다.

| 장면 | 변경 전 | 변경 후 |
| --- | --- | --- |
| 첫 방문과 경기 반응 11초 | [영상](before/unity-game.mp4) | [영상](after/unity-game.mp4) |
| 모드 선택과 승부 결과 21초 | [영상](before/unity-tour.mp4) | [영상](after/unity-tour.mp4) |
| 클래식 설명 | [화면](before/classic.png) | [화면](after/classic.png) |
| 첫 스토리 안내 | [화면](before/mode.png) | [화면](after/mode.png) |
| 다섯 번째 대사 | [화면](before/rules.png) | [화면](after/rules.png) |
| 손님 고득점 | [화면](before/high.png) | [화면](after/high.png) |
| 바텐더 실수 | [화면](before/miss.png) | [화면](after/miss.png) |
| 무승부 | [화면](before/draw.png) | [화면](after/draw.png) |

Unity 6000.3.10f1 Windows 검증 복사본에서 기존 촬영 드라이버 두 가지를 실행했다. 창을 숨긴 상태에서 ScreenCapture가 검은 화면만 기록해 복사본에서만 화면 캔버스를 카메라에 연결해 1280×720 RenderTexture로 저장했다. 24fps 무음이며 실제 창 녹화와 글꼴 선명도가 다를 수 있다. 11초 영상은 대사 전환 메서드를 호출했다. 21초 영상은 가상 마우스로 무한, 클래식, 스토리를 선택하고 첫 세 줄까지 진행한다. 두 영상 모두 경기 반응은 업데이트를 멈추고 상황을 지정했다. 21초 영상은 다섯 번째 줄의 마지막 수정 전에 촬영했으며 해당 줄은 11초 영상에서 확인할 수 있다. [이전 입력 기록](before/route.csv)과 [이후 기록](after/route.csv) 504프레임의 씬, 타이틀, 모드, 선택 상태가 전부 일치했다.

[EditMode](verification/EditMode.xml) 159개와 [PlayMode](verification/PlayMode.xml) 34개 통과. 수동 기준값 내보내기와 기존 카메라 좌표 테스트가 각 1개 제외됐다. Windows 촬영 빌드가 성공했다. 기존 종료 시 ComputeBuffer 정리 경고는 전후 공통이다. CSV에서 접전 대사의 천 단위 쉼표로 열이 밀리던 문제를 바로잡고, JSON과 CSV의 100행 전체 필드가 일치하는지 확인했다. Unity 작업 시 참고한 로컬 지침은 unity-hot-reload, using-unity의 unity-cli.md 및 build-run-test.md다. Spark Reload 1.0.0이 이미 설치되어 있어 유지했다.

## 어떤 장면을 참고했나

[쿠션 챌린지 게임 문서 2장](https://docs.google.com/document/d/1or4XoKhdHaX6uKTvRaBYjFs6b1kRXCOxfeeDsAS-Ylk/edit)은 카운터의 구도에 Coffee Talk, 공의 진행에 실제 3쿠션, 아이템에 애니팡을 꼽는다. 아래의 외부 장면은 연출을 설계할 때 참고했다. 실제 영상의 원화, 배경, 글꼴, 효과음은 프로젝트 자료다.

- **A** · Coffee Talk 첫날, 프레야와 잠깐 이야기를 나누다 에스프레소 주문으로 넘어간다. [첫 주문을 다룬 공략](https://www.trueachievements.com/game/Coffee-Talk/walkthrough)과 [플레이 영상의 첫 주문 구간 06:13](https://www.youtube.com/watch?v=zqcQwmnmE_I&t=373s)을 참고했다. 손님과 마주한 거리에서 대화를 시작하고, 첫 행동을 보여 줄 때만 시선을 옆으로 옮긴다. 이 게임에서는 바텐더의 손짓을 따라 칠판 쪽으로 이동한다.
- **B** · [3쿠션 레슨 모음](https://www.3cushionbilliards.com/how-to-play/instruction-videos)은 배치도와 해당 경로의 시범을 함께 소개한다. [옆돌리기 레슨](https://www.youtube.com/watch?v=5CWZCyOqh14)처럼 한 샷에 집중하되, 본 게임에서는 쿠션 없이도 득점한다. [자체 오프닝 기획서](https://docs.google.com/document/d/1kQ-dBF25isGoY3wFJHv3GuHdeBKqs3s_zqzAAP8xhp4/edit)의 카운터에서 당구대로 시선을 옮기는 흐름을 살렸다. 전신 보행과 브레이크 플레이는 이번 시범에 포함하지 않았다.
- **C** · [애니팡4의 특수 블록 튜토리얼 소개](https://www.newspim.com/news/view/20200706000845)와 [개발사의 아이템 설명](https://corp.wemadeplay.com/press/2022/9/28/-4-)을 참고했다. 손님이 직접 막힌 상황을 지적하면 아이템 한 개가 바꾸는 결과만 보여 준다. 계산서의 800점은 구매 전 보유 점수 예시다.

## 제작 파일

- [Spine 4.3 JSON](spine/Bartender.json), [아틀라스](spine/Bartender.atlas), [텍스처](spine/Bartender.png), [편집용 개별 이미지](spine/images/), [대사 순서](dialogue.json). counter, lesson, tab 세 클립에 4초 간격으로 line 이벤트가 있다. 이벤트의 int는 1부터 시작하는 순서, string은 대사다. 대사 목록의 앞 물음표는 손님을 구분하는 표지로 실제 화면에는 나오지 않는다.
- [Spine 가져오기 안내](https://esotericsoftware.com/spine-import)에 따라 4.3 편집기의 Import Data에서 JSON을 선택하고 images 폴더를 연결한다. [버전 규칙](https://esotericsoftware.com/spine-versioning)에 맞춰 4.3 계열을 대상으로 만들었다. 전용 .spine 프로젝트 저장과 Unity용 Spine 런타임 연동은 검증하지 않았다.
- 원본은 [카운터 시트](../../../UnityPort/Assets/Resources/GameArt/Opening/spr_assistant_desk_talk.png)다. 몸통·고개·묶음 머리·양팔의 가중치 메시와 표정 슬롯이 바텐더를 움직인다. A와 B는 손끝이 설명 쪽으로 향하도록 좌우를 뒤집었다. 당구대, 계산서, 자막, 효과음은 영상 합성으로 추가했다. 시범 경로는 설명용으로 계산했으며 Unity 경기 리플레이와 구분된다. 음성 녹음은 없다.
- 1280×720, 24fps. 캐릭터는 기존 게임처럼 초당 12번 갱신한다. 공식 spine-core 4.3.14에서 4.3.27 데이터를 읽었다. 60Hz 검사에서 메시 뒤집힘이 없고, 시작과 끝의 본 위치는 같다. [A 검사](verification/counter.json), [B 검사](verification/lesson.json), [C 검사](verification/tab.json)에는 원본 검사 결과도 남겼다. 공통 검사 중 닫힌 투명 영역 항목은 세 편 모두 기준 12px²를 넘어 실패했다. 원래 옆머리와 어깨 사이에 있는 틈을 텍스처 좌표로 구분해 원본 크기로 다시 측정했을 때 그 외 영역은 최대 2px²였다. C의 손님 대사 48프레임은 모두 닫힌 입이다.

### 견본 다시 만들기

저장소 루트에서 Python 3.10, Pillow, NumPy, OpenCV, FFmpeg, Node와 로컬 spine-rig-from-parts 및 연관 스킬을 사용했다. 첫 명령이 스켈레톤과 대사를 만들고 두 번째가 투명 프레임을 준비한다. 완성된 MP4를 보려면 별도 도구를 설치할 필요가 없다.

```powershell
python -B tools/cutscene_samples/bartender.py
python -B tools/cutscene_samples/verify.py
python -B tools/cutscene_samples/film.py
```
