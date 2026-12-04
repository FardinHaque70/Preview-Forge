using System.Collections.Generic;
using UnityEditor;
// Maintains a minimal editor update registration loop for active preview refresh and simulation work while avoiding unnecessary overhead.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class PreviewUpdateLoop
    {
        private static readonly HashSet<EditorApplication.CallbackFunction> RegisteredCallbacks = new();
        private static bool s_initialized;

        static PreviewUpdateLoop()
        {
            InitializeForEditMode();
        }

        internal static void InitializeForEditMode()
        {
            if (s_initialized)
                return;

            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            s_initialized = true;
        }

        internal static void EnsureRegistered(ref bool isRegistered, EditorApplication.CallbackFunction updateAction)
        {
            if (updateAction == null)
                return;

            // A play mode transition without a domain reload clears the shared registrations while
            // owners keep their flag set, so trust the shared set rather than the caller's flag.
            if (isRegistered && RegisteredCallbacks.Contains(updateAction))
                return;

            EditorApplication.update -= updateAction;
            EditorApplication.update += updateAction;
            RegisteredCallbacks.Add(updateAction);
            isRegistered = true;
        }

        internal static void EnsureUnregistered(ref bool isRegistered, EditorApplication.CallbackFunction updateAction)
        {
            if (!isRegistered || updateAction == null)
                return;

            EditorApplication.update -= updateAction;
            RegisteredCallbacks.Remove(updateAction);
            isRegistered = false;
        }

        private static void OnBeforeAssemblyReload()
        {
            AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
            ShutdownForPlayModeTransition();
            s_initialized = false;
        }

        internal static void ShutdownForPlayModeTransition()
        {
            if (RegisteredCallbacks.Count == 0)
                return;

            foreach (EditorApplication.CallbackFunction callback in RegisteredCallbacks)
                EditorApplication.update -= callback;

            RegisteredCallbacks.Clear();
        }

        internal static int GetRegisteredCallbackCountForTests()
        {
            return RegisteredCallbacks.Count;
        }
    }
}
