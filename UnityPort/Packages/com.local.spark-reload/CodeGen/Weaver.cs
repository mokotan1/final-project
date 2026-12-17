using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Unity.CompilationPipeline.Common.Diagnostics;
using Unity.CompilationPipeline.Common.ILPostProcessing;

namespace SparkReload.CodeGen
{
    public sealed class Weaver : ILPostProcessor
    {
        public override ILPostProcessor GetInstance() => new Weaver();

        public override bool WillProcess(ICompiledAssembly input)
        {
            return input.Defines.Contains("UNITY_EDITOR") &&
                !input.Name.EndsWith(".CodeGen", StringComparison.Ordinal) &&
                !input.Name.StartsWith("Unity.", StringComparison.Ordinal) &&
                !input.Name.StartsWith("UnityEditor.", StringComparison.Ordinal) &&
                !input.Name.StartsWith("UnityEngine.", StringComparison.Ordinal) &&
                input.Name != "SparkReload.Editor" && input.InMemoryAssembly.PdbData?.Length > 0;
        }

        public override ILPostProcessResult Process(ICompiledAssembly input)
        {
            if (!WillProcess(input)) return null;
            try
            {
                using var resolver = new DefaultAssemblyResolver();
                foreach (var dir in input.References.Select(Path.GetDirectoryName).Distinct())
                    resolver.AddSearchDirectory(dir);
                using var pe = new MemoryStream(input.InMemoryAssembly.PeData);
                using var pdb = new MemoryStream(input.InMemoryAssembly.PdbData);
                using var module = ModuleDefinition.ReadModule(pe, new ReaderParameters {
                    AssemblyResolver = resolver, ReadSymbols = true, SymbolStream = pdb,
                    SymbolReaderProvider = new PortablePdbReaderProvider()
                });
                int count = 0;
                foreach (var type in module.GetTypes().ToArray())
                {
                    if (!type.IsClass || type.IsValueType || type.IsInterface || type.HasGenericParameters ||
                        type.Name.StartsWith("<") || type.IsExplicitLayout || Skip(type)) continue;
                    foreach (var method in type.Methods)
                    {
                        if (!method.HasBody || method.IsConstructor || method.HasGenericParameters ||
                            method.IsSpecialName || method.IsAbstract || method.Name.StartsWith("<") ||
                            method.ReturnType.IsByReference || method.ReturnType.IsPointer ||
                            method.Parameters.Any(p => p.ParameterType.IsPointer || p.ParameterType.IsByReference) ||
                            Skip(method) || !method.DebugInformation.SequencePoints.Any(p => InAssets(p.Document.Url))) continue;
                        Inject(module, type, method);
                        count++;
                    }
                }
                if (count == 0) return null;
                // Bind the live assembly to exactly one unmodified Bee compiler output.
                module.Types.Add(new TypeDefinition("SparkReload.Generated", "Build_" + module.Mvid.ToString("N"),
                    TypeAttributes.NotPublic | TypeAttributes.Abstract | TypeAttributes.Sealed, module.TypeSystem.Object));
                using var output = new MemoryStream();
                using var symbols = new MemoryStream();
                module.Write(output, new WriterParameters {
                    WriteSymbols = true, SymbolStream = symbols, SymbolWriterProvider = new PortablePdbWriterProvider()
                });
                return new ILPostProcessResult(new InMemoryAssembly(output.ToArray(), symbols.ToArray()));
            }
            catch (Exception e)
            {
                return new ILPostProcessResult(null, new List<DiagnosticMessage> {
                    new DiagnosticMessage { DiagnosticType = DiagnosticType.Warning,
                        MessageData = "[Spark Reload] Skipped " + input.Name + " - " + e.Message }
                });
            }
        }

        static bool InAssets(string url)
        {
            string path = url.Replace('\\', '/');
            return path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                   path.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool Skip(ICustomAttributeProvider item) => item.CustomAttributes.Any(a =>
            a.AttributeType.Name == "BurstCompileAttribute" || a.AttributeType.Name == "AsyncStateMachineAttribute" ||
            a.AttributeType.Name == "IteratorStateMachineAttribute" || a.AttributeType.Name == "CompilerGeneratedAttribute");

        static void Inject(ModuleDefinition module, TypeDefinition owner, MethodDefinition method)
        {
            var ts = module.TypeSystem;
            string key = method.MetadataToken.ToInt32().ToString("X8");
            var parent = new TypeReference("System", "MulticastDelegate", module, ts.CoreLibrary);
            var slot = new TypeDefinition("", "<SparkDelegate>" + key,
                TypeAttributes.NestedPrivate | TypeAttributes.Sealed, parent);
            owner.NestedTypes.Add(slot);
            var ctor = new MethodDefinition(".ctor", MethodAttributes.Public | MethodAttributes.HideBySig |
                MethodAttributes.SpecialName | MethodAttributes.RTSpecialName, ts.Void) { ImplAttributes = MethodImplAttributes.Runtime };
            ctor.Parameters.Add(new ParameterDefinition(ts.Object));
            ctor.Parameters.Add(new ParameterDefinition(ts.IntPtr));
            slot.Methods.Add(ctor);
            var invoke = new MethodDefinition("Invoke", MethodAttributes.Public | MethodAttributes.Virtual |
                MethodAttributes.NewSlot | MethodAttributes.HideBySig, method.ReturnType) { ImplAttributes = MethodImplAttributes.Runtime };
            if (!method.IsStatic) invoke.Parameters.Add(new ParameterDefinition(owner));
            foreach (var p in method.Parameters) invoke.Parameters.Add(new ParameterDefinition(p.ParameterType));
            slot.Methods.Add(invoke);
            var field = new FieldDefinition("<SparkPatch>" + key, FieldAttributes.Private | FieldAttributes.Static, slot);
            owner.Fields.Add(field);
            var il = method.Body.GetILProcessor();
            var first = method.Body.Instructions[0];
            // Read exactly once. A simultaneous reset cannot invalidate the delegate on the stack.
            var fallback = il.Create(OpCodes.Pop);
            il.InsertBefore(first, il.Create(OpCodes.Volatile));
            il.InsertBefore(first, il.Create(OpCodes.Ldsfld, field));
            il.InsertBefore(first, il.Create(OpCodes.Dup));
            il.InsertBefore(first, il.Create(OpCodes.Brfalse, fallback));
            if (!method.IsStatic) il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            foreach (var p in method.Parameters) il.InsertBefore(first, il.Create(OpCodes.Ldarg, p));
            il.InsertBefore(first, il.Create(OpCodes.Callvirt, invoke));
            il.InsertBefore(first, il.Create(OpCodes.Ret));
            il.InsertBefore(first, fallback);
        }
    }
}
