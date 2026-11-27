using System;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

class Program
{
    static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.Error.WriteLine("Usage: PvzhePatcher <clean_PlantsVsZombies.dll> <PvzheAddon.dll> <out_PlantsVsZombies.dll>");
            return 1;
        }
        string cleanDll = Path.GetFullPath(args[0]);
        string addonDll = Path.GetFullPath(args[1]);
        string outDll = Path.GetFullPath(args[2]);
        string refDir = Path.GetDirectoryName(cleanDll)!;

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(refDir);
        resolver.AddSearchDirectory(Path.GetDirectoryName(addonDll)!);
        var rp = new ReaderParameters { AssemblyResolver = resolver, ReadWrite = false };

        using var main = ModuleDefinition.ReadModule(cleanDll, rp);
        using var addon = ModuleDefinition.ReadModule(addonDll, rp);

        var bootType = addon.Types.First(t => t.FullName == "PvzheAddon.RuntimeBoot");

        // 1. Global._Ready() -> OnGlobalReady(this) right before every Ret
        var globalReady = main.Types.First(t => t.Name == "Global").Methods.First(m => m.Name == "_Ready");
        var onGlobalReady = main.ImportReference(bootType.Methods.First(m => m.Name == "OnGlobalReady"));
        InjectBeforeReturn(globalReady, onGlobalReady);
        Console.WriteLine("[OK] Hooked Global._Ready -> RuntimeBoot.OnGlobalReady");

        // 2. SceneManager._PhysicsProcess(double) -> OnFrame(this, delta) at start
        var smPhys = main.Types.First(t => t.Name == "SceneManager").Methods.First(m => m.Name == "_PhysicsProcess");
        var onFrame = main.ImportReference(bootType.Methods.First(m => m.Name == "OnFrame"));
        {
            var il = smPhys.Body.GetILProcessor();
            var first = smPhys.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
            il.InsertBefore(first, il.Create(OpCodes.Call, onFrame));
        }
        Console.WriteLine("[OK] Hooked SceneManager._PhysicsProcess -> RuntimeBoot.OnFrame");

        // 3. TowerDefenseHammerMode._Input(InputEvent) -> OnHammerInput(this, inputEvent) at start
        var hammerType = main.Types.FirstOrDefault(t => t.Name == "TowerDefenseHammerMode");
        var hammerInput = hammerType?.Methods.FirstOrDefault(m => m.Name == "_Input");
        if (hammerInput != null)
        {
            var onHammer = main.ImportReference(bootType.Methods.First(m => m.Name == "OnHammerInput"));
            var il = hammerInput.Body.GetILProcessor();
            var first = hammerInput.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
            il.InsertBefore(first, il.Create(OpCodes.Call, onHammer));
            Console.WriteLine("[OK] Hooked TowerDefenseHammerMode._Input -> RuntimeBoot.OnHammerInput");
        }

        // 4. MousePressComponent.ApplyDefinitionOnce() -> OnMousePressConfigured(this) before Ret
        var mpcType = main.Types.FirstOrDefault(t => t.Name == "MousePressComponent");
        var mpcApply = mpcType?.Methods.FirstOrDefault(m => m.Name == "ApplyDefinitionOnce");
        if (mpcApply != null)
        {
            var onMpc = main.ImportReference(bootType.Methods.First(m => m.Name == "OnMousePressConfigured"));
            InjectBeforeReturn(mpcApply, onMpc);
            Console.WriteLine("[OK] Hooked MousePressComponent.ApplyDefinitionOnce -> RuntimeBoot.OnMousePressConfigured");
        }

        // 5. SandboxScreen.OnBoardInput(InputEvent) -> OnSandboxBoardInput(inputEvent) at start
        var sbType = main.Types.FirstOrDefault(t => t.Name == "SandboxScreen");
        var sbInput = sbType?.Methods.FirstOrDefault(m => m.Name == "OnBoardInput");
        if (sbInput != null)
        {
            var onSb = main.ImportReference(bootType.Methods.First(m => m.Name == "OnSandboxBoardInput"));
            var il = sbInput.Body.GetILProcessor();
            var first = sbInput.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
            il.InsertBefore(first, il.Create(OpCodes.Call, onSb));
            Console.WriteLine("[OK] Hooked SandboxScreen.OnBoardInput -> RuntimeBoot.OnSandboxBoardInput");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outDll)!);
        main.Write(outDll);
        Console.WriteLine($"[OK] Wrote patched DLL: {outDll} ({new FileInfo(outDll).Length:N0} bytes)");
        return 0;
    }

    static void InjectBeforeReturn(MethodDefinition target, MethodReference hook)
    {
        var il = target.Body.GetILProcessor();
        var rets = target.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToList();
        foreach (var ret in rets)
        {
            var ld = il.Create(OpCodes.Ldarg_0);
            var call = il.Create(OpCodes.Call, hook);
            foreach (var ins in target.Body.Instructions)
            {
                if (ins.Operand == ret)
                    ins.Operand = ld;
                else if (ins.Operand is Instruction[] arr)
                {
                    for (int k = 0; k < arr.Length; k++)
                        if (arr[k] == ret) arr[k] = ld;
                }
            }
            il.InsertBefore(ret, ld);
            il.InsertBefore(ret, call);
        }
    }
}
