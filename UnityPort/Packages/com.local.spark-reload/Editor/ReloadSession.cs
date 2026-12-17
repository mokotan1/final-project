using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using Assembly = System.Reflection.Assembly;

namespace SparkReload
{
    [InitializeOnLoad]
    internal static class ReloadSession
    {
        const string Menu = "Tools/Spark Reload/";
        const string Toggle = Menu + "Enable in Play Mode";
        const string Tag = "[Spark Reload] ";
        static readonly string Preference = "SparkReload.Enabled." + Application.dataPath;
        static readonly PatchSet Patches = new PatchSet();
        static readonly Dictionary<string, Assembly> Sources = new Dictionary<string, Assembly>(
            Application.platform == RuntimePlatform.WindowsEditor ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        static readonly HashSet<Assembly> Pending = new HashSet<Assembly>();
        static ConcurrentQueue<string> changes;
        static FileSystemWatcher watcher;
        static CancellationTokenSource lifetime;
        static Task<CompiledChange> job;
        static Assembly compiling;
        static double due;
        static bool held, refresh;
        static string last = "Idle";
        static bool Enabled => EditorPrefs.GetBool(Preference, true);

        static ReloadSession()
        {
            EditorApplication.playModeStateChanged += State;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
        }

        [MenuItem(Toggle)]
        static void Switch()
        {
            EditorPrefs.SetBool(Preference, !Enabled);
            if (!Enabled) { Stop(); Refresh(); }
            else if (EditorApplication.isPlaying) Start();
        }

        [MenuItem(Toggle, true)]
        static bool Check() { UnityEditor.Menu.SetChecked(Toggle, Enabled); return true; }

        [MenuItem(Menu + "Status")]
        static void Status() => Debug.Log(Tag + (Enabled ? "Enabled" : "Disabled") + " | " +
            Sources.Count + " files | " + Patches.Count + " live methods | " + last);

        [MenuItem(Menu + "Reapply Changes")]
        static void Retry()
        {
            foreach (var a in Sources.Values) Pending.Add(a);
            due = 0;
        }

        [MenuItem(Menu + "Reapply Changes", true)]
        static bool CanRetry() => held;

        [MenuItem(Menu + "Reset Live Methods")]
        static void Reset()
        {
            Pending.Clear();
            CancelJob();
            Patches.Reset();
            last = "Original methods restored. Source files unchanged.";
            Debug.Log(Tag + last);
        }

        [MenuItem(Menu + "Reset Live Methods", true)]
        static bool CanReset() => held && (job != null || Patches.Count > 0);

        static void State(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && Enabled) Start();
            if (state == PlayModeStateChange.ExitingPlayMode) Stop();
            if (state == PlayModeStateChange.EnteredEditMode) { Stop(); Refresh(); }
        }

        static void Refresh()
        {
            if (!refresh) return;
            refresh = false;
            EditorApplication.delayCall += () => { if (!held) AssetDatabase.Refresh(); };
        }

        static void Start()
        {
            if (held) return;
            try
            {
                foreach (var info in CompilationPipeline.GetAssemblies(AssembliesType.Editor))
                {
                    if ((info.flags & AssemblyFlags.EditorAssembly) != 0) continue;
                    var files = info.sourceFiles.Where(f => f.Replace('\\', '/').StartsWith("Assets/")).ToArray();
                    if (files.Length == 0) continue;
                    var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == info.name);
                    if (asm == null) continue;
                    foreach (string file in files) Sources[Path.GetFullPath(file)] = asm;
                }
                if (Sources.Count == 0) return;
                var queue = changes = new ConcurrentQueue<string>();
                watcher = new FileSystemWatcher(Application.dataPath, "*.cs") {
                    IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
                };
                watcher.Created += (_, e) => queue.Enqueue(e.FullPath);
                watcher.Changed += (_, e) => queue.Enqueue(e.FullPath);
                watcher.Deleted += (_, e) => queue.Enqueue(e.FullPath);
                watcher.Renamed += (_, e) => { queue.Enqueue(e.OldFullPath); queue.Enqueue(e.FullPath); };
                watcher.Error += (_, __) => queue.Enqueue("");
                watcher.EnableRaisingEvents = true;
                AssetDatabase.DisallowAutoRefresh();
                held = true;
                EditorApplication.update += Tick;
                last = "Watching " + Sources.Count + " files";
                Debug.Log(Tag + last);
            }
            catch (Exception e) { Stop(); Debug.LogWarning(Tag + e.Message); }
        }

        static void CancelJob()
        {
            if (job == null) return;
            lifetime.Cancel();
            var source = lifetime;
            job.ContinueWith(t => {
                if (t.Status == TaskStatus.RanToCompletion) t.Result.Dispose();
                else if (t.IsFaulted) _ = t.Exception;
                source.Dispose();
            }, TaskScheduler.Default);
            job = null;
            lifetime = null;
        }

        static void Stop()
        {
            EditorApplication.update -= Tick;
            try
            {
                watcher?.Dispose();
                watcher = null;
                CancelJob();
                Patches.Reset();
                Sources.Clear();
                Pending.Clear();
                last = "Idle";
            }
            finally
            {
                if (held)
                {
                    held = false;
                    refresh = true;
                    AssetDatabase.AllowAutoRefresh();
                }
            }
        }

        static void Tick()
        {
            while (changes.TryDequeue(out string path))
            {
                if (path.Length == 0) { Retry(); Debug.LogWarning(Tag + "Watcher interrupted. Rescanning."); }
                else if (Sources.TryGetValue(path, out var asm)) Pending.Add(asm);
                else if (File.Exists(path)) Debug.LogWarning(Tag + "New or Editor script. Stop Play to compile " + path);
                due = EditorApplication.timeSinceStartup + 0.35;
            }
            if (job != null)
            {
                if (!job.IsCompleted) return;
                var done = job;
                job = null;
                lifetime.Dispose();
                lifetime = null;
                try
                {
                    using var change = done.GetAwaiter().GetResult();
                    if (Pending.Contains(compiling)) return;
                    Patches.Apply(change);
                    last = compiling.GetName().Name + " applied. " + Patches.Count + " live methods.";
                    Debug.Log(Tag + last);
                }
                catch (Exception e)
                {
                    last = "Kept previous methods. " + e.Message;
                    Debug.LogWarning(Tag + last);
                }
            }
            if (Pending.Count == 0 || EditorApplication.timeSinceStartup < due || EditorApplication.isCompiling) return;
            var target = compiling = Pending.First();
            Pending.Remove(target);
            var data = EditorApplication.applicationContentsPath;
            var root = Directory.GetParent(Application.dataPath).FullName;
            lifetime = new CancellationTokenSource();
            var token = lifetime.Token;
            last = "Compiling " + target.GetName().Name;
            job = Task.Run(() => new CompiledChange(target, data, root, token), token);
        }
    }
}
