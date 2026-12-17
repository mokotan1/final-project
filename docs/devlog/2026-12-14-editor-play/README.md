# Unity 에디터에서 타이틀로 시작

[전](before/preview.mp4) · [후](after/preview.mp4) · [첫 화면 전](before/view04.png) · [후](after/view04.png) · [전환 기록 전](before/route.txt) · [후](after/route.txt)

스토리 대화 씬을 열어 두고 Play를 실행했다. 이전에는 그 씬부터 시작했다. 변경 후에는 Boot를 거쳐 야경 타이틀에서 입력을 기다린다. 정지하면 두 경우 모두 원래 편집하던 StoryIntro 씬으로 돌아왔다. [시작 설정](../../../UnityPort/Assets/Editor/EditorGameStart.cs)은 에디터의 시작 씬만 지정한다. 현재 씬을 직접 테스트하려면 정지 상태에서 CushionChallenge → Play From Title을 해제한다.

Unity 6000.3.10f1의 별도 검증 복사본에서 Play 모드로 실행했다. 배치 환경에서는 자동 설정을 생략하므로 테스트 코드에서 같은 설정 메서드로 해제와 재지정을 확인했다. 실제 메뉴 체크를 클릭하거나 재시작 후 선택값 복원을 측정한 영상은 아니다. 변경 후 12번째 프레임에 모드 선택 화면을 테스트 메서드로 열었다. 두 영상 모두 1280×720, 12fps, 24프레임이다.
