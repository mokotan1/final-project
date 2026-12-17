# 쿠션 챌린지 음악과 효과음

[36초 미리 듣기](../docs/devlog/2026-12-16-audio/listen.mp3) · [게임 전후 비교](../docs/devlog/2026-12-16-audio/README.md) · [음원 9개 SHA-256](AUDIO_SHA256.txt)

## 게임용 음원과 이용 조건

2026-12-16에 새 음악 두 곡과 얼음, 셰이커, 공 충돌, 구름 소리 네 개를 이 게임을 위해 작성한 코드로 합성했다. 이 여섯 파일은 외부 음원을 사용하지 않아 별도 음원 구매비, 로열티 또는 제3자 음원 출처 표기 조건이 없다. 음료를 따르는 두 효과음은 아래의 CC0 녹음을 편집했다.

| 사용 장면 | 파일 | 길이와 재생 방식 |
| --- | --- | --- |
| 야경 타이틀과 유리문 앞 | [Riverside](Assets/Resources/Audio/bgm_riverside.ogg) | 80 BPM, 72초 반복 |
| 스토리·무한·클래식 경기 | [Blue Felt](Assets/Resources/Audio/bgm_blue_felt.ogg) | 108 BPM, 약 106.67초 반복 |
| 맥주 | [따르기와 거품](Assets/Resources/Audio/snd_beer_pour.wav) | 2.34초 |
| 위스키·보드카·진 | [병에서 잔에 따르기](Assets/Resources/Audio/snd_spirit_pour.wav) | 1.37초, 진은 재생 속도 1.08배 |
| 위스키 | [얼음](Assets/Resources/Audio/snd_ice.wav) | 1.10초, 따르기 전 시작 |
| 칵테일 | [셰이커](Assets/Resources/Audio/snd_shaker.wav) | 1.61초 |
| 공과 공의 접촉 | [충돌](Assets/Resources/Audio/snd_ball_hit.wav) | 0.20초, 충돌 강도에 따라 음량과 높이 조절 |
| 천 위의 공 | [구름](Assets/Resources/Audio/snd_ball_roll.wav) | 4초 반복, 공이 멈추면 중지 |

## 음료를 따르는 소리의 출처

2026-12-16에 두 Freesound 게시물의 저작자와 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 표시를 확인했다. 두 녹음은 상업적 사용, 편집과 배포가 가능하며 출처 표기는 의무가 아니다. 사용한 소스는 각 게시물에 공개된 고음질 MP3 파일이다.

- 맥주에는 megashroom의 [Beer Pouring Into Glass 170427_1448.wav](https://freesound.org/people/megashroom/sounds/390157/)를 사용했다. [녹음](../tools/audio/sources/390157.mp3)의 0.30~2.64초에서 따르는 소리를, 5.55~7.89초에서 거품을 가져와 자연스럽게 이어지도록 겹쳤다. [공개 파일](https://cdn.freesound.org/previews/390/390157_1830834-hq.mp3)의 SHA-256은 `D607431E60AC65F32ABA1B98F29B148025B24D850771F81C63D35B1A54A5C886`이다.
- 위스키·보드카·진에는 BeeProductive의 [Whisky pour.wav](https://freesound.org/people/BeeProductive/sounds/382285/)를 사용했다. [녹음](../tools/audio/sources/382285.mp3)의 7.49~8.86초에서 두 번째 잔에 따르는 부분만 잘랐다. [공개 파일](https://cdn.freesound.org/previews/382/382285_4298084-hq.mp3)의 SHA-256은 `A99CA202DEFC62763FEDFB5D1261C779DFF09DB1816CE22A10E1389CE6E577A4`이다.

## 음원 다시 만들기

루트에서 [작곡](../tools/audio/score.py), [효과음 합성](../tools/audio/foley.py), [녹음 편집](../tools/audio/pours.py) 코드를 실행한다. 음악은 `output/audio-music`, 효과음은 `output/audio-foley`에 저장된다. 프로젝트에 둔 파일과 다시 렌더링한 파일의 해시가 일치했다. 확인 환경은 Python 3.10.11, NumPy 2.2.6, SciPy 1.15.3, FFmpeg 7.1.1의 libvorbis다.

```powershell
python tools/audio/score.py
python tools/audio/foley.py
python tools/audio/pours.py
```

## 기존 실내 음악

**MintoDog — Cozy Puzzle In-Game 1** · [OpenGameArt 원본 게시물](https://opengameart.org/content/cozy-puzzle-in-game-1) · [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)

2026-12-14에 확인한 원본 `cozy_puzzle_in-game_1_bpm118_0.ogg`를 [bgm_cozy_puzzle.ogg](Assets/Resources/Audio/bgm_cozy_puzzle.ogg)로 이름만 변경했다. Unity에서 스테레오 스트리밍과 반복 재생을 사용한다.

SHA-256 `AFA440CB8814907B215B285A0503D39B125B6C83D9FCA3F686C969107F04C7F7`

2026-12-16에 원본 게시물의 CC0 표시와 위 파일 해시를 다시 확인했다. [CC0 1.0 한국어 안내](https://creativecommons.org/publicdomain/zero/1.0/deed.ko)에 따라 상업적 이용, 편집, 배포가 가능하다. 출처는 이력을 위해 보존한다. 입장 암전부터 주문과 대화, 모드 선택 및 경기 직전의 대결 그림에 사용한다.

## 그 밖의 프로젝트 효과음

위 아홉 파일 외에도 기존 큐 타격, 쿠션, 득점, 파울, 슬롯 회전과 지급, 위험 샷, 아이템 효과음을 [기존 합성 코드](../tools/generate_sfx.py)로 별도 폴더에 다시 생성했다. 여덟 개 모두 Unity의 WAV 파일과 일치했다. 입장용 걸쇠, 문종, 의자는 [입장 개발 일지](../docs/devlog/2026-12-16-bar-entry/README.md)에 직접 합성한 것으로 기록돼 있다. 기존 UI 클릭과 다른 세션에서 추가한 잔 내려놓기 소리는 이번 음원 묶음에 포함되지 않으며, 이 문서는 전체 프로젝트의 라이선스 감사 자료가 아니다.
