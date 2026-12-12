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

        // 5a. TowerDefenseMowerManager.ProcessMowerInput -> skip native drag when holding a card or dragging a Hero handle!
        var mowerMgrType = main.Types.FirstOrDefault(t => t.Name == "TowerDefenseMowerManager");
        var procMower = mowerMgrType?.Methods.FirstOrDefault(m => m.Name == "ProcessMowerInput" && m.Parameters.Count == 2);
        if (procMower != null)
        {
            var suppressFn = main.ImportReference(bootType.Methods.First(m => m.Name == "ShouldSuppressMowerInput"));
            var il = procMower.Body.GetILProcessor();
            var origFirst = procMower.Body.Instructions[0];
            il.InsertBefore(origFirst, il.Create(OpCodes.Call, suppressFn));
            il.InsertBefore(origFirst, il.Create(OpCodes.Brfalse, origFirst));
            il.InsertBefore(origFirst, il.Create(OpCodes.Ret));
            Console.WriteLine("[OK] Hooked TowerDefenseMowerManager.ProcessMowerInput -> RuntimeBoot.ShouldSuppressMowerInput");
        }

        // 5a2. TowerDefenseControlNew._Input(InputEvent) -> global battle Hero drag router (NEVER blocks Seed Bank!)
        var tdCtrlType = main.Types.FirstOrDefault(t => t.Name == "TowerDefenseControlNew");
        var tdInput = tdCtrlType?.Methods.FirstOrDefault(m => m.Name == "_Input" && m.Parameters.Count == 1);
        if (tdInput != null)
        {
            var onBattleInput = main.ImportReference(bootType.Methods.First(m => m.Name == "OnBattleInput"));
            var il = tdInput.Body.GetILProcessor();
            var origFirst = tdInput.Body.Instructions[0];
            il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_1));
            il.InsertBefore(origFirst, il.Create(OpCodes.Call, onBattleInput));
            il.InsertBefore(origFirst, il.Create(OpCodes.Brfalse, origFirst));
            il.InsertBefore(origFirst, il.Create(OpCodes.Ret));
            Console.WriteLine("[OK] Hooked TowerDefenseControlNew._Input -> RuntimeBoot.OnBattleInput");
        }

        // 5b. Loading._Ready() -> early parallel Visual+Pose Texture2DArray prefetch before shader compile!
        var loadingType = main.Types.FirstOrDefault(t => t.Name == "Loading");
        var loadingReady = loadingType?.Methods.FirstOrDefault(m => m.Name == "_Ready" && m.Parameters.Count == 0);
        if (loadingReady != null)
        {
            var onLoadingReady = main.ImportReference(bootType.Methods.First(m => m.Name == "OnLoadingReady"));
            var il = loadingReady.Body.GetILProcessor();
            var first = loadingReady.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Call, onLoadingReady));
            Console.WriteLine("[OK] Hooked Loading._Ready -> RuntimeBoot.OnLoadingReady");
        }

        // 6-8. Multi-core startup parallelization hooks on ResourceManager
        var rmType = main.Types.FirstOrDefault(t => t.Name == "ResourceManager");
        if (rmType != null)
        {
            // 6. ResourceManager.BeginGameplayAtlasPreload() -> queue Pose atlas concurrently with Visual
            var beginAtlas = rmType.Methods.FirstOrDefault(m => m.Name == "BeginGameplayAtlasPreload" && m.Parameters.Count == 0);
            if (beginAtlas != null)
            {
                var onAtlas = main.ImportReference(bootType.Methods.First(m => m.Name == "OnAfterBeginGameplayAtlasPreload"));
                InjectBeforeReturn(beginAtlas, onAtlas);
                Console.WriteLine("[OK] Hooked ResourceManager.BeginGameplayAtlasPreload -> RuntimeBoot.OnAfterBeginGameplayAtlasPreload");
            }

            // 7. ResourceManager.LoadUniqueResourceRoots(IReadOnlyList<string>, string) -> parallel threaded pipeline
            var loadUnique = rmType.Methods.FirstOrDefault(m => m.Name == "LoadUniqueResourceRoots" && m.Parameters.Count == 2);
            if (loadUnique != null)
            {
                var tryUnique = main.ImportReference(bootType.Methods.First(m => m.Name == "TryLoadUniqueResourceRoots"));
                loadUnique.Body.InitLocals = true;
                var resVar = new VariableDefinition(loadUnique.ReturnType);
                loadUnique.Body.Variables.Add(resVar);
                var il = loadUnique.Body.GetILProcessor();
                var origFirst = loadUnique.Body.Instructions[0];
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_1));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_2));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldloca, resVar));
                il.InsertBefore(origFirst, il.Create(OpCodes.Call, tryUnique));
                il.InsertBefore(origFirst, il.Create(OpCodes.Brfalse, origFirst));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldloc, resVar));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ret));
                Console.WriteLine("[OK] Hooked ResourceManager.LoadUniqueResourceRoots -> RuntimeBoot.TryLoadUniqueResourceRoots");
            }

            // 8. ResourceManager.LoadResourceDictionary(Json, Dictionary<string, Resource>, string, string) -> parallel threaded pipeline
            var loadDict = rmType.Methods.FirstOrDefault(m => m.Name == "LoadResourceDictionary" && m.Parameters.Count == 4);
            if (loadDict != null)
            {
                var tryDict = main.ImportReference(bootType.Methods.First(m => m.Name == "TryLoadResourceDictionary"));
                var il = loadDict.Body.GetILProcessor();
                var origFirst = loadDict.Body.Instructions[0];
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_1));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_2));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_3));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg, loadDict.Parameters[3]));
                il.InsertBefore(origFirst, il.Create(OpCodes.Call, tryDict));
                il.InsertBefore(origFirst, il.Create(OpCodes.Brfalse, origFirst));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ret));
                Console.WriteLine("[OK] Hooked ResourceManager.LoadResourceDictionary -> RuntimeBoot.TryLoadResourceDictionary");
            }
        }

        // 9-13. Wire-compatible multiplayer latency & CPU optimizations (100% compatible with official v0.33)
        // 9. ZombieStateReplicator.Process(double) -> adaptive pacing & GetBatchKeys batch 40 -> 18
        var zsrType = main.Types.FirstOrDefault(t => t.Name == "ZombieStateReplicator");
        if (zsrType != null)
        {
            var zsrProc = zsrType.Methods.FirstOrDefault(m => m.Name == "Process" && m.Parameters.Count == 1);
            var zsrCtxField = zsrType.Fields.FirstOrDefault(f => f.Name == "_zombieContext");
            if (zsrProc != null && zsrCtxField != null)
            {
                var tryZsr = main.ImportReference(bootType.Methods.First(m => m.Name == "TryProcessZombieReplicator"));
                var il = zsrProc.Body.GetILProcessor();
                var origFirst = zsrProc.Body.Instructions[0];
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldfld, zsrCtxField));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ldarg_1));
                il.InsertBefore(origFirst, il.Create(OpCodes.Call, tryZsr));
                il.InsertBefore(origFirst, il.Create(OpCodes.Brfalse, origFirst));
                il.InsertBefore(origFirst, il.Create(OpCodes.Ret));
                Console.WriteLine("[OK] Hooked ZombieStateReplicator.Process -> RuntimeBoot.TryProcessZombieReplicator");
            }

            var getBatch = zsrType.Methods.FirstOrDefault(m => m.Name == "GetBatchKeys");
            if (getBatch != null)
            {
                int patched40 = 0;
                foreach (var ins in getBatch.Body.Instructions)
                {
                    if (ins.OpCode == OpCodes.Ldc_I4_S && ins.Operand is sbyte sb && sb == 40)
                    {
                        ins.Operand = (sbyte)18;
                        patched40++;
                    }
                    else if (ins.OpCode == OpCodes.Ldc_I4 && ins.Operand is int iv && iv == 40)
                    {
                        ins.Operand = 18;
                        patched40++;
                    }
                }
                Console.WriteLine($"[OK] Patched ZombieStateReplicator.GetBatchKeys batch size 40 -> 18 ({patched40} sites)");
            }
        }

        // 10. CharacterStateReplicator.Process(double) -> adaptive Reliable sync interval (0.08 -> 0.12-0.20s)
        var csrType = main.Types.FirstOrDefault(t => t.Name == "CharacterStateReplicator");
        if (csrType != null)
        {
            var csrProc = csrType.Methods.FirstOrDefault(m => m.Name == "Process" && m.Parameters.Count == 1);
            var csrCtxField = csrType.Fields.FirstOrDefault(f => f.Name == "_characterContext");
            if (csrProc != null && csrCtxField != null)
            {
                var getCsrInt = main.ImportReference(bootType.Methods.First(m => m.Name == "GetCharacterSyncInterval"));
                var il = csrProc.Body.GetILProcessor();
                var targetIns = csrProc.Body.Instructions.FirstOrDefault(i =>
                    i.OpCode == OpCodes.Ldc_R8 && i.Operand is double d && Math.Abs(d - 0.08) < 1e-6);
                if (targetIns != null)
                {
                    il.InsertBefore(targetIns, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(targetIns, il.Create(OpCodes.Ldfld, csrCtxField));
                    il.Replace(targetIns, il.Create(OpCodes.Call, getCsrInt));
                    Console.WriteLine("[OK] Hooked CharacterStateReplicator.Process -> RuntimeBoot.GetCharacterSyncInterval");
                }
            }
        }

        // 11. CursorReplicator.Process(double) & SyncLocalCursor() -> 10 Hz (0.10s), 8px move threshold, 2.5s idle keepalive
        var curType = main.Types.FirstOrDefault(t => t.Name == "CursorReplicator");
        if (curType != null)
        {
            var curProc = curType.Methods.FirstOrDefault(m => m.Name == "Process" && m.Parameters.Count == 1);
            if (curProc != null)
            {
                int patched = 0;
                foreach (var ins in curProc.Body.Instructions)
                {
                    if (ins.OpCode == OpCodes.Ldc_R8 && ins.Operand is double d && Math.Abs(d - 0.033) < 1e-6)
                    {
                        ins.Operand = 0.10;
                        patched++;
                    }
                }
                Console.WriteLine($"[OK] Patched CursorReplicator.Process interval 0.033s -> 0.10s ({patched} sites)");
            }

            var syncCur = curType.Methods.FirstOrDefault(m => m.Name == "SyncLocalCursor");
            if (syncCur != null)
            {
                int patchedMove = 0, patchedKeep = 0;
                foreach (var ins in syncCur.Body.Instructions)
                {
                    if (ins.OpCode == OpCodes.Ldc_R4 && ins.Operand is float f && Math.Abs(f - 25f) < 1e-3f)
                    {
                        ins.Operand = 64f;
                        patchedMove++;
                    }
                    else if (ins.OpCode == OpCodes.Ldc_I4_S && ins.Operand is sbyte sb && sb == 10)
                    {
                        ins.Operand = (sbyte)25;
                        patchedKeep++;
                    }
                }
                Console.WriteLine($"[OK] Patched CursorReplicator.SyncLocalCursor (move25->64: {patchedMove}, keepalive10->25: {patchedKeep})");
            }
        }

        // 12. MultiPlayerManager._TryHandleUnreliableEnvelope -> stop Host echoing unreliable packets back to sender
        var mpType = main.Types.FirstOrDefault(t => t.Name == "MultiPlayerManager");
        var tryUnrel = mpType?.Methods.FirstOrDefault(m => m.Name == "_TryHandleUnreliableEnvelope" && m.Parameters.Count == 3);
        if (tryUnrel != null)
        {
            var fwdFn = main.ImportReference(bootType.Methods.First(m => m.Name == "ForwardUnreliableRpc"));
            var il = tryUnrel.Body.GetILProcessor();
            var rpcCall = tryUnrel.Body.Instructions.FirstOrDefault(i =>
                (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt)
                && i.Operand is MethodReference mr
                && mr.Name == "Rpc"
                && mr.Parameters.Count == 2);
            if (rpcCall != null)
            {
                il.InsertBefore(rpcCall, il.Create(OpCodes.Ldarg_3));
                il.Replace(rpcCall, il.Create(OpCodes.Call, fwdFn));
                Console.WriteLine("[OK] Hooked MultiPlayerManager._TryHandleUnreliableEnvelope -> RuntimeBoot.ForwardUnreliableRpc (no self-echo)");
            }
        }

        // 13. PlayerStatusPanel._UpdateRowData -> instant zero-flicker translation of signal bar text before Label.set_Text
        var pspType = main.Types.FirstOrDefault(t => t.Name == "PlayerStatusPanel");
        var pspUpdate = pspType?.Methods.FirstOrDefault(m => m.Name == "_UpdateRowData" && m.Parameters.Count == 2);
        var trFn = main.ImportReference(bootType.Methods.First(m => m.Name == "TranslateUiText"));
        if (pspUpdate != null)
        {
            var il = pspUpdate.Body.GetILProcessor();
            var setTextIns = pspUpdate.Body.Instructions.FirstOrDefault(i =>
                (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt)
                && i.Operand is MethodReference mr
                && mr.Name == "set_Text"
                && mr.DeclaringType.Name == "Label");
            if (setTextIns != null)
            {
                il.InsertBefore(setTextIns, il.Create(OpCodes.Call, trFn));
                Console.WriteLine("[OK] Hooked PlayerStatusPanel._UpdateRowData -> RuntimeBoot.TranslateUiText (zero-flicker signal bar)");
            }
        }

        // 14. SceneLoadingDefaultView.Timeout() & _Ready() -> zero-flash translation of "加载中 . . ."
        var sldvType = main.Types.FirstOrDefault(t => t.Name == "SceneLoadingDefaultView");
        if (sldvType != null)
        {
            var sldvTimeout = sldvType.Methods.FirstOrDefault(m => m.Name == "Timeout" && m.Parameters.Count == 0);
            if (sldvTimeout != null)
            {
                var il = sldvTimeout.Body.GetILProcessor();
                var setTextIns = sldvTimeout.Body.Instructions.FirstOrDefault(i =>
                    (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt)
                    && i.Operand is MethodReference mr
                    && mr.Name == "set_Text"
                    && mr.DeclaringType.Name == "Label");
                if (setTextIns != null)
                {
                    il.InsertBefore(setTextIns, il.Create(OpCodes.Call, trFn));
                    Console.WriteLine("[OK] Hooked SceneLoadingDefaultView.Timeout -> RuntimeBoot.TranslateUiText (zero-flash loading dots)");
                }
            }
            var sldvReady = sldvType.Methods.FirstOrDefault(m => m.Name == "_Ready" && m.Parameters.Count == 0);
            var sldvLabelField = sldvType.Fields.FirstOrDefault(f => f.Name == "label");
            if (sldvReady != null && sldvLabelField != null && sldvTimeout != null)
            {
                // Call Label.set_Text(TranslateUiText(Label.get_Text())) on this.label right before Ret in _Ready
                var setTextRef = sldvTimeout.Body.Instructions
                    .Select(i => i.Operand as MethodReference)
                    .FirstOrDefault(mr => mr != null && mr.Name == "set_Text" && mr.DeclaringType.Name == "Label");
                var getTextDef = setTextRef?.DeclaringType.Resolve()?.Methods.FirstOrDefault(m => m.Name == "get_Text" && m.Parameters.Count == 0);
                if (setTextRef != null && getTextDef != null)
                {
                    var getTextRef = main.ImportReference(getTextDef);
                    var il = sldvReady.Body.GetILProcessor();
                    var rets = sldvReady.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToList();
                    foreach (var ret in rets)
                    {
                        var ld = il.Create(OpCodes.Ldarg_0);
                        foreach (var ins in sldvReady.Body.Instructions)
                        {
                            if (ins.Operand == ret) ins.Operand = ld;
                        }
                        il.InsertBefore(ret, ld);
                        il.InsertBefore(ret, il.Create(OpCodes.Ldfld, sldvLabelField));
                        il.InsertBefore(ret, il.Create(OpCodes.Dup));
                        il.InsertBefore(ret, il.Create(OpCodes.Callvirt, getTextRef));
                        il.InsertBefore(ret, il.Create(OpCodes.Call, trFn));
                        il.InsertBefore(ret, il.Create(OpCodes.Callvirt, setTextRef));
                    }
                    Console.WriteLine("[OK] Hooked SceneLoadingDefaultView._Ready -> instant initial loading label translation");
                }
            }
        }

        // 15. SceneLoading.PublishState() -> instant zero-flash translation of _statusText before ApplyState
        var slType = main.Types.FirstOrDefault(t => t.Name == "SceneLoading");
        var slPub = slType?.Methods.FirstOrDefault(m => m.Name == "PublishState" && m.Parameters.Count == 0);
        if (slPub != null)
        {
            var il = slPub.Body.GetILProcessor();
            var ldfldStatus = slPub.Body.Instructions.FirstOrDefault(i =>
                i.OpCode == OpCodes.Ldfld && i.Operand is FieldReference fr && fr.Name == "_statusText");
            if (ldfldStatus != null)
            {
                il.InsertAfter(ldfldStatus, il.Create(OpCodes.Call, trFn));
                Console.WriteLine("[OK] Hooked SceneLoading.PublishState -> RuntimeBoot.TranslateUiText (zero-flash loading status)");
            }
        }

        // 16. SandboxScreen.RefreshState() -> instant 60 FPS translation of _state, _status, _stacking, _inspector
        var sbRefresh = sbType?.Methods.FirstOrDefault(m => m.Name == "RefreshState" && m.Parameters.Count == 0);
        if (sbRefresh != null)
        {
            var onSbRefresh = main.ImportReference(bootType.Methods.First(m => m.Name == "OnSandboxRefreshState"));
            InjectBeforeReturn(sbRefresh, onSbRefresh);
            Console.WriteLine("[OK] Hooked SandboxScreen.RefreshState -> RuntimeBoot.OnSandboxRefreshState");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outDll)!);
        // Version 0.34 restores already localized strings from the previous session.
        var restore = main.Types.Single(t => t.Name == "TowerDefenseBattleFeatureProgress")
            .Methods.Single(m => m.Name == "DeserializeState");
        var locale = addon.Types.Single(t => t.FullName == "PvzheAddon.LocaleManager");
        foreach (var (field, method) in new[] {
            ("levelNameLabel", "RestoreLevelTitle"), ("difficultLabel", "RestoreDifficulty")
        })
        {
            var instructions = restore.Body.Instructions;
            var read = instructions.First(i => i.OpCode == OpCodes.Ldfld &&
                i.Operand is FieldReference f && f.Name == field);
            var setter = instructions.Skip(instructions.IndexOf(read) + 1).First(i =>
                i.Operand is MethodReference m && m.Name == "set_Text" && m.DeclaringType.Name == "Label");
            var convert = main.ImportReference(locale.Methods.Single(m => m.Name == method));
            var il = restore.Body.GetILProcessor();
            il.InsertBefore(setter, il.Create(OpCodes.Call, convert));
            Console.WriteLine($"[OK] Restore localized {field}");
        }

        main.Write(outDll);
        Console.WriteLine($"[OK] Wrote patched DLL: {outDll} ({new FileInfo(outDll).Length:N0} bytes)");

        // Verify every MemberReference used by PvzheAddon.dll exists in the trimmed Android publish/arm64 assemblies!
        int missingRefs = 0;
        foreach (var mr in addon.GetMemberReferences())
        {
            if (mr is MethodReference methRef)
            {
                try
                {
                    var resolved = methRef.Resolve();
                    if (resolved == null)
                    {
                        Console.Error.WriteLine($"[TRIM-MISSING] Method not found in publish/arm64: {methRef.FullName}");
                        missingRefs++;
                    }
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"[TRIM-MISSING] Failed resolving {methRef.FullName}: {ex.Message}");
                    missingRefs++;
                }
            }
        }
        if (missingRefs > 0)
        {
            Console.Error.WriteLine($"[FAIL] {missingRefs} missing/trimmed method references in PvzheAddon.dll!");
            return 2;
        }
        Console.WriteLine("[OK] Verified 100% of PvzheAddon.dll method references exist in trimmed Android runtime!");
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
