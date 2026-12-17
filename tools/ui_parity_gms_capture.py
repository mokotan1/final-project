"""Real GMS renders for UI parity; instrumentation is confined to an OS temp copy."""
from __future__ import annotations

import json
import re
import shutil
import subprocess
import tempfile
from pathlib import Path

from port_finish_gms_capture import ROOT, RUNTIME, DIRS, digest, write, append, add_gui_end

OUT = ROOT / 'docs/devlog/2026-11-06-ui-parity-fix/gms'


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'menu-motion-frames').mkdir(exist_ok=True)
    project = Path(tempfile.mkdtemp(prefix='ui-parity-gms-'))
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
    # Replace input/time expressions only in the external fixture. Ordinary Draw
    # and animation/press Step code execute in GameMaker, never in an imitation.
    for dirname in ('objects', 'scripts'):
        for path in (project / dirname).rglob('*.gml'):
            code = path.read_text(encoding='utf-8-sig')
            code = code.replace('cushion_foul_void_save.ini', fixture_save)
            code = code.replace('device_mouse_x_to_gui(0)', 'global.capture_mx').replace('device_mouse_y_to_gui(0)', 'global.capture_my')
            code = re.sub(r'\bmouse_x\b', 'global.capture_mx', code)
            code = re.sub(r'\bmouse_y\b', 'global.capture_my', code)
            code = code.replace('get_timer()', '(global.capture_age * 1000000 / 60)')
            code = re.sub(r'keyboard_check_pressed\(ord\([^)]*\)\)', 'false', code)
            code = re.sub(r'keyboard_check_pressed\([^)]*\)', 'false', code)
            code = code.replace('mouse_check_button_pressed(mb_left)', 'global.capture_click')
            code = code.replace('mouse_check_button(mb_left)', 'false').replace('mouse_check_button_released(mb_left)', 'false')
            write(path, code)
    options = project / 'options/windows/options_windows.yy'
    write(options, options.read_text(encoding='utf-8-sig').replace('"option_windows_disable_sandbox":false', '"option_windows_disable_sandbox":true'))
    capture = OUT.as_posix() + '/'
    write(project / 'objects/obj_story_intro/Create_0.gml', '''
global.language = 1; global.language_ready = true;
global.audio_volume_percent = 100; global.audio_volume_ready = true;
global.capture_age = -1; global.capture_stage = 0;
global.capture_mx = 0; global.capture_my = 0; global.capture_click = false;
window_set_size(1280,720); room_goto(rm_menu);
''')
    append(project / 'objects/obj_menu/Create_0.gml', '''
menu_view = 1; menu_input_lock = 0;
menu_selected_story = false; menu_selected_mode = GAME_MODE_ENDLESS;
''')
    step = project / 'objects/obj_menu/Step_0.gml'
    write(step, '''
global.capture_age += 1;
global.capture_mx = global.capture_age < 10 ? 0 : 885;
global.capture_my = global.capture_age < 10 ? 0 : 247;
global.capture_click = global.capture_age == 30;
if (global.capture_age == 30) menu_selected_story = true;
''' + step.read_text(encoding='utf-8-sig'))
    add_gui_end(project, 'obj_menu', f'''
// This Windows Runner's screen_save reads the previous completed backbuffer.
// Save one step later and label with the rendered frame, not the current Step.
if (global.capture_age >= 1 && global.capture_age <= 120) {{
 var _name = string_format(global.capture_age - 1,3,0);
 while (string_length(_name) < 3) _name = "0" + _name;
 _name = string_replace_all(_name," ","0");
 screen_save("{capture}menu-motion-frames/" + _name + ".png");
}}
if (global.capture_age < 120) show_debug_message("UI_PARITY_MENU " + json_stringify({{frame:global.capture_age, idle_tick:menu_idle_tick, talk_tick:menu_talk_tick, press_frames:ui_press_frames, selected_story:menu_selected_story, hovered_endless:menu_hover_endless, pointer_x:global.capture_mx, pointer_y:global.capture_my}}));
if (global.capture_age == 1) screen_save("{capture}mode-select-idle.png");
if (global.capture_age == 11) screen_save("{capture}mode-select-hover.png");
if (global.capture_age == 31) screen_save("{capture}mode-select-pressed.png");
if (global.capture_age == 37) screen_save("{capture}mode-select-selected.png");
if (global.capture_age == 120) {{
 global.story_intro_match = true; global.capture_stage = 1; global.capture_age = 0;
 global.capture_mx = 224; global.capture_my = 350; global.capture_click = false;
 room_goto(rm_story_ai_verify);
}}
''')
    append(project / 'objects/obj_story_versus_game/Create_0.gml', '''
// The fifty-round flag and the standard deterministic rack are independent
// presentation injections. Normal fifty-round startup would use a break rack.
global.story_intro_match = false; story_versus_spawn_layout(); global.story_intro_match = true;
global.story_break_pending = false; global.story_shot_is_break = false;
global.story_break_assign_dialogue_pending = false; global.story_break_followup_ai_pending = false;
global.story_completed_pairs = 0; global.story_player_score = 2400; global.story_ai_score = 1600;
global.story_turn = STORY_TURN_PLAYER; global.story_rule_dialogue_index = 3;
global.story_dialogue_timer = 0; global.story_reaction_timer = 0;
global.story_turn_banner_pending = false; global.story_turn_banner_timer = 0;
global.story_match_over = false;
''')
    write(project / 'objects/obj_story_versus_game/Step_0.gml', 'exit;\n')
    write(project / 'objects/obj_ui/Step_0.gml', 'exit;\n')
    write(project / 'objects/obj_cue/Step_0.gml', '''
player = instance_find(obj_ball_player,0);
aim_direction = point_direction(global.capture_mx,global.capture_my,player.x,player.y);
''')
    append(project / 'objects/obj_game/Create_0.gml', '''
global.place_mode = false; global.place_from_item = false;
global.inventory = [1,2,3]; global.score = 2400; global.best_score = 1005370;
application_destroy_all_balls();
story_versus_spawn_ball_at("obj_ball_player",380,350);
story_versus_spawn_ball_at("obj_ball_target",640,260);
story_versus_spawn_ball_at("obj_ball_foul",520,480);
story_versus_spawn_ball_at("obj_ball_foul",760,480);
global.foul_count = 2;
''')
    write(project / 'objects/obj_game/Step_0.gml', 'exit;\n')
    add_gui_end(project, 'obj_ui', f'''
global.capture_age += 1;
if (global.capture_stage == 1) {{
 if (global.capture_age == 10) {{ screen_save("{capture}story-hud-idle.png"); show_debug_message("UI_PARITY_CAPTURE story-hud-idle"); }}
 if (global.capture_age == 20) {{ with(obj_cue) {{ dragging = true; drag_power = 11.7; power_normalized = 0.65; }} }}
 if (global.capture_age == 30) {{ screen_save("{capture}story-hud-dragging.png"); show_debug_message("UI_PARITY_CAPTURE story-hud-dragging"); }}
 if (global.capture_age == 40) {{
  with(obj_cue) {{ dragging = false; drag_power = 0; power_normalized = 0; }}
  global.story_dialogue_id = "RULE-01"; global.story_dialogue_text = story_versus_fifty_round_rule_dialogue(0); global.story_dialogue_timer = 240;
 }}
 if (global.capture_age == 50) {{ screen_save("{capture}story-hud-dialogue.png"); show_debug_message("UI_PARITY_CAPTURE story-hud-dialogue"); }}
 if (global.capture_age == 60) {{ global.story_intro_match = false; global.story_dialogue_timer = 0; }}
 if (global.capture_age == 70) {{ screen_save("{capture}story-verify.png"); show_debug_message("UI_PARITY_CAPTURE story-verify"); }}
 if (global.capture_age == 80) {{ global.story_versus_active = false; global.story_intro_match = false; global.game_mode = GAME_MODE_ENDLESS; global.capture_stage = 2; global.capture_age = 0; room_goto(rm_game); }}
}} else if (global.capture_stage == 2) {{
 if (global.capture_age == 10) {{ screen_save("{capture}inventory.png"); show_debug_message("UI_PARITY_CAPTURE inventory"); }}
 if (global.capture_age == 20) global.game_settings_open = true;
 if (global.capture_age == 30) {{ screen_save("{capture}settings.png"); show_debug_message("UI_PARITY_CAPTURE settings"); }}
 if (global.capture_age == 40) game_end();
}}
''')
    igor = RUNTIME / 'bin/igor/windows/x64/Igor.exe'
    command = [str(igor), f'--runtimePath={RUNTIME}', f'--project={project / "final_project.yyp"}', '--runtime=VM', f'--cache={project / "cache"}', f'--temp={project / "temp"}', f'--of={project / "ui_parity_capture.win"}', 'windows', 'Compile']
    compiled = subprocess.run(command, cwd=project, capture_output=True, text=True, encoding='utf-8', errors='replace')
    write(OUT / 'compile.log', compiled.stdout + compiled.stderr)
    if compiled.returncode:
        raise RuntimeError(f'Igor exited {compiled.returncode}; see compile.log')
    game = Path(re.findall(r'Saving IFF file\.\.\.\s*(.+)', compiled.stdout)[-1].strip())
    with (OUT / 'runner.log').open('w', encoding='utf-8') as log:
        result = subprocess.run([str(RUNTIME / 'windows/x64/Runner.exe'), '-game', str(game)], cwd=game.parent, stdout=log, stderr=log, timeout=90)
    states = []
    for line in (OUT / 'runner.log').read_text(encoding='utf-8').splitlines():
        if 'UI_PARITY_MENU ' in line:
            states.append(json.loads(line.split('UI_PARITY_MENU ',1)[1]))
    write(OUT / 'menu-motion-states.json', json.dumps(states, indent=2))
    ffmpeg = shutil.which('ffmpeg')
    if ffmpeg:
        subprocess.run([ffmpeg, '-y', '-framerate', '60', '-i', str(OUT/'menu-motion-frames/%03d.png'), '-c:v', 'libx264', '-pix_fmt', 'yuv420p', str(OUT/'menu-motion.mp4')], check=True, capture_output=True)
    names = ['mode-select-idle','mode-select-hover','mode-select-pressed','mode-select-selected','story-hud-idle','story-hud-dragging','story-hud-dialogue','story-verify','inventory','settings']
    changed = [name for name,value in original.items() if digest(ROOT/name) != value]
    missing = [name for name in names if not (OUT/f'{name}.png').exists()]
    manifest = {'external_project':str(project), 'game':str(game), 'runtime':str(RUNTIME), 'source_file_count':len(original), 'source_changed':changed, 'original_hashes':original, 'fixture_save_filename':fixture_save, 'runner_exit':result.returncode, 'missing':missing, 'frame_count':len(states), 'fixed_fps':60, 'screenshots':{name:digest(OUT/f'{name}.png') for name in names if name not in missing}, 'fixture':{'language':1,'client':[1280,720],'story_intro_match':True,'standard_layout_injected':True,'player_score':2400,'ai_score':1600,'break_pending':False,'completed_pairs':0,'turn':'player','story_pointer':[224,350],'drag_power':11.7,'max_power':18,'power_normalized':0.65,'aim_direction':0,'balls':[['player',380,350],['ai',900,350],['target',640,260],['foul',520,480],['foul',760,480]],'menu_hover_pointer':[885,247],'menu_initial_selected':'Endless','menu_click_frame':30,'menu_selection_commits_frame':36,'inventory':[1,2,3],'endless_best':1005370}}
    write(OUT/'capture-manifest.json',json.dumps(manifest,indent=2))
    print(json.dumps({key:value for key,value in manifest.items() if key!='original_hashes'},indent=2))
    if changed or missing or result.returncode or len(states)!=120:
        raise RuntimeError('Capture verification failed; see capture-manifest.json')


if __name__ == '__main__':
    main()
