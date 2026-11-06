# GMS reference capture

These are actual GameMaker Runner renders of the current GMS drawing code, with deterministic presentation fixtures applied only in an external temporary project copy. They are not composites or historical screenshots. Run from the repository root:

```powershell
python tools/port_finish_gms_capture.py
```

The tool copies GMS assets into a new OS temporary directory, instruments that copy, compiles with GameMaker runtime 2026.0.0.23, and launches its Runner. The source project is only read. Source hashes are checked again after the run and recorded in `capture-manifest.json`. All copied save-file references use a new unique fixture filename; the user's `cushion_foul_void_save.ini` is never accessed by the fixture. The tool leaves its external temporary project available for investigation.

Screenshots use `screen_save` in Draw GUI End, the event [recommended by the GameMaker manual](https://manual.gamemaker.io/lts/en/GameMaker_Language/GML_Reference/Cameras_And_Display/screen_save.htm), to capture rendered game and GUI pixels without desktop occlusion. Drawing operations and assets remain the source version; pointer expressions are fixed to room/GUI (0,0) in the temporary copy so cue angle and hover states are reproducible without moving the user's OS cursor. The fixture freezes gameplay/input and changes state between screenshots; it does not prove physical mouse interactions or a completed 50-round playthrough.

All frames target a 1280×720 client and Korean language, with volume 100%. `story-hud.png` uses the initial rack, score 0/0, bartender break, and the supplied rule dialogue. `shop.png` uses the same rack, player turn, scores 2400/1600, and no dialogue. `match-over.png` uses the same rack and scores, 50 completed pairs, and calls the actual GMS finalizer to obtain its win dialogue and discount. `inventory.png` uses Move/Risk Shot/Remove Foul, score 2400, best 1005370, player (380,350), target (640,260), fouls (520,480)/(760,480). `settings.png` is the in-game settings overlay on that inventory fixture. Menu and mode-selection frames use their normal drawing code.

`compile.log`, `runner.log`, and `capture-manifest.json` contain the actual build and run evidence. Screenshot existence, dimensions, and visible content must be checked after running; a successful compile alone does not establish a successful capture.
