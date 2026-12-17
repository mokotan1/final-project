# Unity port — Phase 2 wrap-up (2026-11-06)

Branch: `unity-gms-report`. Unity 6000.3.10f1 / URP 2D. GMS remains the source of truth. No GMS source files were modified. No push was performed.

## Delivered

- Editor-built `GameplayCanvas.prefab` and `SettingsCanvas.prefab`, each saved under `Assets/Prefabs/UI` and `Assets/Resources/UI`. Constant Pixel Size Canvas, 1280×720 GuiRoot, uniform letterbox layout and top-left GMS coordinates follow MainMenuCanvas. Runtime presenters reuse named saved children; no per-frame hierarchy construction.
- Gameplay HUD, shot/cushion/payout/foul effects, story 50-round HUD, shop, inventory/pages/rewards/tooltips, dialogue/portraits, result strip, and non-intro STORY AI VERIFY HUD now use uGUI. F9 audio diagnostics intentionally remain OnGUI.
- Inventory includes the requested source `spr_inventory_slot` background. **Intentional difference:** current GMS draws procedural button layers and does not actually reference this registered sprite. The Unity inventory uses the explicitly requested sprite; see the comparison.
- Story result includes score, completed pairs, reaction/result fallback, discount and menu-return hint. Removed the old full-screen story-result takeover. Settings uses GMS artwork, volume/language rows, RESUME and MAIN MENU; pausing stops room timers, physics and cue/inventory input.
- All balls use the three GMS contact-shadow ellipses at `(x+3,y+5)`: radii factors `1.12/.57`, `.98/.48`, `.84/.39`, alpha `.08/.12/.14`. Draw order is table < shadows < balls < cue.
- Fixed player shader stripping through serialized Resources materials. The unlit test checks actual enabled `GmVisual` renderers and requires visible art; disabled physics-root renderers are not mistaken for displayed art. Cue import metadata now consistently describes the full GMS 220×16 frame with origin `(0,8)` (normalized Unity pivot `(0,0.5)`); the test checks both the full frame and pivot.
- `GuiMouse` now inverts the current uniform letterbox layout directly, without relying on an OnGUI call to initialize cached scale/offset. Settings, shop, inventory and menu share this conversion. Visible main/reaction dialogue blocks cue, shot and shop input; dismissal input is consumed before gameplay, and pending shop presses are canceled. The cue is hidden on match-over.
- Comparison-driven fixes also restore the menu title, serialized button dimensions, full-canvas glow UVs, portrait frame-relative UVs, Windows GMS point-to-pixel font sizes and cue/FX coordinates. Sprite validation now covers Gameplay and Settings, RawImage textures and serialized Sprite references. Solid graphics use an explicit white sprite or retained custom geometry.

## Validation

| Check | Result |
|---|---|
| Unity batch EditMode | **68 passed, 0 failed, 1 skipped** — explicit golden export |
| Unity batch PlayMode | **18 passed, 0 failed** |
| `GameArtUsesUnlitMaterialWithoutSceneLighting` | **Passed** in the full PlayMode suite |
| UI sprite validator | **206 references/graphics checked, 0 missing** |
| Windows standalone build + screenshot fixture | Succeeded; seven requested screens plus VERIFY, reward, score FX and ball-motion clip |
| Original GMS sources | 2,357 files hashed by GMS capture tool; unchanged |

Results and commands are in [tests](tests/), including actual NUnit XML and Unity logs. The full run initially exposed an invalid newly authored shader GUID, two old sprite-UV assumptions, a break-assignment test that skipped the input lock, a coordinate test dependent on prior static mode, and a PlayMode trace stepping physics twice. These were corrected; golden trace files were not rewritten.

## Screen evidence

Open [the seven-screen comparison](comparison.html) for menu, mode select, story HUD, shop, inventory, settings and match over. The original PNGs remain separately under [GMS](gms/) and [Unity](after/); [comparison-manifest.json](comparison-manifest.json) records dimensions and hashes. Additional Unity screens include `story-standard.png`, `reward.png`, `score-fx.png`, and [ball-motion.mp4](after/ball-motion.mp4).

These are actual engine-rendered screenshots, with deterministic **injected presentation states**. Story scores/rack, inventory and results are fixtures; they do not establish a naturally played 50-round match. Unity's room update is held while its visual presenters render. The GMS tool works in an external temporary copy, redirects saves to a unique filename, captures in Draw GUI End and verifies source hashes. An initial Igor invocation generated an untracked fixture binary in `output/final_project/final_project.win`; it was left undeleted. The corrected capture tool builds outside the checkout.

The original Phase 2 pre-change Unity screenshot attempt failed: black startup frames and a stripped ball shader prevented usable screen/interaction baselines. [before/README.md](before/README.md) and its logs document this. `failed-startup.png` is a failure artifact, not a valid UI comparison. Before the final fixes, the existing Phase 2 standalone was successfully captured in [before/final-fixes-visible](before/final-fixes-visible/) with the same 1280×720 fixtures and ball-motion sequence as `after/`. Its match-over screenshot shows the cue still drawn; the final screenshot and renderer diagnostics show it hidden. A hidden-window retake was black and is excluded from comparison. These static presentation captures do not demonstrate input behavior; the NUnit regressions cover letterbox mapping and dialogue gating. No before video was fabricated.

