using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Mono.Cecil;

namespace SparkReload
{
    internal sealed class CompiledChange : IDisposable
    {
        internal readonly Assembly Live;
        internal readonly string Original, Edited;
        readonly string folder;

        internal CompiledChange(Assembly assembly, string editorData, string root, CancellationToken token)
        {
            Live = assembly;
            string name = assembly.GetName().Name;
            var artifacts = Path.Combine(root, "Library", "Bee", "artifacts");
            var rsp = Directory.EnumerateDirectories(artifacts, "*.dag")
                .Select(d => Path.Combine(d, name + ".rsp"))
                .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault(path => Matches(path, assembly));
            if (rsp == null) throw new InvalidOperationException("No matching Editor compile for " + name + ". Stop Play and recompile.");
            Original = Path.ChangeExtension(rsp, ".dll");
            folder = Path.Combine(root, "Library", "SparkReload", Guid.NewGuid().ToString("N"));
            Edited = Path.Combine(folder, name + ".dll");
            Directory.CreateDirectory(folder);
            try
            {
                var response = Path.Combine(folder, "reload.rsp");
                var lines = File.ReadAllLines(rsp).AsEnumerable();
                if (File.Exists(rsp + "2")) lines = lines.Concat(File.ReadAllLines(rsp + "2"));
                // Keep compiler input options; never overwrite Bee's dll, reference assembly or pdb.
                var input = lines.Select(s => s.Trim()).Where(Keep).ToList();
                input.Add("-out:\"" + Edited + "\"");
                File.WriteAllLines(response, input, new UTF8Encoding(false));
                RunCompiler(editorData, root, response, token);
            }
            catch { Dispose(); throw; }
        }

        static bool Matches(string response, Assembly live)
        {
            var path = Path.ChangeExtension(response, ".dll");
            if (!File.Exists(path)) return false;
            using var original = ModuleDefinition.ReadModule(path);
            return live.GetType("SparkReload.Generated.Build_" + original.Mvid.ToString("N")) != null;
        }

        static bool Keep(string line)
        {
            if (line.Length == 0 || line.StartsWith("#")) return false;
            if (line.StartsWith("@")) throw new NotSupportedException("Nested response files are unsupported.");
            string key = line.TrimStart('-', '/').Split(':')[0].ToLowerInvariant();
            switch (key)
            {
                case "out": case "refout": case "pdb": case "doc": case "errorlog":
                case "generatedfilesout": case "touchedfiles": case "refonly": return false;
                default: return true;
            }
        }

        static void RunCompiler(string data, string root, string response, CancellationToken token)
        {
            string exe = Path.Combine(data, "NetCoreRuntime", Path.DirectorySeparatorChar == '\\' ? "dotnet.exe" : "dotnet");
            string csc = Path.Combine(data, "DotNetSdkRoslyn", "csc.dll");
            if (!File.Exists(exe) || !File.Exists(csc)) throw new FileNotFoundException("Unity's bundled Roslyn compiler was not found.");
            using var process = new Process { StartInfo = new ProcessStartInfo {
                FileName = exe, Arguments = "\"" + csc + "\" /noconfig /nostdlib @\"" + response + "\"",
                UseShellExecute = false, WorkingDirectory = root, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8
            }};
            token.ThrowIfCancellationRequested();
            process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            var elapsed = Stopwatch.StartNew();
            while (!process.WaitForExit(100))
            {
                if (!token.IsCancellationRequested && elapsed.Elapsed.TotalSeconds < 60) continue;
                try { process.Kill(); process.WaitForExit(3000); } catch (InvalidOperationException) { }
                token.ThrowIfCancellationRequested();
                throw new TimeoutException("C# compilation exceeded 60 seconds.");
            }
            if (process.ExitCode != 0)
                throw new InvalidOperationException((output.Result + "\n" + errors.Result).Trim());
        }

        public void Dispose()
        {
            try
            {
                foreach (string path in new[] { Edited, Path.ChangeExtension(Edited, ".pdb"), Path.Combine(folder, "reload.rsp") })
                    if (File.Exists(path)) File.Delete(path);
                Directory.Delete(folder, false);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
