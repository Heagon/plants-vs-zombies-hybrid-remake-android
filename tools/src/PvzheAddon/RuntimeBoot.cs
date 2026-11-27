using System;
using Godot;

namespace PvzheAddon
{
    /// <summary>
    /// Entrypoints called by tiny Mono.Cecil hooks injected into PlantsVsZombies.dll.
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
    }
}
