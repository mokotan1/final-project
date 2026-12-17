"""GMS reference frames for FX parity (aim guide + cushion FX).

Instrumentation is confined to an OS temp copy. Source GMS files are never modified.
"""
from __future__ import annotations

import json
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

from port_finish_gms_capture import ROOT, RUNTIME, DIRS, digest, write, append, add_gui_end

OUT = ROOT / 'docs/devlog/2026-11-09-fx-parity/gms'


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    project = Path(tempfile.mkdtemp(prefix='fx-parity-gms-'))
    original = {}
    for dirname in DIRS:
        for path in (ROOT / dirname).rglob('*'):
            if path.is_file():
                original[str(path.relative_to(ROOT))] = digest(path)
        shutil.copytree(ROOT / dirname, project / dirname)
    for path in ROOT.glob('final_project.*'):
        if path.suffix in ('.yyp', '.resource_order'):
            shutil.copy2(path, project / path.name)
            original[path.name] = digest(path)

    fixture_save = project.name + '.ini'
    for dirname in ('objects', 'scripts'):
        for path in (project / dirname).rglob('*.gml'):
            code = path.read_text(encoding='utf-8-sig')
            code = code.replace('cushion_foul_void_save.ini', fixture_save)
            code = code.replace('device_mouse_x_to_gui(0)', 'global.capture_mx')
            code = code.replace('device_mouse_y_to_gui(0)', 'global.capture_my')
            code = re.sub(r'\bmouse_x\b', 'global.capture_mx', code)
            code = re.sub(r'\bmouse_y\b', 'global.capture_my', code)
            code = code.replace('get_timer()', '(global.capture_age * 1000000 / 60)')
            code = re.sub(r'keyboard_check_pressed\(ord\([^)]*\)\)', 'false', code)
            code = re.sub(r'keyboard_check_pressed\([^)]*\)', 'false', code)
            code = code.replace('mouse_check_button_pressed(mb_left)', 'false')
            code = code.replace('mouse_check_button(mb_left)', 'false')
            code = code.replace('mouse_check_button_released(mb_left)', 'false')
            write(path, code)

    options = project / 'options/windows/options_windows.yy'
    write(
        options,
        options.read_text(encoding='utf-8-sig').replace(
            '"option_windows_disable_sandbox":false',
            '"option_windows_disable_sandbox":true',
        ),
    )

    capture = OUT.as_posix() + '/'
    # Match Unity FxParityCaptureMenu fixture: Endless, player (640,360), drag at (480,360).
    write(project / 'objects/obj_story_intro/Create_0.gml', '''
global.language = 1; global.language_ready = true;
global.audio_volume_percent = 100; global.audio_volume_ready = true;
global.capture_age = -1; global.capture_stage = 0;
global.capture_mx = 480; global.capture_my = 360;
window_set_size(1280,720);
global.game_mode = GAME_MODE_ENDLESS;
room_goto(rm_game);
''')

    append(project / 'objects/obj_game/Create_0.gml', '''
global.place_mode = false; global.place_from_item = false;
global.inventory = []; global.score = 0; global.best_score = 0;
global.shot_active = false; global.game_over = false;
global.shot_scored = false; global.shot_penalized = false;
global.shot_cushion_count = 0; global.risk_shot_active = false;
application_destroy_all_balls();
story_versus_spawn_ball_at("obj_ball_player",640,360);
story_versus_spawn_ball_at("obj_ball_target",820,300);
''')
    write(project / 'objects/obj_game/Step_0.gml', 'exit;\n')
    write(project / 'objects/obj_ui/Step_0.gml', '''
if (variable_global_exists("cushion_fx")) {
    for (var _fx_i = array_length(global.cushion_fx) - 1; _fx_i >= 0; _fx_i--) {
        global.cushion_fx[_fx_i].age += 1;
        if (global.cushion_fx[_fx_i].age >= global.cushion_fx[_fx_i].life) {
            array_delete(global.cushion_fx, _fx_i, 1);
        }
    }
}
''')
    write(project / 'objects/obj_cue/Step_0.gml', '''
player = instance_find(obj_ball_player, 0);
if (!instance_exists(player)) exit;
aim_direction = point_direction(global.capture_mx, global.capture_my, player.x, player.y);
''')

    add_gui_end(project, 'obj_ui', f'''
global.capture_age += 1;
if (global.capture_age == 10) {{
    with (obj_cue) {{
        dragging = true;
        drag_power = 12;
        power_normalized = drag_power / 18;
        aim_direction = point_direction(global.capture_mx, global.capture_my, player.x, player.y);
    }}
}}
if (global.capture_age == 20) {{
    screen_save("{capture}gms-aim-guide-drag.png");
    show_debug_message("FX_PARITY_CAPTURE gms-aim-guide-drag");
}}
if (global.capture_age == 30) {{
    with (obj_cue) {{ dragging = false; drag_power = 0; power_normalized = 0; }}
    global.cushion_fx = [{{
        x: 640,
        y: 360,
        count: 2,
        risk: false,
        age: 12,
        life: 84
    }}];
}}
if (global.capture_age == 42) {{
    screen_save("{capture}gms-cushion-hit-fx.png");
    show_debug_message("FX_PARITY_CAPTURE gms-cushion-hit-fx");
}}
if (global.capture_age == 50) game_end();
''')

    igor = RUNTIME / 'bin/igor/windows/x64/Igor.exe'
    command = [
        str(igor),
        f'--runtimePath={RUNTIME}',
        f'--project={project / "final_project.yyp"}',
        '--runtime=VM',
        f'--cache={project / "cache"}',
        f'--temp={project / "temp"}',
        f'--of={project / "fx_parity_capture.win"}',
        'windows',
        'Compile',
    ]
    compiled = subprocess.run(
        command, cwd=project, capture_output=True, text=True, encoding='utf-8', errors='replace'
    )
    write(OUT / 'compile.log', compiled.stdout + compiled.stderr)
    if compiled.returncode:
        raise RuntimeError(f'Igor exited {compiled.returncode}; see compile.log')
    matches = re.findall(r'Saving IFF file\.\.\.\s*(.+)', compiled.stdout)
    if not matches:
        raise RuntimeError('Igor did not report a .win output')
    game = Path(matches[-1].strip())
    with (OUT / 'runner.log').open('w', encoding='utf-8') as log:
        result = subprocess.run(
            [str(RUNTIME / 'windows/x64/Runner.exe'), '-game', str(game)],
            cwd=game.parent,
            stdout=log,
            stderr=log,
            timeout=90,
        )

    names = ['gms-aim-guide-drag', 'gms-cushion-hit-fx']
    changed = [name for name, value in original.items() if digest(ROOT / name) != value]
    missing = [name for name in names if not (OUT / f'{name}.png').exists()]
    # Side-by-side copies of Unity after frames if present.
    unity_after = ROOT / 'docs/devlog/2026-11-09-fx-parity/after'
    side = OUT / 'side-by-side'
    side.mkdir(exist_ok=True)
    pairs = [
        ('gms-aim-guide-drag.png', 'unity-aim-guide-drag.png', 'aim-guide'),
        ('gms-cushion-hit-fx.png', 'unity-cushion-hit-fx.png', 'cushion-fx'),
    ]
    side_notes = []
    for gms_name, unity_name, label in pairs:
        gms_src = OUT / gms_name
        unity_src = unity_after / unity_name
        if gms_src.exists():
            shutil.copy2(gms_src, side / f'{label}-gms.png')
        if unity_src.exists():
            shutil.copy2(unity_src, side / f'{label}-unity.png')
        side_notes.append(f'{label}: gms={gms_src.exists()} unity={unity_src.exists()}')

    write(OUT / 'NOTES.txt', '\n'.join([
        'GMS FX parity reference captures from external temp copy (source untouched).',
        'Fixture: Endless rm_game; player (640,360); target (820,300); pointer (480,360).',
        'Aim: drag_power=12, aim_direction from pointer->player (eastbound).',
        'Cushion FX: injected count=2 at (640,360), age=12/life=84.',
        *side_notes,
        '',
    ]))

    manifest = {
        'external_project': str(project),
        'game': str(game),
        'runtime': str(RUNTIME),
        'source_file_count': len(original),
        'source_changed': changed,
        'fixture_save_filename': fixture_save,
        'runner_exit': result.returncode,
        'missing': missing,
        'screenshots': {
            name: digest(OUT / f'{name}.png') for name in names if name not in missing
        },
        'fixture': {
            'mode': 'endless',
            'player': [640, 360],
            'target': [820, 300],
            'pointer': [480, 360],
            'drag_power': 12,
            'cushion_count': 2,
            'cushion_age': 12,
        },
    }
    write(OUT / 'capture-manifest.json', json.dumps(manifest, indent=2))
    print(json.dumps(manifest, indent=2))
    if changed or missing or result.returncode:
        raise RuntimeError('Capture verification failed; see capture-manifest.json')


if __name__ == '__main__':
    main()
