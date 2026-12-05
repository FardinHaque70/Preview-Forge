using System;
using UnityEngine;
// Gives a preview camera the scene color and depth textures that distortion and
// soft-particle shaders sample. Without them those shaders draw flat grey or black quads in previews.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class PreviewCameraSceneTextures
    {
        // Registered by the pipeline bridge assemblies; HDRP always provides both textures and needs none.
        internal static Action<Camera> EnableHook;

        // Applies to this camera only, so it works even when the project's pipeline asset turns the textures off.
        internal static void Enable(Camera camera)
        {
            if (camera == null)
                return;

            // Built-in: GrabPass distortion already works; soft particles need the camera depth texture.
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null)
                camera.depthTextureMode |= DepthTextureMode.Depth;

            if (EnableHook == null)
                return;

            try
            {
                EnableHook(camera);
            }
            catch (Exception)
            {
                // Missing scene textures only affect distortion-style shaders; the preview still renders.
            }
        }
    }
}
