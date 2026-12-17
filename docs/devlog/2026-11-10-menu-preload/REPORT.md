# Menu background preload (2026-11-10)

Unity 포트에서 첫 쿠션(및 기타 첫 사용) 프레임 드랍을 줄이기 위해, 메인 메뉴가 보이는 동안 백그라운드로 오디오·폰트·셰이더/코드 경로를 미리 불러오도록 했다. 별도 로딩 화면이나 검은 화면은 없다. 게임 로직, 연출 타이밍, 피치 공식, 실제 플레이 볼륨, GMS 패리티는 바꾸지 않았다. GMS 원본 파일은 수정하지 않았다.

## 무엇을 미리 불러오나

`CushionChallenge.Core.MenuPreload`가 프레임당 예산(기본 60 Hz 프레임의 35%, 약 5.8 ms) 안에서 아래 작업을 순서대로 수행한다. 한 스텝이 예산을 넘기면 그 스텝은 끝까지 끝난 뒤 다음 프레임으로 넘긴다.

1. **효과음 로드 + 캐시**  
   `Resources/Audio`의 `snd_cushion`, `snd_shot`, `snd_payout`, `snd_foul`, `snd_risk_wipe`, `snd_slot_spin`, `snd_slot_payout`, `snd_item`, `snd_ui_click`.  
   `PortAudio.ResolveClip`이 `Resources.Load` 결과를 캐시하므로, 이후 `PlaySfx`는 매 재생마다 `Resources.Load`를 하지 않는다.  
   각 클립에 `LoadAudioData()`를 호출한다. `.wav.meta`의 `preloadAudioData`는 0으로 두었다(로드 시점을 메뉴 프리로드 스텝으로 유지).

2. **무음 재생 워밍**  
   `PortAudio.WarmSilentPlayGraphs`: 볼륨 0으로 `PlayOneShot`(pitch=1)과 피치 경로(`CushionPitch(2)`, `PlayOneShot`이 피치를 무시하므로 전용 `AudioSource`)를 한 번씩 탄다. `SilentWarmupMode`라서 `LastPlayedName` / `PlayProbeCount`를 오염시키지 않고, `PortSaveStore.AudioVolumePercent`도 바꾸지 않는다.

3. **폰트 사전 래스터**  
   Galmuri Body/Bold에 `Font.RequestCharactersInTexture`로 `CUSHION N`, 숫자, `BIG SCORE`, `PAYOUT!`, `FOUL!`, `TOTAL` 등 자주 쓰는 글자를 요청한다. 크기 목록은 11–44 px이며, GMS `obj_ui`의 33 px(스케일 3)과 `GameMakerGameplayPainter.FontPixels`(96 DPI에서 스케일 3 → 44)를 포함한다. `TextGenerator`/`TextWidth` 경로도 워밍한다.

4. **쿠션/점수 연출·셰이더·룰 JIT**  
   화면 밖 좌표(`-9999`)로 `CushionHitPresentation.TryPresent`, `AddCushionHit`, `StartScoreGain`/`StartScoreVoid`를 돌린 뒤 `ClearShotFx`로 지운다(메뉴에 보이지 않음, 무음). `GameplayUnlit` 머티리얼과 `EndlessRulesEngine.OnCushionHit` / `PortAudio.CushionPitch`도 한 번 실행한다.

진입점:

- 메뉴: `GameMakerMainMenu.Start` → `MenuPreload.EnsureStarted()` (코루틴, DontDestroyOnLoad 호스트).
- 폴백: 메뉴를 건너뛰고 `GamePlay`로 바로 들어오는 경로(테스트 씬, 캡처 등)는 `GameRoomController` 초기화에서 `MenuPreload.EnsureComplete()`로 남은 작업을 동기 완료한다. `Enabled == false`이거나 이미 완료면 no-op.

## 측정 (수정 전 / 후)

