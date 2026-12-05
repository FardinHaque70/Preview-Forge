using UnityEditor;
// Resolves effective preview mode behavior from settings and runtime overrides, including 2D and 3D mode decisions.

namespace NoodleHammer.PreviewForge.Editor
{
    internal enum PreviewModeOverride
    {
        Auto = 0,
        Force2D = 1,
        Force3D = 2,
    }

    internal readonly struct PreviewModeContext
    {
        public readonly PreviewModeOverride Override;
        public readonly PreviewRenderPipelineKind PipelineKind;
        public readonly bool IsEditorDefaultBehavior2D;
        public readonly bool IsUrp2DRenderer;
        public readonly bool CameraIs2D;

        public PreviewModeContext(
            PreviewModeOverride modeOverride,
            PreviewRenderPipelineKind pipelineKind,
            bool isEditorDefaultBehavior2D,
            bool isUrp2DRenderer,
            bool cameraIs2D)
        {
            Override = modeOverride;
            PipelineKind = pipelineKind;
            IsEditorDefaultBehavior2D = isEditorDefaultBehavior2D;
            IsUrp2DRenderer = isUrp2DRenderer;
            CameraIs2D = cameraIs2D;
        }
    }

    internal static class PreviewModeResolver
    {
        internal static bool ResolveCameraIs2DForTests(PreviewModeOverride modeOverride, bool isEditorDefaultBehavior2D)
        {
            return modeOverride switch
            {
                PreviewModeOverride.Force2D => true,
                PreviewModeOverride.Force3D => false,
                _ => isEditorDefaultBehavior2D,
            };
        }

        public static PreviewModeContext Resolve(PreviewModeOverride modeOverride)
        {
            bool editorMode2D = IsEditorDefaultBehavior2D();
            PreviewRenderPipelineKind kind = PreviewRenderCompatibilityUtility.DetectCurrentPipelineKind();
            bool urp2D = kind == PreviewRenderPipelineKind.Urp2D;

            bool cameraIs2D = ResolveCameraIs2DForTests(modeOverride, editorMode2D);

            return new PreviewModeContext(modeOverride, kind, editorMode2D, urp2D, cameraIs2D);
        }

        private static bool IsEditorDefaultBehavior2D()
        {
            return EditorSettings.defaultBehaviorMode == EditorBehaviorMode.Mode2D;
        }
    }
}
