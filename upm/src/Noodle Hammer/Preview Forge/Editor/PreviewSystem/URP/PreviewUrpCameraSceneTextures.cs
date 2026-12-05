using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
// URP builds no opaque or depth texture for Preview-type cameras, so the camera renders as a Game camera
// with both textures requested. It stays disabled and inside its preview scene, so nothing else changes.

namespace NoodleHammer.PreviewForge.Editor
{
    [InitializeOnLoad]
    internal static class PreviewUrpCameraSceneTextures
    {
        static PreviewUrpCameraSceneTextures()
        {
            PreviewCameraSceneTextures.EnableHook = Enable;
        }

        private static void Enable(Camera camera)
        {
            if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
                return;

            camera.cameraType = CameraType.Game;
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.requiresColorOption = CameraOverrideOption.On;
            cameraData.requiresDepthOption = CameraOverrideOption.On;
            cameraData.renderPostProcessing = false;
        }
    }
}
