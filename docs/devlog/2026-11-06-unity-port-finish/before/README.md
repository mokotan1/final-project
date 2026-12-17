# Before attempt

The current Unity source was built and launched before gameplay/UI changes. The first capture sequence produced nine identical black images while startup was still rendering. Only `failed-startup.png` is retained as a failure artifact; it is **not** evidence of any particular UI screen. A D3D11 retry also produced black frames.

The standalone logs independently expose a real baseline failure: `Shader.Find("CushionChallenge/GameMakerBallScroll")` returned null after player shader stripping. Ball initialization threw `ArgumentNullException (shader)`, followed by uninitialized property-block errors. See `player.log` and `player-d3d11.log`. No valid before interaction clip or seven-screen baseline was obtained. This limitation was reported before implementation began; no black image is presented as a successful screen comparison.

After capture instrumentation waited for startup and the serialized material retained the shader, actual rendered after screens and a motion clip became available. The GMS references are new Runner captures from a source copy, not these failed Unity captures.

## Final-fix baseline (2026-11-06)

`final-fixes-visible/` is a fresh capture of the existing Phase 2 standalone, obtained before editing the requested final fixes. All seven requested screens plus extra fixtures and the encoded ball-motion clip are real 1280×720 player captures. Compare the same filenames against `../../after/` (from this README, `../after/`). Match-over still draws the cue in this baseline. The room is held and scores/dialogue/results are injected presentation fixtures, exactly as in the final capture. They are not a natural match playthrough or pointer-input recording.

An initial hidden-window retake in `final-fixes/` produced black images; it is not comparison evidence and is not included in the commits. Raw motion-frame PNGs are left untracked; the encoded clip is retained.