## Reproduce

```powershell
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Unity.exe'
Start-Process $unity -Wait -ArgumentList '-batchmode -quit -projectPath D:/final_project/UnityPort -executeMethod CushionChallenge.Editor.PortMainMenuUiSetup.BuildPrefabAndWireScene -logFile D:/final_project/output/menu-build.log'
Start-Process $unity -Wait -ArgumentList '-batchmode -quit -projectPath D:/final_project/UnityPort -executeMethod CushionChallenge.Editor.PortFinishBatch.BuildPlayer -logFile D:/final_project/output/finish-build.log'
Start-Process $unity -Wait -ArgumentList '-batchmode -projectPath D:/final_project/UnityPort -runTests -testPlatform EditMode -testResults D:/final_project/output/finish-edit.xml -logFile D:/final_project/output/finish-edit.log'
Start-Process $unity -Wait -ArgumentList '-batchmode -projectPath D:/final_project/UnityPort -runTests -testPlatform PlayMode -testResults D:/final_project/output/finish-play.xml -logFile D:/final_project/output/finish-play.log'
Start-Process 'D:/final_project/UnityPort/Builds/Windows/CushionChallengeUnityPort.exe' -Wait -ArgumentList '-force-d3d11 -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -portFinishCapture D:/final_project/docs/devlog/2026-11-06-unity-port-finish/after -logFile D:/final_project/output/finish-player.log'
python tools/port_finish_gms_capture.py
```

## Remaining gaps versus GMS

- The incoming Phase 2 mode-select capture already lacks the assistant portrait and shows oversized, misplaced button labels/fills; Settings button labels/fills also differ. The final captures preserve these existing presentation gaps. Mode select uses the incoming Endless selection while the GMS fixture selects Story, so their selection/info text is not an equivalent state. The requested final fixes do not establish complete menu visual parity.
- The inventory slot sprite is the intentional requested visual difference described above. Rounded corners, text baselines/rasterization, some menu speech-bubble geometry and time-dependent glow/portrait frames can still differ; the PNGs are comparison evidence, not a claim of pixel identity.
- Full localization, the complete non-intro stage/chance progression and all story/AI behavior were existing incomplete port areas. This pass supplies the VERIFY view and live AI-result telemetry; it does not establish the entire non-50-round campaign's rules. Chance defaults in that view remain tied to the current session implementation.
- No new end-to-end manual mouse/keyboard 50-round playthrough, full language sweep or fresh additional GMS/Unity physics-shot parity dataset was produced. Settings pause, scene routing, retained UI/sprite wiring, shadows and the existing trace case are covered by tests; screenshots freeze state. Existing Unity PlayerPrefs versus GMS INI save semantics remain different.
- Unrelated recovery scenes, `_bug_screens`, old devlog frames and the user's pre-existing ProjectSettings changes are left outside the commits.

## Final verification, review and commits

Final run: 2026-11-06, branch `unity-gms-report`.

- **EditMode: 68 passed, 0 failed, 1 skipped** (69 total; explicit golden export). [NUnit XML](tests/EditMode.xml).
- **PlayMode: 18 passed, 0 failed, 0 skipped**. Includes visible-dialogue cue/shop lock, pending-press cancellation, match-over cue visibility, full cue-frame/pivot and existing unlit-art checks. [NUnit XML](tests/PlayMode.xml).
- **UI sprite validator: 206 checked, 0 missing**; **Windows standalone build succeeded**. Build log (local only).
- **Seven screens recaptured for both Unity and GMS: 14 valid 1280×720 PNGs**, refreshed hashes in [comparison-manifest.json](comparison-manifest.json). Unity player and GMS Runner both exited 0. Match-over renderer diagnostics confirm `Cue/GmVisual enabled=True` before and `enabled=False` after. Paired ball-motion clips were encoded from the captured sequences; raw frame PNGs remain untracked.
- **GMS source preservation: 2,357 file hashes unchanged**, no missing reference captures. [GMS capture manifest](gms/capture-manifest.json). No GMS source files were edited or committed.
- Red runs reproduced six mapping/dialogue EditMode failures and a cue-input PlayMode failure before the fixes. The turn-alternation fixture now dismisses visible reactions before its next shot. The new PlayMode fixture supplies a synthetic mouse because batch mode may have no pointer and holds the room before AI input. Golden traces were not rewritten. [Final verification record](tests/final-verification.json).
- **Independent review ID: `/root/focused_review`**, one read-only GPT pass, approved with no blocking code issues. [Review record](REVIEW.md). No separate long review loop.

Commits:

- `2e7eaf90900a5102a1c853e978df1313683fc2df` — Phase 2 Unity uGUI, ball shadows, final cue/input fixes and regression tests.
- `2c632987ad4843602e62766ec6f29034de0e8e14` — test/build logs, paired screen evidence, capture tool and review record.
- This report is committed separately after those two commits so their immutable IDs and final results can be recorded here.

No push was performed. Unrelated `_bug_screens`, old devlog frames, `_Recovery`, `InitTestScene*`, ProjectSettings changes and Pipeline settings noise remain outside these commits and were not deleted. The pre-existing visual gaps listed above remain; the requested final fixes and verification do not claim complete GMS parity.
