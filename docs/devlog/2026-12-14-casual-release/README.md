# 도트 바텐더의 상반신 리그와 대사창

2026-12-14 · 쿠션 챌린지 Unity판 · Windows x64 · 1280×720

[수정 전 11초](before/dialogue.mp4) · [수정 후 11초](after/dialogue.mp4) · [도입부](after/intro.png) · [눈 깜빡임](after/blink.png) · [경기 중 반응](after/surprise.png)

## 변경

- 원본 도트 시트 6칸을 유지했다. [BartenderRig](../../../UnityPort/Assets/Scripts/UI/BartenderRig.cs)는 Unity uGUI에서 허리 기준 몸통, 목, 묶은 머리와 양 팔꿈치의 회전을 계층적으로 합성한다. 정점별로 가중치를 달리해 목과 옷의 경계를 연결했다. 갱신 속도는 초당 12단계다. 별도 Spine 파일이나 전신 보행 동작은 없다.
- 말하는 동안 입 부분만 표정에 맞춰 교체한다. 공백과 구두점에서 쉬고 손님 대사에는 입을 다문다. 음성 파일과 동기화하지 않는다. 다른 시트의 감은 눈을 겹친 첫 시안에서 피부색의 직사각형 경계가 보여, 최종본에서는 같은 얼굴의 피부와 속눈썹 색을 이용해 눈꺼풀을 그렸다.
- [도입부](../../../UnityPort/Assets/Scripts/UI/StoryIntroUiBuilder.cs)는 큰 상반신과 하단 대사창, [경기 화면](../../../UnityPort/Assets/Scripts/UI/GameMakerGameplayHud.cs)은 얼굴과 어깨를 담은 상단 대사창을 쓴다. [테두리](../../../UnityPort/Assets/Scripts/UI/TavernDialogueFrame.cs)는 당구대의 황동 장식과 짙은 청록색을 따랐다. 기존 클릭과 Enter 입력, 스킵과 턴 판정을 유지했다. 브레이크 안내의 ‘치습니다’를 ‘칩니다’로 고쳤다.
- 이번 범위는 도입부와 경기 중 활성 대사다. 모드 선택 캐릭터와 경기 종료 요약은 기존 형태를 유지했다. 외부 게시와 배포 패키지 제작은 보류했다.

## 비교 방법

게임 동작이나 그림을 변경하기 전에 [촬영 전용 빌드](../../../UnityPort/Assets/Editor/BartenderPreviewBuild.cs)와 [재현 코드](../../../UnityPort/Assets/Scripts/UI/BartenderPreviewCapture.cs)로 먼저 기록했다. 전후 모두 Unity 6000.3.10f1 독립 실행 파일에서 24fps로 264장을 수집해 무음 MP4로 인코딩했다. 같은 순서의 도입부 대사 전환 메서드를 호출했고, 경기에서는 방 업데이트를 멈추고 브레이크·고득점·실패 대사를 지정했다. 일반 경기 완주 영상이나 실제 마우스 입력 녹화가 아니다. 비교 대상은 대사 영역이며 큐 방향은 마우스 위치에 따라 다를 수 있다.

| 장면 | 전 | 후 | 구간 내 서로 다른 초상화 화면 수 (전 → 후) |
| --- | --- | --- | --- |
| 인사 | [전](before/intro.png) | [후](after/intro.png) | 1 → 31 |
| 손님 대사 | [전](before/listen.png) | [후](after/listen.png) | 1 → 15 |
| 두 줄 설명 | [전](before/intro-long.png) | [후](after/intro-long.png) | 1 → 28 |
| 브레이크 | [전](before/break.png) | [후](after/break.png) | 1 → 24 |
| 고득점 | [전](before/surprise.png) | [후](after/surprise.png) | 1 → 18 |
| 실수 | [전](before/miss.png) | [후](after/miss.png) | 1 → 18 |

원본 PNG에서 도입부 (745,25)–(1110,440), 경기 (120,96)–(275,212) 픽셀의 해시를 구간별로 비교했다. 장면 경계는 0, 60, 88, 144, 192, 228, 264 프레임이다. [눈 감은 시점의 전 화면](before/blink.png)과 [후 화면](after/blink.png)도 확인했다. 빌드 재현은 프로젝트 루트에서 아래 명령을 사용한다. 촬영 전용 옵션을 생략하면 일반 시작 경로를 따른다.

```powershell
unity build UnityPort --target StandaloneWindows64 --execute-method CushionChallenge.Editor.BartenderPreviewBuild.Build
& .\UnityPort\Builds\BartenderPreview\CushionChallenge.exe -force-d3d11 -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -bartenderPreview D:/final_project/UnityPort/Logs/BartenderReplay
```

## 검증

- [PlayMode](PlayMode.xml) 25개 통과, 1개 건너뜀. 말하기와 눈 깜빡임, 손님 차례, 두 줄 대사, 창 숨김과 재사용, 기존 큐·상점 입력 잠금을 검사했다. 건너뛴 항목은 기존 카메라 좌표 변환 테스트다.
- [EditMode](EditMode.xml) 153개 통과, 1개 건너뜀. 수동 물리 기준값 내보내기 테스트가 제외됐다.
- Windows 빌드 성공. [전 로그](before/player.log)와 [후 로그](after/player.log)에 기존 메뉴 예열의 OnGUI 호출 및 종료 시 ComputeBuffer 정리 경고가 공통으로 남았다. 독립 검토에서 지적된 에디터 생성본의 텍스처 참조와 프리팹 중복 생성을 보완했다. 기존 사용자 프리팹을 다시 생성하거나 덮어쓰지 않았다.

Unity 작업 참고 자료는 using-unity의 unity-cli.md, build-run-test.md, craft-game-floors.md, game-shell.md, visual-scorecard.md와 [uGUI MaskableGraphic](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.UI.MaskableGraphic.html), [VertexHelper](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.UI.VertexHelper.html), [TMP 안내](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/TextMeshPro/index.html)다. 기존 Galmuri uGUI Text와 프로젝트의 Unity 버전을 유지했다.
