"""Capture real GMS reference frames from an isolated, instrumented temp copy.

Never writes to the source project's GMS assets or the user's save filename.
Only the copy receives fixture state, GUI End screenshots, and a unique save name.
"""
from __future__ import annotations

import hashlib
import json
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'docs/devlog/2026-11-06-unity-port-finish/gms'
RUNTIME = Path(r'C:\ProgramData\GameMakerStudio2-LTS2026\Cache\runtimes\runtime-2026.0.0.23')
DIRS = ('objects', 'scripts', 'sprites', 'sounds', 'shaders', 'fonts', 'rooms', 'options', 'datafiles')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8')


def append(path, text):
    write(path, path.read_text(encoding='utf-8-sig') + '\n' + text)


def add_gui_end(project, obj, code):
    objdir = project / 'objects' / obj
    yy = objdir / f'{obj}.yy'
    source = yy.read_text(encoding='utf-8-sig')
    event = '{"$GMEvent":"v1","%Name":"","collisionObjectId":null,"eventNum":73,"eventType":8,"isDnD":false,"name":"","resourceType":"GMEvent","resourceVersion":"2.0",},'
    write(yy, source.replace('"eventList":[', '"eventList":[\n    ' + event, 1))
    write(objdir / 'Draw_73.gml', code)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    project = Path(tempfile.mkdtemp(prefix='port-finish-gms-'))
    original_hashes = {}
    for dirname in DIRS:
        source = ROOT / dirname
        for path in source.rglob('*'):
            if path.is_file():
                original_hashes[str(path.relative_to(ROOT))] = digest(path)
        shutil.copytree(source, project / dirname)
    for path in ROOT.glob('final_project.*'):
        if path.suffix in ('.yyp', '.resource_order'):
            shutil.copy2(path, project / path.name)
            original_hashes[path.name] = digest(path)

    # All original save accesses are redirected in the external copy. The user's
    # cushion_foul_void_save.ini is neither opened nor written by this fixture.
    fixture_save = 'port_finish_capture_' + project.name + '.ini'
    for dirname in ('objects', 'scripts'):
        for path in (project / dirname).rglob('*.gml'):
            text = path.read_text(encoding='utf-8-sig')
            text = text.replace('cushion_foul_void_save.ini', fixture_save)
            # Freeze the pointer at GUI/room (0,0) without moving the user's OS
            # cursor; the normal cue draw now uses a reproducible direction.
            text = text.replace('device_mouse_x_to_gui(0)', '0').replace('device_mouse_y_to_gui(0)', '0')
            text = re.sub(r'\bmouse_[xy]\b', '0', text)
            write(path, text)
    options = project / 'options/windows/options_windows.yy'
    write(options, options.read_text(encoding='utf-8-sig').replace('"option_windows_disable_sandbox":false', '"option_windows_disable_sandbox":true'))
    capture_path = OUT.as_posix() + '/'
    write(project / 'objects/obj_story_intro/Create_0.gml', '''
global.language = 1;
global.language_ready = true;
global.audio_volume_percent = 100;
global.audio_volume_ready = true;
global.port_capture_age = 0;
global.port_capture_stage = 0;
window_set_size(1280,720);
room_goto(rm_menu);
''')
    append(project / 'objects/obj_menu/Step_0.gml', '\n')
    # Suppress live input; ordinary drawing and resource loading remain intact.
    write(project / 'objects/obj_menu/Step_0.gml', 'exit;\n')
    append(project / 'objects/obj_menu/Create_0.gml', 'menu_selected_story = true;\n')
    add_gui_end(project, 'obj_menu', f'''
global.port_capture_age += 1;
if (global.port_capture_age == 30) {{ screen_save("{capture_path}menu.png"); show_debug_message("PORT_CAPTURE menu"); }}
if (global.port_capture_age == 45) menu_view = 1;
if (global.port_capture_age == 75) {{ screen_save("{capture_path}mode-select.png"); show_debug_message("PORT_CAPTURE mode-select"); }}
if (global.port_capture_age == 90) {{ global.story_intro_match = true; global.port_capture_age = 0; global.port_capture_stage = 1; room_goto(rm_story_ai_verify); }}
''')
    append(project / 'objects/obj_story_versus_game/Create_0.gml', '''
global.story_break_pending = true;
global.story_shot_is_break = false;
global.story_break_assign_dialogue_pending = false;
global.story_break_followup_ai_pending = false;
global.story_completed_pairs = 0;
global.story_player_score = 0;
global.story_ai_score = 0;
global.story_turn = STORY_TURN_AI;
global.story_rule_dialogue_index = 3;
global.story_dialogue_timer = 9999;
global.story_dialogue_id = "RULE-01";
global.story_dialogue_text = "50합 동안 더 높은 점수를 낸 쪽이 이깁니다.";
global.story_reaction_timer = 0;
global.story_turn_banner_pending = false;
global.story_turn_banner_timer = 0;
global.story_match_over = false;
''')
    write(project / 'objects/obj_story_versus_game/Step_0.gml', 'exit;\n')
    append(project / 'objects/obj_game/Create_0.gml', '''
global.place_mode = false;
global.place_from_item = false;
global.inventory = [1,2,3];
global.score = 2400;
global.best_score = 1005370;
application_destroy_all_balls();
story_versus_spawn_ball_at("obj_ball_player",380,350);
story_versus_spawn_ball_at("obj_ball_target",640,260);
story_versus_spawn_ball_at("obj_ball_foul",520,480);
story_versus_spawn_ball_at("obj_ball_foul",760,480);
global.foul_count = 2;
''')
    add_gui_end(project, 'obj_ui', f'''
global.port_capture_age += 1;
if (global.port_capture_stage == 1) {{
    if (global.port_capture_age == 30) {{ screen_save("{capture_path}story-hud.png"); show_debug_message("PORT_CAPTURE story-hud"); }}
    if (global.port_capture_age == 45) {{ global.story_break_pending = false; global.story_turn = STORY_TURN_PLAYER; global.story_player_score = 2400; global.story_ai_score = 1600; global.story_dialogue_timer = 0; }}
    if (global.port_capture_age == 60) {{ screen_save("{capture_path}shop.png"); show_debug_message("PORT_CAPTURE shop"); }}
    if (global.port_capture_age == 75) {{ global.story_completed_pairs = 50; story_versus_finalize_fifty_round_match(); }}
    if (global.port_capture_age == 105) {{ screen_save("{capture_path}match-over.png"); show_debug_message("PORT_CAPTURE match-over"); }}
    if (global.port_capture_age == 120) {{ global.story_versus_active = false; global.story_intro_match = false; global.game_mode = GAME_MODE_ENDLESS; global.port_capture_age = 0; global.port_capture_stage = 2; room_goto(rm_game); }}
}} else if (global.port_capture_stage == 2) {{
    if (global.port_capture_age == 30) {{ screen_save("{capture_path}inventory.png"); show_debug_message("PORT_CAPTURE inventory"); }}
    if (global.port_capture_age == 45) global.game_settings_open = true;
    if (global.port_capture_age == 75) {{ screen_save("{capture_path}settings.png"); show_debug_message("PORT_CAPTURE settings"); }}
    if (global.port_capture_age == 90) game_end();
}}
''')
    igor = RUNTIME / 'bin/igor/windows/x64/Igor.exe'
    command = [str(igor), f'--runtimePath={RUNTIME}', f'--project={project / "final_project.yyp"}', '--runtime=VM', f'--cache={project / "cache"}', f'--temp={project / "temp"}', f'--of={project / "port_finish_capture.win"}', 'windows', 'Compile']
    compile_result = subprocess.run(command, cwd=project, capture_output=True, text=True, encoding='utf-8', errors='replace')
    write(OUT / 'compile.log', compile_result.stdout + compile_result.stderr)
    if compile_result.returncode:
        raise RuntimeError(f'Igor exited {compile_result.returncode}; see compile.log')
    matches = re.findall(r'Saving IFF file\.\.\.\s*(.+)', compile_result.stdout)
    if not matches:
        raise RuntimeError('Igor did not report a .win output')
    game = Path(matches[-1].strip())
    runner = RUNTIME / 'windows/x64/Runner.exe'
    with (OUT / 'runner.log').open('w', encoding='utf-8') as log:
        result = subprocess.run([str(runner), '-game', str(game)], cwd=game.parent, stdout=log, stderr=log, timeout=90)
    expected = ['menu', 'mode-select', 'story-hud', 'shop', 'inventory', 'settings', 'match-over']
    missing = [name for name in expected if not (OUT / f'{name}.png').exists()]
    changed = [name for name, value in original_hashes.items() if digest(ROOT / name) != value]
    manifest = {'external_project': str(project), 'game': str(game), 'source_file_count': len(original_hashes), 'source_changed': changed, 'fixture_save_filename': fixture_save, 'runner_exit': result.returncode, 'missing': missing, 'fixture': {'shop_player_score': 2400, 'shop_ai_score': 1600, 'inventory': ['Move', 'Risk Shot', 'Remove Foul'], 'best': 1005370, 'story_hud': 'break / AI / scores 0,0', 'shop_round': 1, 'match_completed_pairs': 50, 'pointer_room_and_gui': [0, 0]}, 'screenshots': {name: digest(OUT / f'{name}.png') for name in expected if (OUT / f'{name}.png').exists()}}
    write(OUT / 'capture-manifest.json', json.dumps(manifest, indent=2))
    print(json.dumps(manifest, indent=2))
    if changed or missing or result.returncode:
        raise RuntimeError('Capture did not verify cleanly; see capture-manifest.json')


if __name__ == '__main__':
    main()