방법: 이전 조사(`C:\Users\user\first-cushion-hitch`)와 같이, Editor Play에서 플레이어 공을 레일에 놓고 `BilliardLivePhysics.StepWorld`로 결정적 접촉을 넣고, 실제 `OnClothCushionContact` 핸들러와 프레임 간격을 Stopwatch로 잰다. `Application.targetFrameRate = 60`. 샷 SFX는 히트 전에 워밍한다.

**수정 전 (콜드 Editor Play, 프리로드 없음, 2026-11-10 조사):**

| 항목 | 값 |
|---|---|
| 첫 쿠션 핸들러 | **22.15 ms** |
| 해당 프레임 간격 | **26.13 ms** (60 Hz 한 장 놓침) |
| 히트→프레임 끝 | 25.63 ms |
| `Font.textureRebuilt` | **1** |
| 같은 세션 다음 샷 첫 쿠션 핸들러 | 0.08 ms |
| (참고) 두 번째 Play, 프로파일 세션 핸들러 | 1.50 ms, 간격 16.09 ms, 폰트 리빌드 1 |

원본: `C:\Users\user\first-cushion-hitch\measurement-summary.csv`, `cushion-frames.json`.

**수정 후 (새 Editor 프로세스, 메뉴 프리로드 완료 뒤 같은 픽스처, 2026-11-10 13:51:26–13:51:44 Asia/Seoul):**

| 항목 | 값 |
|---|---|
| 첫 쿠션 핸들러 | **0.25 ms** |
| 해당 프레임 간격 | **16.73 ms** |
| 히트→프레임 끝 | 3.17 ms |
| `Font.textureRebuilt` | **0** |
| 핸들러 할당 | 0 bytes |
| 캐시된 클립 | 9 |
| `MenuPreload.IsComplete` | true |
| physics(핸들러 포함) | 0.42 ms |

