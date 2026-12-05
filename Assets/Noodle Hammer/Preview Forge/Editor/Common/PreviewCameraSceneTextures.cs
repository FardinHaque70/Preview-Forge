using System;
using UnityEngine;
// Lets a pipeline bridge give a preview camera the scene color and depth textures that distortion and
// soft-particle shaders sample. Without them those shaders draw flat grey or black quads in previews.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class PreviewCameraSceneTextures
    {
        // Registered by the pipeline bridge assemblies; null when the active pipeline needs nothing.
        internal static Action<Camera> EnableHook;

        internal static void Enable(Camera camera)
        {
            if (camera == null || EnableHook == null)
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
