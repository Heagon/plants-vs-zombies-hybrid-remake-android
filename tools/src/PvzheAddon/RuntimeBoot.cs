using System;
using System.Collections.Generic;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Entrypoints called by surgical Mono.Cecil hooks injected into PlantsVsZombies.dll.
    /// </summary>
    public static class RuntimeBoot
    {
        public static void OnGlobalReady(Node globalNode)
        {
            LocaleManager.Initialize(globalNode);
        }

        public static void OnFrame(Node sceneManager, double delta)
        {
            try
            {
                LocaleManager.OnFrame(sceneManager);
                TouchAssistController.OnFrame(sceneManager, delta);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[PvzheAddon] OnFrame error: {ex.Message}");
            }
        }

        public static void OnHammerInput(TowerDefenseHammerMode hammerMode, InputEvent ev)
        {
            TouchAssistController.OnHammerInput(hammerMode, ev);
        }

        public static void OnMousePressConfigured(MousePressComponent mpc)
        {
            TouchAssistController.OnMousePressConfigured(mpc);
        }

        public static void OnSandboxBoardInput(InputEvent ev)
        {
            TouchAssistController.OnSandboxBoardInput(ev);
        }

        public static bool ShouldSuppressMowerInput()
        {
            return TouchAssistController.ShouldSuppressMowerInput();
        }

        public static bool OnBattleInput(TowerDefenseControlNew ctrl, InputEvent ev)
        {
            return TouchAssistController.OnBattleInput(ctrl, ev);
        }

        public static void OnLoadingReady()
        {
            FastResourceLoader.OnLoadingReady();
        }

        public static void OnAfterBeginGameplayAtlasPreload(ResourceManager rm)
        {
            FastResourceLoader.OnAfterBeginGameplayAtlasPreload(rm);
        }

        public static bool TryLoadUniqueResourceRoots(
            ResourceManager rm,
            IReadOnlyList<string> paths,
            string category,
            out Dictionary<string, Resource> result)
        {
            return FastResourceLoader.TryLoadUniqueResourceRoots(rm, paths, category, out result);
        }

        public static bool TryLoadResourceDictionary(
            ResourceManager rm,
            Json registry,
            Dictionary<string, Resource> destination,
            string category,
            string loadingStep)
        {
            return FastResourceLoader.TryLoadResourceDictionary(rm, registry, destination, category, loadingStep);
        }

        public static bool TryProcessZombieReplicator(
            ZombieStateReplicator zsr,
            IZombieStateNetworkContext ctx,
            double delta)
        {
            return MultiplayerOptimizer.TryProcessZombieReplicator(zsr, ctx, delta);
        }

        public static double GetCharacterSyncInterval(ICharacterStateNetworkContext ctx)
        {
            return MultiplayerOptimizer.GetCharacterSyncInterval(ctx);
        }

        public static Error ForwardUnreliableRpc(
            Node self,
            StringName method,
            Variant[] args,
            string senderPeerId)
        {
            return MultiplayerOptimizer.ForwardUnreliableRpc(self, method, args, senderPeerId);
        }

        public static string TranslateUiText(string text)
        {
            return LocaleManager.TranslateString(text);
        }

        public static void OnSandboxRefreshState(Node sandboxScreen)
        {
            LocaleManager.OnSandboxRefreshState(sandboxScreen);
        }
    }
}
