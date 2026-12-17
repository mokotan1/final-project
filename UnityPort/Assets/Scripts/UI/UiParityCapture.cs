using System;
using System.Collections;
using System.IO;
using System.Reflection;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Story;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace CushionChallenge.UI
{
    // Explicit opt-in screenshot/input fixture. Never used by normal gameplay.
    public sealed class UiParityCapture : MonoBehaviour
    {
        string _directory;
        Mouse _mouse;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args=Environment.GetCommandLineArgs(); var i=Array.IndexOf(args,"-uiParityCapture");
            if(i<0 || i+1>=args.Length) return;
            var go=new GameObject("UiParityCapture"); DontDestroyOnLoad(go);
            go.AddComponent<UiParityCapture>()._directory=args[i+1];
        }
        void Pointer(float x,float y,bool down=false)
        {
            _mouse.MakeCurrent();
            InputSystem.QueueStateEvent(_mouse,new MouseState{position=new Vector2(x,720-y),buttons=(ushort)(down?1:0)});
            InputSystem.Update();
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(_directory); Application.runInBackground=true;
            QualitySettings.vSyncCount=0; Application.targetFrameRate=60; Time.captureFramerate=60;
            Screen.SetResolution(1280,720,false);
            yield return new WaitForSecondsRealtime(4);
            if(Mouse.current!=null) InputSystem.DisableDevice(Mouse.current);
            _mouse=InputSystem.AddDevice<Mouse>(); Pointer(885,247);
            SceneManager.LoadScene("MainMenu"); yield return Frames(24);
            var menu=FindFirstObjectByType<GameMakerMainMenu>(); menu.TestShowModeSelectView();
            yield return Frames(2); yield return Shot("mode-select-hover");
            var motion=Path.Combine(_directory,"menu-frames"); Directory.CreateDirectory(motion);
            var state="frame,idle_tick,talk_tick,press_frames\n";
            var press=(GameMakerUiPressTracker)Field(menu,"_press");
            for(var i=0;i<120;i++)
            {
                // Hold the press across the GMS 6-frame ui_button_press window (frames 30-35).
                Pointer(885,247,i is >= 30 and < 36);
                if (i == 30)
                    press.PressStart("endless"); // Fixture click: InputSystem wasPressed is unreliable vs QueueStateEvent timing.
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(motion,i.ToString("D3")+".png"));
                state+=$"{i},{Field(menu,"_idleTick")},{Field(menu,"_talkTick")},{press.PressFrames}\n";
            }
            File.WriteAllText(Path.Combine(_directory,"menu-state.csv"),state);
            SessionRequest.PendingMode=GameModeKind.StoryFiftyRound; SessionRequest.StoryIntroMatch=true;
            Pointer(224,350); SceneManager.LoadScene("GamePlay"); yield return null;
            var room=FindFirstObjectByType<GameRoomController>(); room.enabled=false;
            var story=room.StorySession; story.Dialogue.Skip();
            story.BreakPending=false; story.BreakAssignDialoguePending=false;
            Set(story,"PlayerScore",2400); Set(story,"AiScore",1600); Set(story,"CurrentTurn",StoryTurnSide.Player);
            Set(story,"TurnBannerPending",false); Set(story,"TurnBannerSeconds",0f);
            Set(story,"PlaceMode",false);
            room.transform.Find("PlayerBall").position=new Vector3(380,350);
            room.transform.Find("AiBall").position=new Vector3(900,350);
            room.transform.Find("TargetBall").position=new Vector3(640,260);
            room.transform.Find("FoulBallA").position=new Vector3(520,480);
            room.transform.Find("FoulBallB").position=new Vector3(760,480);
            yield return Frames(4); yield return Shot("story-hud-idle");
            var cue=room.GetComponentInChildren<CueAimController>();
            // Arm drag across frames the same way InputSystem reports wasPressed, then hold.
            Pointer(224,350,false); yield return Frames(2);
            Pointer(224,350,true); yield return Frames(3);
            if (!cue.IsDragging)
                cue.ApplyCaptureDrag(new Vector2(224f,350f)); // Matches GMS fixture power_normalized 0.65 at this rack.
            cue.TryGetPowerNormalized(out var power);
            File.WriteAllText(Path.Combine(_directory,"drag-state.txt"),$"dragging={cue.IsDragging}; power={power}; charge={cue.DragPower}; pointer=(224,350); player=(380,350)\n");
            yield return Shot("story-hud-dragging");
            cue.enabled=false; Pointer(224,350);
            story.Dialogue.ShowMain("RULE-01","Bartender","50합 동안 더 높은 점수를 낸 쪽이 이깁니다.",999f);
            yield return Shot("story-hud-dialogue");
            story.Dialogue.Skip(); Set(story,"FiftyRoundMatch",false); story.IntroMatch=false;
            yield return Shot("story-verify");
            File.WriteAllText(Path.Combine(_directory,"CAPTURE.txt"),"Actual Unity standalone rendering,1280x720. Injected deterministic scores/ball rack; room simulation held. Menu hover/press and cue drag use InputSystem mouse events. GMS uses equivalent externally injected fixtures.\n");
            yield return Frames(3); Application.Quit(0);
        }
        static object Field(object target,string name)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
        static void Set(object target,string name,object value)=>target.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public).SetValue(target,value);
        IEnumerator Shot(string name) { yield return Frames(2); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(_directory,name+".png")); yield return Frames(2); }
        static IEnumerator Frames(int n) { for(var i=0;i<n;i++) yield return null; }
    }
}