원본: `docs/devlog/2026-11-10-menu-preload/measurements/` 및 `C:\Users\user\menu-preload\measurements\`.

첫 쿠션의 22 ms급 끊김은 이 콜드 프로세스 측정에서 사라졌다. 핸들러는 이전 콜드 대비 약 89배 빠르고, 프레임 간격은 60 Hz 예산 안이다. 폰트 아틀라스 리빌드도 히트 시점에 다시 일어나지 않았다.

이 측정 프로세스는 직전 Editor 세션이 같은 프로젝트를 연 직후라 OS/에셋 캐시는 따뜻할 수 있다. 다만 스크립트 JIT와 이 프로세스 안의 클립 캐시·폰트 아틀라스는 새 프로세스에서 다시 워밍해야 하며, 프리로드 후에 핸들러 0.25 ms / 폰트 리빌드 0이 나온 점은 그 워밍이 경기 전에 끝났음을 가리킨다.

Windows 스탠드얼론 exe 안에서의 첫 쿠션 재측정은 하지 못했다. 플레이어 빌드 자체는 성공했다(아래). 스탠드얼론이 Mono이면 메뉴 프리로드가 JIT도 함께 데워야 한다.

## 메뉴 프리로드 중 프레임 시간

같은 세션에서 메인 메뉴 Play 진입 직후부터 프리로드 완료 + 30프레임을 기록했다.

| 항목 | 값 |
|---|---|
| 프리로드 총 벽시계 | **2.05 s** (`MenuPreload.LastPreloadWallSeconds`) |
| 측정 루프 벽시계(완료까지 + 드레인) | 1.75 s |
| 완료 시점 | 기록 프레임 index 11 (Time.frameCount 13) |
| 최대 스텝 시간 | **248.9 ms** (한 프리로드 스텝이 예산을 초과) |
| 최대 프레임 간격 (전체) | **445.9 ms** (Play 진입 직후 첫 기록 프레임) |
| 최대 프레임 간격 (프리로드 도중, index 4) | **252.6 ms** (최대 스텝 248.9 ms와 일치) |
| 완료 후 대부분 | **16.1–17.2 ms** |
| 완료 후 드레인 중 한 프레임 | 43.5 ms |

첫 3–4프레임의 수백 ms는 Editor Play 모드 진입/도메인 리로드 직후 비용이 크게 섞여 있어, 실기 메뉴에 앉아 있는 상태와 같게 보기 어렵다. 다만 **프리로드 스텝 하나가 249 ms를 쓴 것은 예산(약 5.8 ms)을 어긴 실제 메뉴 부담**이다. 후보는 첫 오디오 `LoadAudioData`/FMOD 초기화, 폰트 아틀라스 일괄 요청, 또는 쿠션 경로 첫 JIT다. 스텝은 통째로 실행되므로 이 한 방은 여러 프레임으로 쪼개지지 않는다. 완료 뒤에는 메뉴 간격이 60 Hz 근처로 안정되었다.

실기에서 메뉴가 이미 떠 있는 동안의 최대 프레임은 이 Editor Play 진입 측정과 다를 수 있다. 추가 개선이 있다면 무거운 스텝을 더 잘게 나누고, 가능하면 스탠드얼론에서 메뉴 간격만 다시 재는 것이다.

## 테스트

모두 실패 0. Asia/Seoul 기준 2026-11-10 13:02–13:04, Unity 6000.3.10f1, 로그/XML은 `docs/devlog/2026-11-10-menu-preload/tests/`.

| 스위트 | 결과 |
|---|---|
| MenuPreload EditMode (focused) | **8 passed** / 0 failed |
| EditMode 전체 | **153 passed**, 1 skipped, 0 failed (총 154). 스킵: 기존 `BilliardGmLiveTraceTests.ExportGolden_312x15_ForPythonMirror` |
| PlayMode 전체 | **23 passed**, 1 skipped, 0 failed (총 24). 스킵: 기존 `CueAimControllerShotDirectionTests.UpdateScreenPath_WestPullShootsEast_WhenCameraMaps` |

추가된 검증: 캐시 히트, `LoadAudioData` → `Loaded`, 폰트 글자/33·44 px 요청, `SilentWarmup`이 플레이 프로브를 더럽히지 않음, `TickBudget`/`EnsureStarted`가 여러 프레임에 걸쳐 완료, `EnsureComplete` 폴백, 멱등성.

## Windows 빌드

`PortBuild.PerformBuild()` → `UnityPort/Builds/Windows/CushionChallengeUnityPort.exe` (StandaloneWindows64).  
`Build Finished, Result: Success` (에디터 로그). `CushionChallenge.dll` 타임스탬프 2026-11-10 13:05:49 Asia/Seoul. 빌드 후 에디터가 인덱싱에서 멈춰 `-quit` 없이 남아 있었으므로 13:35에 프로세스를 강제 종료했다. 빌드 산출물 자체는 성공 로그와 DLL 갱신으로 확인했다.

스탠드얼론 안 첫 쿠션 계측은 플레이어에 동일 픽스처를 넣지 않아 생략했다.

## 커밋 / 도구 / 재개 메모

- 커밋: `ead3208` (`ead32083f55ddc30887ac9ccca5978f3540560f3`).
- 브랜치: `unity-gms-report` (push 하지 않음).
- 코딩 도구: 사용자 PC의 **Cursor CLI** (`cursor-agent` 2026.11.05-86047df). 구현, EditMode/PlayMode, Windows 빌드, 측정 러너, 성공한 콜드 프로세스 측정까지 이 에이전트가 수행했다.
- 작업이 측정 단계에서 한 번 끊겼다. 첫 측정 에디터는 `-quit`/종료 훅이 약해 GUI에 남았고, 에이전트가 러너를 고친 뒤 두 번째 프로세스(13:50:47 기동)에서 13:51:44에 JSON을 남겼다. 이후 멈춘 Unity/에이전트는 정리하고, 종료 경로(`SessionState` + `RequestExit`)를 보강한 다음 리포트와 커밋을 이어서 마쳤다. Codex는 사용하지 않았다(오후 사용량 한도 구간).

무관 dirty 파일(프리팹, `TODO.md`, 다른 devlog, `InitTestScene*`, `ProjectSettings` 등)은 커밋에 넣지 않았다.
