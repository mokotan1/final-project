using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Mono.Cecil;
using Mono.Cecil.Cil;
using OpCode = System.Reflection.Emit.OpCode;
using OpCodes = System.Reflection.Emit.OpCodes;

using Assembly = System.Reflection.Assembly;

namespace SparkReload
{
    // Re-emit the new IL against the existing types. Never load a second copy
    // of a gameplay assembly into Unity's domain.
    internal sealed class MethodCompiler
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                 BindingFlags.Static | BindingFlags.DeclaredOnly;
        static readonly Dictionary<short, OpCode> Codes = typeof(OpCodes).GetFields()
            .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null))
            .GroupBy(op => op.Value).ToDictionary(g => g.Key, g => g.First());
        readonly Assembly live;
        readonly Dictionary<string, Assembly> assemblies = new Dictionary<string, Assembly>();

        internal MethodCompiler(Assembly live)
        {
            this.live = live;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                if (!asm.IsDynamic) assemblies[asm.GetName().Name] = asm;
            assemblies[live.GetName().Name] = live;
        }

        Type Resolve(TypeReference t, Type[] owner = null, Type[] method = null)
        {
            if (t is GenericParameter gp)
                return (gp.Type == GenericParameterType.Method ? method : owner)[gp.Position];
            if (t is GenericInstanceType g)
                return Resolve(g.ElementType).MakeGenericType(g.GenericArguments.Select(a => Resolve(a, owner, method)).ToArray());
            if (t is ArrayType a)
            {
                var element = Resolve(a.ElementType, owner, method);
                return a.IsVector ? element.MakeArrayType() : element.MakeArrayType(a.Rank);
            }
            if (t is ByReferenceType br) return Resolve(br.ElementType, owner, method).MakeByRefType();
            if (t is OptionalModifierType opt) return Resolve(opt.ElementType, owner, method);
            if (t is RequiredModifierType req) return Resolve(req.ElementType, owner, method);
            if (t is TypeSpecification) throw new NotSupportedException(t.FullName);
            var name = t.FullName.Replace('/', '+');
            var assembly = t.Scope is ModuleDefinition ? live :
                assemblies.TryGetValue(t.Scope.Name, out var found) ? found : Assembly.Load(t.Scope.Name);
            return assembly.GetType(name, true);
        }

        MethodBase FindMethod(MethodReference r)
        {
            var owner = Resolve(r.DeclaringType);
            var typeArgs = owner.GetGenericArguments();
            var args = r is GenericInstanceMethod inst ?
                inst.GenericArguments.Select(x => Resolve(x)).ToArray() : Type.EmptyTypes;
            var parameters = r.Parameters.Select(x => Resolve(x.ParameterType, typeArgs, args)).ToArray();
            var result = Resolve(r.ReturnType, typeArgs, args);
            IEnumerable<MethodBase> candidates = r.Name == ".ctor" ? owner.GetConstructors(All).Cast<MethodBase>() :
                owner.GetMethods(All).Where(m => m.Name == r.Name);
            foreach (var candidate in candidates)
            {
                if (candidate.IsStatic == r.HasThis || candidate.GetParameters().Length != parameters.Length) continue;
                MethodBase selected = candidate;
                if (candidate is MethodInfo mi)
                {
                    if (mi.GetGenericArguments().Length != args.Length) continue;
                    if (args.Length != 0)
                    {
                        try { mi = mi.MakeGenericMethod(args); }
                        catch (ArgumentException) { continue; }
                    }
                    if (mi.ReturnType != result) continue;
                    selected = mi;
                }
                if (selected.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters)) return selected;
            }
            throw new MissingMethodException(r.FullName);
        }

        internal Delegate Build(MethodDefinition source, Type delegateType)
        {
            if (source.Body.HasExceptionHandlers || source.Body.Variables.Any(v => v.IsPinned))
                throw new NotSupportedException("try/catch, using, foreach or pinned locals: " + source.FullName);
            var signature = delegateType.GetMethod("Invoke");
            var dm = new DynamicMethod("Spark_" + source.Name, signature.ReturnType,
                signature.GetParameters().Select(p => p.ParameterType).ToArray(), live.ManifestModule, true);
            dm.InitLocals = source.Body.InitLocals;
            var il = dm.GetILGenerator();
            var locals = source.Body.Variables.Select(v => il.DeclareLocal(Resolve(v.VariableType))).ToArray();
            var labels = source.Body.Instructions.ToDictionary(i => i, i => il.DefineLabel());
            foreach (var instruction in source.Body.Instructions)
            {
                il.MarkLabel(labels[instruction]);
                var code = Codes[instruction.OpCode.Value];
                switch (instruction.Operand)
                {
                    case null: il.Emit(code); break;
                    case int n: il.Emit(code, n); break;
                    case long n: il.Emit(code, n); break;
                    case float n: il.Emit(code, n); break;
                    case double n: il.Emit(code, n); break;
                    case sbyte n: il.Emit(code, n); break;
                    case byte n: il.Emit(code, n); break;
                    case string s: il.Emit(code, s); break;
                    case Instruction dest: il.Emit(code, labels[dest]); break;
                    case Instruction[] table: il.Emit(code, table.Select(i => labels[i]).ToArray()); break;
                    case ParameterDefinition p:
                        short index = (short)(p.Index + (source.HasThis ? 1 : 0));
                        if (code.OperandType == System.Reflection.Emit.OperandType.ShortInlineVar) il.Emit(code, (byte)index);
                        else il.Emit(code, index);
                        break;
                    case VariableDefinition v: il.Emit(code, locals[v.Index]); break;
                    case TypeReference t: il.Emit(code, Resolve(t)); break;
                    case FieldReference f:
                        var owner = Resolve(f.DeclaringType);
                        var field = owner.GetField(f.Name, All) ?? throw new MissingFieldException(f.FullName);
                        if (field.FieldType != Resolve(f.FieldType, owner.GetGenericArguments()))
                            throw new NotSupportedException(f.FullName);
                        il.Emit(code, field);
                        break;
                    case MethodReference m:
                        var target = FindMethod(m);
                        if (target is ConstructorInfo ctor) il.Emit(code, ctor);
                        else il.Emit(code, (MethodInfo)target);
                        break;
                    default: throw new NotSupportedException(instruction.ToString());
                }
            }
            return dm.CreateDelegate(delegateType);
        }
    }
}
