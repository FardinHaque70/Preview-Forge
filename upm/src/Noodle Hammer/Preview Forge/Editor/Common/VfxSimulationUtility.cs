using System.Collections.Generic;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.VFX;
// Helpers for stepping VFX Graph effects by hand in thumbnail preview scenes. VFX Graph simulates on the GPU
// during the engine's own update, and only while the effect's bounds are visible to a rendering camera
// and the editor is focused, so callers queue steps and let the engine run frames.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class VfxSimulationUtility
    {
        internal const float StepSeconds = 1f / 60f;
        private const uint DeterministicSeed = 101u;

        // VFX Graph only advances while the Unity Editor is the active application.
        internal static bool IsSimulationLive => InternalEditorUtility.isApplicationActive;

        #region Effects

        internal static void CollectEffects(GameObject root, List<VisualEffect> results)
        {
            results.Clear();
            if (root == null)
                return;

            root.GetComponentsInChildren(true, results);
            results.RemoveAll(effect => effect == null || effect.visualEffectAsset == null);
        }

        // Pauses the effects so time only moves through Simulate, and fixes the seed so every restart replays
        // the same effect.
        internal static void PrepareForManualStepping(List<VisualEffect> effects)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                VisualEffect effect = effects[i];
                if (effect == null)
                    continue;

                effect.pause = true;
                effect.resetSeedOnPlay = false;
                effect.startSeed = DeterministicSeed + (uint)i;
                effect.Reinit();
            }
        }

        internal static void Restart(List<VisualEffect> effects)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null)
                    effects[i].Reinit();
            }
        }

        // Queues whole fixed steps for the engine's next VFX update and returns the seconds that did not fill a step.
        internal static float QueueAdvance(List<VisualEffect> effects, float seconds)
        {
            if (seconds < StepSeconds)
                return Mathf.Max(0f, seconds);

            uint steps = (uint)Mathf.FloorToInt(seconds / StepSeconds + 0.001f);
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null)
                    effects[i].Simulate(StepSeconds, steps);
            }

            return Mathf.Max(0f, seconds - steps * StepSeconds);
        }

        // The authored culling bounds of every effect; the graph is only simulated while these are in view.
        // They are filled in once the engine has updated the effect, so they read as empty right after creation.
        internal static bool TryGetBounds(List<VisualEffect> effects, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;
            for (int i = 0; i < effects.Count; i++)
            {
                VisualEffect effect = effects[i];
                Renderer renderer = effect != null ? effect.GetComponent<Renderer>() : null;
                if (renderer == null)
                    continue;

                Bounds rendererBounds = renderer.bounds;
                if (rendererBounds.size.sqrMagnitude <= 0.000001f)
                    continue;

                if (hasBounds)
                {
                    bounds.Encapsulate(rendererBounds);
                }
                else
                {
                    bounds = rendererBounds;
                    hasBounds = true;
                }
            }

            return hasBounds;
        }

        #endregion
    }
}
