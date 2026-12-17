# 바텐더의 메뉴 건네기와 가슴 두드리기

[Spine 편집 자료 받기](Bartender-Spine43.zip) · [메뉴 건네기 영상](menu-offer.mp4) · [가슴 두드리기 영상](chest-tap.mp4)

Spine 4.3에서 [Bartender.json](Bartender.json)을 불러오고 이미지 경로를 같은 폴더의 `images/`로 둔다. 런타임에서는 [Bartender.atlas](Bartender.atlas)와 두 페이지 `Bartender.png`, `Gestures.png`를 한 폴더에 둔다. 원래의 네 대화 트랙을 유지하고 `menuOffer`와 `chestTap`을 추가했다. 게임은 같은 포즈를 Unity 카운터 리그에 연결한다.

## 포즈와 전환

[메뉴를 내미는 원화](../poses/offer/03-full.png)와 [가슴에 손이 닿는 원화](../poses/tap/04-full.png)를 포함해 두 동작에 각각 다섯 가지 자세를 썼다. 완성된 상반신 그림에서 조끼와 셔츠, 소매와 팔, 손가락의 겹침을 함께 떼어 냈다. 메뉴판은 팔 위에 두고 엄지는 뒤로, 오른쪽 가장자리를 감싼 네 손가락은 앞으로 분리했다.

- [메뉴 동작 순서](swaps.png)에서 오른쪽 바깥 가장자리를 잡는 좌표는 1280×720 화면 기준 (420, 415), (472, 443), (526, 466)이다. 손을 뗀 뒤 메뉴판을 돌려 다섯 잔이 적힌 안쪽 면을 보여 준다. `passMenu`가 손을 놓을 때의 이벤트다.
- [가슴 동작 순서](poses.png)에서 손목이 조끼에 닿는 두 시점은 미리보기의 23·31프레임이다. 각 접촉에는 `knock` 이벤트가 있다. 45프레임에 팔을 내려놓고 대기 자세로 돌아온다.

## 검증

[생성기](../../../../tools/cutscene_samples/chest_tap.py)는 `python -B tools/cutscene_samples/chest_tap.py`로 실행한다. 입력은 [기존 리그](../../2026-12-16-bartender-pride/spine/Bartender.json), [대기 자세](images/rest.png), [원화에서 추출한 파츠](../poses), 게임 메뉴 이미지와 글꼴이다. 로컬 spine-rig-from-parts와 spine-large-motion 스킬, Python, Pillow, NumPy, OpenCV, Node.js, FFmpeg를 사용한다.

Spine 4.3.14 공식 core에서 두 동작을 각각 [60Hz 181시점](audit.json) 검사했고 메시 반전은 없었다. [24fps 전환 기록](contact.json)에서 두 자세의 기준점 오차는 0.000002픽셀 미만이다. 바깥쪽 가장자리를 잡고 있는 구간의 메뉴판과 손 기준점 오차는 0.001픽셀 미만이다. 가슴 두드리기는 첫 장과 마지막 장이 같고 메뉴 건네기는 펼친 메뉴 화면이 끝이다.

[10개 주요 포즈](progress/log.md)의 원화 대조에서 교체 레이어의 불투명 영역이 비는 곳은 없었다. 메뉴를 놓은 자세의 원화에는 손만 있고 시범 장면에는 돌아가는 메뉴판도 있어 두 장면 전체의 실루엣은 다르다. 가슴 동작에서 교체 영역 밖은 반해상도 전신 원화와 원래 해상도 대기 자세의 외곽선에 542~585픽셀 차이가 남는다. 영상은 공식 런타임이 계산한 정점을 바 배경에 렌더링한 무음 미리보기로, 각 3초를 세 번 반복한다.
