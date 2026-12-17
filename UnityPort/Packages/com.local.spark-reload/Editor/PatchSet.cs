using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace SparkReload
{
    internal sealed class PatchSet
    {
        readonly Dictionary<FieldInfo, Delegate> active = new Dictionary<FieldInfo, Delegate>();
        internal int Count => active.Count;

        static string Operand(object value)
        {
            switch (value)
            {
                case null: return "";
                case Instruction i: return i.Offset.ToString();
                case Instruction[] jumps: return string.Join(",", jumps.Select(j => j.Offset));
                case VariableDefinition v: return v.Index.ToString();
                case ParameterDefinition p: return p.Index.ToString();
                case float f: return BitConverter.ToString(BitConverter.GetBytes(f));
                case double d: return BitConverter.ToString(BitConverter.GetBytes(d));
                case MemberReference r: return (r.DeclaringType ?? r as TypeReference)?.Scope + "|" + r.FullName;
                default: return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }

        static bool EqualBody(MethodDefinition a, MethodDefinition b)
        {
            if (!a.HasBody || !b.HasBody) return a.HasBody == b.HasBody;
            var x = a.Body;
            var y = b.Body;
            if (x.Instructions.Count != y.Instructions.Count ||
                !x.Variables.Select(v => Operand(v.VariableType)).SequenceEqual(y.Variables.Select(v => Operand(v.VariableType)))) return false;
            for (int j = 0; j < x.Instructions.Count; ++j)
            {
                var left = x.Instructions[j];
                var right = y.Instructions[j];
                if (left.OpCode != right.OpCode || Operand(left.Operand) != Operand(right.Operand)) return false;
            }
            return true;
        }

        static IEnumerable<string> Layout(ModuleDefinition module)
        {
            foreach (var t in module.GetTypes())
            {
                yield return t.FullName + "|" + t.Attributes + "|" + t.BaseType;
                foreach (var i in t.Interfaces) yield return i.InterfaceType.FullName;
                foreach (var f in t.Fields) yield return f.FullName + "|" + f.Attributes + "|" + f.Constant;
                foreach (var m in t.Methods)
                {
                    yield return m.FullName + "|" + m.Attributes + "|" + m.GenericParameters.Count;
                    foreach (var p in m.Parameters) yield return p.Name + "|" + p.Attributes + "|" + p.Constant;
                }
            }
        }

        internal void Apply(CompiledChange change)
        {
            var assembly = change.Live;
            using var before = ModuleDefinition.ReadModule(change.Original);
            using var after = ModuleDefinition.ReadModule(change.Edited);
            if (assembly.GetType("SparkReload.Generated.Build_" + before.Mvid.ToString("N")) == null)
                throw new InvalidOperationException("Stale compiler output. Stop Play and recompile.");
            if (!Layout(before).SequenceEqual(Layout(after)))
                throw new NotSupportedException("Type, field or signature changed. Stop Play to recompile.");

            var compiler = new MethodCompiler(assembly);
            var next = new Dictionary<FieldInfo, Delegate>();
            var methods = after.GetTypes().SelectMany(t => t.Methods).GetEnumerator();
            foreach (var old in before.GetTypes().SelectMany(t => t.Methods))
            {
                methods.MoveNext();
                var updated = methods.Current;
                if (EqualBody(old, updated)) continue;
                var type = assembly.GetType(old.DeclaringType.FullName.Replace('/', '+'));
                var field = type?.GetField("<SparkPatch>" + old.MetadataToken.ToInt32().ToString("X8"),
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null) throw new NotSupportedException("Stop Play to reload " + old.FullName);
                next.Add(field, compiler.Build(updated, field.FieldType));
            }

            // Stage every delegate first, including removals when a source edit is reverted.
            var previous = active.Where(kv => kv.Key.DeclaringType.Assembly == assembly).ToArray();
            var targets = previous.Select(kv => kv.Key).Union(next.Keys).ToArray();
            try
            {
                foreach (var field in targets)
                    field.SetValue(null, next.TryGetValue(field, out var value) ? value : null);
            }
            catch
            {
                foreach (var field in targets)
                    field.SetValue(null, active.TryGetValue(field, out var value) ? value : null);
                throw;
            }
            foreach (var kv in previous) active.Remove(kv.Key);
            foreach (var kv in next) active[kv.Key] = kv.Value;
        }

        internal void Reset()
        {
            foreach (var kv in active) kv.Key.SetValue(null, null);
            active.Clear();
        }
    }
}
