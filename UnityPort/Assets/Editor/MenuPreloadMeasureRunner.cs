#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using CushionChallenge.Bootstrap;
using CushionChallenge.Core;
using CushionChallenge.Gameplay;
using CushionChallenge.Physics;
using CushionChallenge.Rules;
using CushionChallenge.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace CushionChallenge.Editor
{
    /// <summary>
    /// Fresh Play: MainMenu preload frame times, then Endless first-cushion injection.
    /// Writes JSON under C:\Users\user\menu-preload\measurements\ (outside the git repo).
    /// </summary>
    public static class MenuPreloadMeasureRunner
    {
        const string OutDir = @"C:\Users\user\menu-preload\measurements";
        const string PendingKey = "MenuPreload.MeasurePending";
        const string ExitKey = "MenuPreload.MeasureExitCode";
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

        [InitializeOnLoadMethod]
        static void Boot()
        {
            EditorApplication.playModeStateChanged -= OnPlayMode;
            EditorApplication.playModeStateChanged += OnPlayMode;

            // Survive the play-mode domain reload: delayCall after isPlaying=false is often dropped.
            var exitCode = SessionState.GetInt(ExitKey, int.MinValue);
            if (exitCode != int.MinValue && !EditorApplication.isPlaying)
            {
                SessionState.EraseInt(ExitKey);
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
                return;
            }

            if (SessionState.GetBool(PendingKey, false) && !EditorApplication.isPlaying)
                EditorApplication.delayCall += () => EditorApplication.update += WaitReadyThenPlay;
        }

        static void RequestExit(int code)
        {
            SessionState.SetInt(ExitKey, code);
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            else
                EditorApplication.delayCall += () => EditorApplication.Exit(code);
        }

        [MenuItem("CushionChallenge/Menu Preload/Measure Fresh Play (menu + first cushion)")]
        public static void MeasureFreshPlay()
        {
            Directory.CreateDirectory(OutDir);
            File.WriteAllText(Path.Combine(OutDir, "measure-started.txt"), DateTime.Now.ToString("O"));
            SessionState.SetBool(PendingKey, true);
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            EditorApplication.update += WaitReadyThenPlay;
        }

        static void WaitReadyThenPlay()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            EditorApplication.update -= WaitReadyThenPlay;
            if (!SessionState.GetBool(PendingKey, false))
                return;
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            }
            catch (Exception ex)
            {
                File.WriteAllText(Path.Combine(OutDir, "cushion-after-error.txt"), ex.ToString());
                SessionState.SetBool(PendingKey, false);
                EditorApplication.Exit(1);
                return;
            }

            EditorApplication.isPlaying = true;
        }

        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode)
                return;
            if (!SessionState.GetBool(PendingKey, false))
                return;
            SessionState.SetBool(PendingKey, false);
            var go = new GameObject("MenuPreloadMeasureHost");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<MeasureHost>().Begin();
        }

        sealed class MeasureHost : MonoBehaviour
        {
            public void Begin() => StartCoroutine(Run());

            IEnumerator Run()
            {
                Application.targetFrameRate = 60;
                MenuPreload.EnsureStarted();

                var menuFrames = new List<object>();
                var prev = Stopwatch.GetTimestamp();
                var wall = Stopwatch.StartNew();
                double maxInterval = 0;
                double sumInterval = 0;
                while (!MenuPreload.IsComplete && menuFrames.Count < 600)
                {
                    yield return null;
                    var now = Stopwatch.GetTimestamp();
                    var interval = (now - prev) * 1000.0 / Stopwatch.Frequency;
                    prev = now;
                    if (interval > maxInterval) maxInterval = interval;
                    sumInterval += interval;
                    menuFrames.Add(new
                    {
                        index = menuFrames.Count,
                        frame = Time.frameCount,
                        intervalMs = interval,
                        complete = MenuPreload.IsComplete
                    });
                }

                for (var i = 0; i < 30; i++)
                {
                    yield return null;
                    var now = Stopwatch.GetTimestamp();
                    var interval = (now - prev) * 1000.0 / Stopwatch.Frequency;
                    prev = now;
                    if (interval > maxInterval) maxInterval = interval;
                    sumInterval += interval;
                    menuFrames.Add(new
                    {
                        index = menuFrames.Count,
                        frame = Time.frameCount,
                        intervalMs = interval,
                        complete = MenuPreload.IsComplete
                    });
                }

                wall.Stop();
                var menuSummary = new Dictionary<string, object>
                {
                    ["kind"] = "menu_preload_frame_intervals",
                    ["preloadComplete"] = MenuPreload.IsComplete,
                    ["wallSeconds"] = wall.Elapsed.TotalSeconds,
                    ["menuPreloadLastWallSeconds"] = MenuPreload.LastPreloadWallSeconds,
                    ["maxStepMs"] = MenuPreload.LastMaxStepMs,
                    ["maxIntervalMs"] = maxInterval,
                    ["avgIntervalMs"] = menuFrames.Count == 0 ? 0 : sumInterval / menuFrames.Count,
                    ["frameCount"] = menuFrames.Count,
                    ["cachedClips"] = PortAudio.CachedClipCount,
                    ["stutterNear26ms"] = maxInterval >= 24.0
                };
                File.WriteAllText(Path.Combine(OutDir, "menu-preload-frames.json"),
                    SimpleJson.Serialize(new Dictionary<string, object>
                    {
                        ["summary"] = menuSummary,
                        ["frames"] = menuFrames
                    }));

                SessionRequest.PendingMode = GameModeKind.Endless;
                SceneManager.LoadScene(PortScenes.GamePlay);
                yield return null;
                yield return null;

                var room = FindFirstObjectByType<GameRoomController>();
                if (room == null)
                {
                    File.WriteAllText(Path.Combine(OutDir, "cushion-after-error.txt"), "GameRoomController missing");
                    RequestExit(2);
                    yield break;
                }

                var ui = room.GetComponent<GameMakerGameplayUi>();
                var hud = room.GetComponent<GameMakerGameplayHud>();
                var world = FindFirstObjectByType<BilliardPhysicsWorld>();
                var cue = room.GetComponentInChildren<CueAimController>();
                var player = room.transform.Find("PlayerBall").GetComponent<BilliardBallMotor>();
                var rules = room.EndlessRules;
                var drawHud = (Action)Delegate.CreateDelegate(typeof(Action), hud,
                    hud.GetType().GetMethod("LateUpdate", Flags)!);

                var oldHud = hud.enabled;
                var oldUi = ui.enabled;
                var oldCue = cue != null && cue.enabled;
                var oldWorld = world != null && world.enabled;
                var oldRoom = room.enabled;
                room.enabled = false;
                ui.enabled = false;
                hud.enabled = false;
                if (world != null) world.enabled = false;
                if (cue != null) cue.enabled = false;

                foreach (var ball in FindObjectsByType<BilliardBallMotor>(FindObjectsSortMode.None))
                    ball.Stop();

                var motors = new[] { player };
                var noSegments = Array.Empty<TableCushionSegment>();
                typeof(EndlessRulesEngine).GetProperty("PlaceMode")!.SetValue(rules, false);
                rules.TryBeginShot();
                ui.Fx.ClearShotFx();
                room.GetType().GetField("_cushionsThisShot", Flags)!.SetValue(room, 0);

                double handlerMs = 0;
                long handlerAlloc = 0;
                double Millis(long start) =>
                    (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

                var originalContact = player.OnClothCushionContact;
                player.OnClothCushionContact = m =>
                {
                    var a = GC.GetAllocatedBytesForCurrentThread();
                    var t = Stopwatch.GetTimestamp();
                    originalContact?.Invoke(m);
                    handlerMs = Millis(t);
                    handlerAlloc = GC.GetAllocatedBytesForCurrentThread() - a;
                };

                var fontEvents = 0;
                Action<Font> fontCallback = _ => fontEvents++;
                Font.textureRebuilt += fontCallback;

                var data = new List<object>();
                Dictionary<string, object> hitRow = null;
                CushionHitPresentation.PlayShotSfx();
                var previousStart = Stopwatch.GetTimestamp();
                try
                {
                    for (var i = 0; i < 90; i++)
                    {
                        yield return null;
                        var frameStart = Stopwatch.GetTimestamp();
                        var interval = (frameStart - previousStart) * 1000.0 / Stopwatch.Frequency;
                        previousStart = frameStart;
                        var fontBefore = fontEvents;
                        var hit = "";
                        double physicsMs = 0;
                        handlerMs = 0;
                        handlerAlloc = 0;
                        ui.Fx.Tick(1f / 60f);

                        if (i == 30)
                        {
                            hit = "shot1_hit1_after_preload";
                            player.transform.position = new Vector3(225f, 360f, 0f);
                            player.Shoot(Vector2.left, 8f);
                            var p = Stopwatch.GetTimestamp();
                            BilliardLivePhysics.StepWorld(motors, noSegments);
                            physicsMs = Millis(p);
                            player.Stop();
                        }

                        var tHud = Stopwatch.GetTimestamp();
                        drawHud();
                        var hudMs = Millis(tHud);
                        tHud = Stopwatch.GetTimestamp();
                        Canvas.ForceUpdateCanvases();
                        var canvasMs = Millis(tHud);
                        yield return new WaitForEndOfFrame();
                        var toEndOfFrameMs = Millis(frameStart);
                        var row = new Dictionary<string, object>
                        {
                            ["index"] = i,
                            ["frame"] = Time.frameCount,
                            ["hit"] = hit,
                            ["intervalMs"] = interval,
                            ["physicsMs"] = physicsMs,
                            ["handlerMs"] = handlerMs,
                            ["handlerAlloc"] = handlerAlloc,
                            ["hudMs"] = hudMs,
                            ["canvasMs"] = canvasMs,
                            ["toEndOfFrameMs"] = toEndOfFrameMs,
                            ["fontTextureRebuilds"] = fontEvents - fontBefore,
                            ["count"] = rules.ShotCushionCount,
                            ["fx"] = ui.Fx.CushionFx.Count,
                            ["preloadComplete"] = MenuPreload.IsComplete,
                            ["cachedClips"] = PortAudio.CachedClipCount
                        };
                        data.Add(row);
                        if (hit != "")
                            hitRow = row;
                    }
                }
                finally
                {
                    Font.textureRebuilt -= fontCallback;
                    player.OnClothCushionContact = originalContact;
                    ui.Fx.ClearShotFx();
                    player.Stop();
                    hud.enabled = oldHud;
                    ui.enabled = oldUi;
                    if (cue != null) cue.enabled = oldCue;
                    room.enabled = oldRoom;
                    if (world != null) world.enabled = oldWorld;
                }

                var afterSummary = new Dictionary<string, object>
                {
                    ["kind"] = "first_cushion_after_menu_preload",
                    ["baselinePriorColdHandlerMs"] = 22.15,
                    ["baselinePriorColdIntervalMs"] = 26.13,
                    ["baselinePriorWarmHandlerMs"] = 1.50,
                    ["hit"] = hitRow,
                    ["menu"] = menuSummary,
                    ["note"] =
                        "Fresh Editor Play after menu preload. Deterministic injected rail contact. Prior cold baseline from first-cushion-hitch investigation."
                };
                File.WriteAllText(Path.Combine(OutDir, "cushion-after-preload.json"),
                    SimpleJson.Serialize(new Dictionary<string, object>
                    {
                        ["summary"] = afterSummary,
                        ["data"] = data
                    }));
                WriteCsv(menuSummary, hitRow);
                File.WriteAllText(Path.Combine(OutDir, "measurement-complete.txt"), DateTime.Now.ToString("O"));
                Debug.Log("MenuPreloadMeasureRunner complete -> " + OutDir);
                RequestExit(0);
            }

            static void WriteCsv(Dictionary<string, object> menuSummary, Dictionary<string, object> hitRow)
            {
                double H(Dictionary<string, object> row, string name)
                {
                    if (row == null || !row.TryGetValue(name, out var v) || v == null)
                        return -1;
                    return Convert.ToDouble(v);
                }

                var lines = new List<string>
                {
                    "metric,value,notes",
                    "before_cold_handler_ms,22.15,prior first-cushion-hitch cold Play",
                    "before_cold_interval_ms,26.13,prior first-cushion-hitch cold Play",
                    "before_warm_handler_ms,1.50,prior fresh-profiled Play",
                    $"after_handler_ms,{H(hitRow, "handlerMs")},fresh Play after menu preload",
                    $"after_interval_ms,{H(hitRow, "intervalMs")},fresh Play after menu preload",
                    $"after_to_end_of_frame_ms,{H(hitRow, "toEndOfFrameMs")},",
                    $"after_font_rebuilds,{H(hitRow, "fontTextureRebuilds")},",
                    $"menu_max_interval_ms,{H(menuSummary, "maxIntervalMs")},",
                    $"menu_avg_interval_ms,{H(menuSummary, "avgIntervalMs")},",
                    $"menu_wall_seconds,{H(menuSummary, "wallSeconds")},",
                    $"menu_stutter_near_26ms,{(H(menuSummary, "stutterNear26ms") > 0.5 ? 1 : 0)},"
                };
                File.WriteAllText(Path.Combine(OutDir, "measurement-summary.csv"), string.Join("\n", lines) + "\n");
            }
        }

        static class SimpleJson
        {
            public static string Serialize(object value) => Write(value);

            static string Write(object value)
            {
                if (value == null) return "null";
                switch (value)
                {
                    case string s: return "\"" + Escape(s) + "\"";
                    case bool b: return b ? "true" : "false";
                    case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!;
                    case IDictionary dict:
                    {
                        var parts = new List<string>();
                        foreach (DictionaryEntry e in dict)
                            parts.Add("\"" + Escape(Convert.ToString(e.Key)!) + "\":" + Write(e.Value));
                        return "{" + string.Join(",", parts) + "}";
                    }
                    case IEnumerable enumerable when value is not string:
                    {
                        var parts = new List<string>();
                        foreach (var item in enumerable)
                            parts.Add(Write(item));
                        return "[" + string.Join(",", parts) + "]";
                    }
                    default:
                    {
                        var props = value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public);
                        var parts = new List<string>();
                        foreach (var p in props)
                        {
                            object v;
                            try { v = p.GetValue(value); }
                            catch { continue; }
                            parts.Add("\"" + Escape(p.Name) + "\":" + Write(v));
                        }
                        return "{" + string.Join(",", parts) + "}";
                    }
                }
            }

            static string Escape(string s) =>
                s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
        }
    }
}
#endif
