using UnityEditor;
// Centralizes detection of unsafe editor transitions so preview hooks can fail open while inspector targets are rebuilding.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class PreviewEditorTransitionGuard
    {
        internal static bool IsUnsafeTransition()
        {
            return ComputeIsUnsafeTransitionForTests(
                EditorApplication.isCompiling,
                EditorApplication.isUpdating,
                EditorApplication.isPlayingOrWillChangePlaymode);
        }

        // True during a plain AssetDatabase refresh (for example the auto-refresh when the editor regains focus),
        // with no compile or play mode change in progress.
        internal static bool IsAssetUpdateOnly()
        {
            return ComputeIsAssetUpdateOnlyForTests(
                EditorApplication.isCompiling,
                EditorApplication.isUpdating,
                EditorApplication.isPlayingOrWillChangePlaymode);
        }

        internal static bool ComputeIsAssetUpdateOnlyForTests(
            bool isCompiling,
            bool isUpdating,
            bool isPlayingOrWillChangePlaymode)
        {
            return isUpdating && !isCompiling && !isPlayingOrWillChangePlaymode;
        }

        internal static bool ComputeIsUnsafeTransitionForTests(
            bool isCompiling,
            bool isUpdating,
            bool isPlayingOrWillChangePlaymode)
        {
            return isCompiling || isUpdating || isPlayingOrWillChangePlaymode;
        }
    }
}
