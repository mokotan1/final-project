# 기존 도입 기록이 있는 손님의 첫 입장

[전 영상](before/entry.mp4) · [후 영상](after/entry.mp4) · [전 화면](before/arrival.png) · [후 화면](after/arrival.png)

야경에서 시작을 누르고 자리에 앉자마자 모드 선택으로 넘어가는 현상을 재현했다. 도입 기록은 1이고 첫 경기 완료 기록은 없었다. 이전 버전은 옛 튜토리얼과 새 바텐더 대화에 같은 값 1을 저장했다. 따라서 어느 쪽을 본 기록인지 구분할 수 없다.

[저장 코드](../../../UnityPort/Assets/Scripts/Core/PortSaveStore.cs)에서 도입 버전을 비교한다. 예전 기록만 있는 손님에게는 새 대화를 한 번 보여준다. 이미 새 대화를 본 경우에도 예전 형식으로 저장했고 첫 경기를 끝내지 않았다면 한 번 더 나온다. 대결 그림에서 경기를 시작하면 2를 저장한다. 첫 경기를 마친 손님은 버전에 관계없이 모드 선택이 그대로 열린다. 기존 점수와 설정을 초기화하지 않는다.

## 전후 비교

Unity 6000.3.10f1 Windows 검증용 플레이어에서 별도 저장 공간을 사용했다. 도입 기록 1과 첫 경기 완료 0을 설정하고 24프레임과 170프레임에 같은 위치를 클릭했다. 이전 입장 연출 검증과 같이 카메라와 AudioRenderer로 1280×720, 24fps, 8초씩 기록했다.

| 항목 | [이전 기록](before/route.csv) | [수정 후 기록](after/route.csv) |
| --- | --- | --- |
| 전체 192프레임 중 모드 선택 노출 | 43 | 0 |
| 160프레임 | 무한 선택 | 바텐더 첫 인사 |
| 185프레임 | 스토리 선택 | 손님 두 번째 대사 |

촬영은 두 번째 대사까지다. 대화 완료, 실제 스토리 50합 진입, 다음 방문의 모드 선택은 [PlayMode 테스트](../../../UnityPort/Assets/Tests/PlayMode/BarEntryTests.cs)에서 확인한다. 전후 촬영 플레이어 모두 종료 시 기존 ComputeBuffer 정리 경고가 있었다.

[PlayMode](PlayMode.xml) 38건과 [EditMode](EditMode.xml) 159건 통과, 기존 제외 각 1건. 일반 Windows x64 빌드를 BarEntry에 반영했다. Spark Reload 1.0.0은 유지했다. Unity CLI 실행은 unity-cli.md와 build-run-test.md를 참고했다.
