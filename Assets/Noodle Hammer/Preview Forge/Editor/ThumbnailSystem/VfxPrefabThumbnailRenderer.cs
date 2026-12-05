using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;
using Object = UnityEngine.Object;
// Renders thumbnails for VFX Graph prefabs and VFX Graph assets. The graph simulates on the GPU during real editor frames, so the render
// runs as a job that steps the effect, waits for the engine, and picks the frame from rendered pixels.

namespace NoodleHammer.PreviewForge.Editor
{
    internal sealed class VfxPrefabThumbnailRenderer : IPrefabThumbnailRenderer, IIncrementalPrefabThumbnailRenderer
    {
        private const float ScanStepSeconds = 0.1f;
        private const float EmptyTailSeconds = 0.5f;
        private const int SettleFrames = 2;
        private const int ProbeSize = 64;
        private const int MaxFocusRestarts = 20;
        private const int BoundsWaitFrames = 4;
        private static readonly float[] FallbackFramingSizes = { 8f, 2f };
        private const byte VisibleChannelTolerance = 8;
        private const byte BlownOutChannel = 235;
        private const float BlownOutWeight = 0.3f;
        private const int SettledSampleCount = 5;
        private const float MinRefinedDistanceScale = 0.15f;
        private const float MaxRefinedDistanceScale = 1.25f;
        private const float EdgeBackOffScale = 1.15f;
        private const int MaxEdgeBackOffSteps = 4;


        public PrefabThumbnailAssetKind Kind => PrefabThumbnailAssetKind.VfxPrefab;
        public int Priority => 120;
        public bool RequiresEditorUpdates => true;

        public PrefabThumbnailSupportInfo GetSupportInfo(GameObject prefab, string guid, string assetPath)
        {
            bool supported = prefab != null
                ? PrefabThumbnailDetection.IsVfxPrefab(prefab)
                : PrefabThumbnailDetection.IsVfxGraphAssetPath(assetPath) && AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(assetPath) != null;
            return supported
                ? new PrefabThumbnailSupportInfo(true, PrefabThumbnailAssetKind.VfxPrefab, Priority)
                : PrefabThumbnailSupportInfo.Unsupported;
        }

        // A VFX render cannot finish inside one call; the service runs it through BeginRender instead.
        public Texture2D Render(string assetPath, PrefabThumbnailSurface surface)
        {
            return null;
        }

        #region Render Job

        private sealed class RenderContext
        {
            public string AssetPath;
            public PrefabThumbnailSurface Surface;
            public GameObject Instance;
            public PreviewRenderUtility Preview;
            public readonly List<VisualEffect> Effects = new();
            public Bounds ContentBounds;
            public Vector3 Pivot;
            public float Distance;
            public Texture2D Probe;
            public Texture2D Result;
            public bool FocusLost;

            public Camera Camera => Preview.camera;

            public Texture2D TakeResult()
            {
                Texture2D result = Result;
                Result = null;
                return result;
            }

            public void Cleanup()
            {
                if (Result != null)
                {
                    Object.DestroyImmediate(Result);
                    Result = null;
                }

                if (Probe != null)
                {
                    Object.DestroyImmediate(Probe);
                    Probe = null;
                }

                if (Preview != null)
                {
                    Preview.Cleanup();
                    Preview = null;
                }

                if (Instance != null)
                {
                    Object.DestroyImmediate(Instance);
                    Instance = null;
                }

                Effects.Clear();
            }
        }

        private struct ScanResult
        {
            public bool Found;
            public float BestTime;
            // The settled final frame when the effect ends in a still image (for example a distortion quad that
            // draws flat grey in preview cameras); frames are measured against it instead of the clear color.
            public Color32[] Baseline;
        }

        public PrefabThumbnailRenderJob BeginRender(string assetPath, PrefabThumbnailSurface surface)
        {
            RenderContext context = new RenderContext { AssetPath = assetPath, Surface = surface };
            float timeoutSeconds = PrefabThumbnailSettings.ParticleRenderTimeoutSeconds;
            return new PrefabThumbnailRenderJob(
                RenderRoutine(context),
                context.TakeResult,
                context.Cleanup,
                timeoutSeconds,
                () => Debug.LogWarning(
                    $"[Preview Forge] Skipped VFX Graph thumbnail for '{assetPath}' after {timeoutSeconds:F1}s of render work. " +
                    "Increase Particle > Render Timeout if you want to allow heavier VFX previews."));
        }

        private static IEnumerator RenderRoutine(RenderContext ctx)
        {
            ctx.Instance = CreateInstance(ctx.AssetPath);
            if (ctx.Instance == null)
                yield break;

            VfxSimulationUtility.CollectEffects(ctx.Instance, ctx.Effects);
            if (ctx.Effects.Count == 0)
                yield break;

            ctx.Preview = new PreviewRenderUtility(true);
            ctx.Preview.camera.clearFlags = CameraClearFlags.SolidColor;
            ctx.Preview.camera.backgroundColor = PrefabThumbnailSettings.BackgroundColor;
            PreviewCameraSceneTextures.Enable(ctx.Preview.camera);
            ctx.Preview.cameraFieldOfView = PrefabThumbnailSettings.CameraFov;
            ctx.Preview.lights[0].intensity = 1.3f;
            ctx.Preview.lights[0].transform.rotation = Quaternion.Euler(35f, 45f, 0f);
            ctx.Preview.lights[1].intensity = 0f;
            ctx.Preview.AddSingleGO(ctx.Instance);
            ctx.Probe = new Texture2D(ProbeSize, ProbeSize, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };

            VfxSimulationUtility.PrepareForManualStepping(ctx.Effects);

            // The authored bounds are only filled in once the engine has updated the effect.
            ctx.ContentBounds = new Bounds(ctx.Instance.transform.position, Vector3.one * 2f);
            FitCameraToBounds(ctx);
            bool hasBounds = false;
            for (int i = 0; i < BoundsWaitFrames && !hasBounds; i++)
            {
                yield return WaitForLiveFrames(ctx, 1);
                RenderToTexture(ctx, ctx.Probe, ProbeSize);
                hasBounds = VfxSimulationUtility.TryGetBounds(ctx.Effects, out Bounds effectBounds);
                if (hasBounds)
                    ctx.ContentBounds = effectBounds;
            }

            // Scan with the whole authored bounds in view first. Some graphs author huge bounds so they are never
            // culled, which leaves the effect smaller than a probe pixel, so smaller boxes around the root follow.
            // The graph stays unculled with a smaller box because its authored bounds still overlap the view.
            Bounds authoredBounds = ctx.ContentBounds;
            float authoredSize = Mathf.Max(authoredBounds.size.x, authoredBounds.size.y, authoredBounds.size.z);
            ScanResult scan = default;
            int focusRestarts = 0;
            for (int framing = -1; framing < FallbackFramingSizes.Length; framing++)
            {
                if (framing >= 0)
                {
                    if (FallbackFramingSizes[framing] >= authoredSize)
                        continue;

                    ctx.ContentBounds = new Bounds(ctx.Instance.transform.position, Vector3.one * FallbackFramingSizes[framing]);
                }

                FitCameraToBounds(ctx);
                do
                {
                    yield return ScanRoutine(ctx, result => scan = result);
                }
                while (ctx.FocusLost && ++focusRestarts <= MaxFocusRestarts);

                if (ctx.FocusLost || scan.Found)
                    break;
            }

            if (ctx.FocusLost || !scan.Found)
                yield break;

            for (int attempt = 0; attempt <= MaxFocusRestarts; attempt++)
            {
                ctx.FocusLost = false;
                VfxSimulationUtility.Restart(ctx.Effects);
                yield return WaitForLiveFrames(ctx, 1);
                VfxSimulationUtility.QueueAdvance(ctx.Effects, scan.BestTime);
                yield return WaitForLiveFrames(ctx, SettleFrames);
                if (!ctx.FocusLost)
                    break;
            }

            if (ctx.FocusLost)
                yield break;

            // Probe and capture run in the same editor update, so the effect cannot move in between.
            using (PreviewRenderCompatibilityUtility.PushShaderTime(scan.BestTime))
            {
                FrameVisiblePixels(ctx, scan.Baseline);

                int thumbnailSize = PrefabThumbnailSettings.GetRenderSize(ctx.Surface);
                ctx.Result = Capture(ctx, thumbnailSize);
            }
        }

        // A prefab is instantiated as authored; a VFX Graph asset is played on a bare VisualEffect with its
        // default property values, as the graph's own Inspector preview does.
        private static GameObject CreateInstance(string assetPath)
        {
            GameObject instance;
            if (PrefabThumbnailDetection.IsVfxGraphAssetPath(assetPath))
            {
                VisualEffectAsset graph = AssetDatabase.LoadAssetAtPath<VisualEffectAsset>(assetPath);
                if (graph == null)
                    return null;

                instance = EditorUtility.CreateGameObjectWithHideFlags(graph.name, HideFlags.HideAndDontSave, typeof(VisualEffect));
                instance.GetComponent<VisualEffect>().visualEffectAsset = graph;
            }
            else
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null)
                    return null;

                instance = Object.Instantiate(prefab);
                PreviewHierarchyUtility.ForceActivateHierarchy(instance);
            }

            instance.hideFlags = HideFlags.HideAndDontSave;
            return instance;
        }

        // Steps through the effect at a fixed interval, keeping a small snapshot of every frame, then picks the
        // frame that lights up the most.
        private static IEnumerator ScanRoutine(RenderContext ctx, System.Action<ScanResult> onDone)
        {
            ctx.FocusLost = false;
            List<Color32[]> snapshots = new List<Color32[]>(32);
            List<float> times = new List<float>(32);
            VfxSimulationUtility.Restart(ctx.Effects);
            yield return WaitForLiveFrames(ctx, 1);

            Color32 clear = PrefabThumbnailSettings.BackgroundColor;
            float scanMax = PrefabThumbnailSettings.ScanMaxSeconds;
            float pending = 0f;
            float lastVisibleTime = -1f;
            for (float time = 0f; time <= scanMax + 0.0001f; time += ScanStepSeconds)
            {
                pending = VfxSimulationUtility.QueueAdvance(ctx.Effects, pending + (time > 0f ? ScanStepSeconds : 0f));
                yield return WaitForLiveFrames(ctx, SettleFrames);
                if (ctx.FocusLost)
                    yield break;

                using (PreviewRenderCompatibilityUtility.PushShaderTime(time))
                {
                    if (!RenderToTexture(ctx, ctx.Probe, ProbeSize))
                        continue;
                }

                Color32[] pixels = ctx.Probe.GetPixels32();
                snapshots.Add(pixels);
                times.Add(time);

                if (TryMeasureVisiblePixels(pixels, ProbeSize, ProbeSize, clear, null, out _, out _))
                    lastVisibleTime = time;
                else if (lastVisibleTime >= 0f && time - lastVisibleTime >= EmptyTailSeconds)
                    break;

                if (EndsSettled(snapshots))
                    break;
            }

            ScanResult result = default;
            // A settled frame that is empty is just the clear color, which the plain measure already handles.
            if (EndsSettled(snapshots)
                && TryMeasureVisiblePixels(snapshots[snapshots.Count - 1], ProbeSize, ProbeSize, clear, null, out _, out _))
            {
                result.Baseline = snapshots[snapshots.Count - 1];
                PickBestFrame(snapshots, times, clear, result.Baseline, ref result);
            }

            // An effect that never changes has nothing to pick against its own final frame.
            if (!result.Found)
            {
                result.Baseline = null;
                PickBestFrame(snapshots, times, clear, null, ref result);
            }

            onDone(result);
        }

        private static void PickBestFrame(List<Color32[]> snapshots, List<float> times, Color32 clear, Color32[] baseline, ref ScanResult result)
        {
            float bestScore = 0f;
            for (int i = 0; i < snapshots.Count; i++)
            {
                if (!TryMeasureVisiblePixels(snapshots[i], ProbeSize, ProbeSize, clear, baseline, out float score, out _))
                    continue;

                if (!result.Found || score > bestScore)
                {
                    result.Found = true;
                    result.BestTime = times[i];
                    bestScore = score;
                }
            }
        }

        // True once the last few frames are identical: the effect has finished moving.
        internal static bool EndsSettled(List<Color32[]> snapshots)
        {
            if (snapshots.Count < SettledSampleCount)
                return false;

            for (int i = snapshots.Count - SettledSampleCount + 1; i < snapshots.Count; i++)
            {
                if (!AreFramesEqual(snapshots[i - 1], snapshots[i]))
                    return false;
            }

            return true;
        }

        private static bool AreFramesEqual(Color32[] a, Color32[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            for (int i = 0; i < a.Length; i++)
            {
                if (ChannelDifference(a[i], b[i]) > VisibleChannelTolerance)
                    return false;
            }

            return true;
        }

        // Ends the slice until the engine has run the given number of frames with the editor focused, drawing the
        // effect each frame. A frame without focus may have dropped queued steps, so the caller restarts from
        // Reinit when FocusLost is set.
        private static IEnumerator WaitForLiveFrames(RenderContext ctx, int frames)
        {
            int remaining = frames;
            while (remaining > 0)
            {
                yield return PrefabThumbnailRenderJob.WaitForNextEditorUpdate;
                if (!VfxSimulationUtility.IsSimulationLive)
                {
                    ctx.FocusLost = true;
                    while (!VfxSimulationUtility.IsSimulationLive)
                        yield return PrefabThumbnailRenderJob.WaitForNextEditorUpdate;

                    yield break;
                }

                // The engine treats an effect that no camera drew last frame as culled and skips its steps.
                KeepVisible(ctx);
                remaining--;
            }
        }

        private static void KeepVisible(RenderContext ctx)
        {
            ctx.Preview.BeginPreview(new Rect(0f, 0f, ProbeSize, ProbeSize), GUIStyle.none);
            ctx.Preview.Render(true);
            ctx.Preview.EndPreview();
        }

        #endregion

        #region Pixels

        // Renders a small frame and finds the lit area in viewport space.
        private static bool TryProbe(RenderContext ctx, Color32[] baseline, out Rect visibleRect)
        {
            visibleRect = default;
            if (!RenderToTexture(ctx, ctx.Probe, ProbeSize))
                return false;

            Color32 clear = PrefabThumbnailSettings.BackgroundColor;
            return TryMeasureVisiblePixels(ctx.Probe.GetPixels32(), ProbeSize, ProbeSize, clear, baseline, out _, out visibleRect);
        }

        // Score is the mean per-pixel difference from the background (the per-pixel baseline when given, else the
        // clear color), so larger and brighter frames win. Blown-out white pixels count less: a frame-filling flash
        // makes a poor thumbnail.
        internal static bool TryMeasureVisiblePixels(Color32[] pixels, int width, int height, Color32 clear, Color32[] baseline, out float score, out Rect visibleRect)
        {
            score = 0f;
            visibleRect = default;
            int count = width * height;
            if (pixels == null || width <= 0 || height <= 0 || pixels.Length < count || (baseline != null && baseline.Length < count))
                return false;

            int minX = width, minY = height, maxX = -1, maxY = -1;
            float weightedSum = 0f;
            int index = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++, index++)
                {
                    Color32 pixel = pixels[index];
                    int difference = ChannelDifference(pixel, baseline != null ? baseline[index] : clear);
                    if (difference <= VisibleChannelTolerance)
                        continue;

                    bool blownOut = pixel.r >= BlownOutChannel && pixel.g >= BlownOutChannel && pixel.b >= BlownOutChannel;
                    weightedSum += blownOut ? difference * BlownOutWeight : difference;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < minX)
                return false;

            score = weightedSum / (255f * count);
            visibleRect = Rect.MinMaxRect(minX / (float)width, minY / (float)height, (maxX + 1) / (float)width, (maxY + 1) / (float)height);
            return true;
        }

        private static int ChannelDifference(Color32 a, Color32 b)
        {
            return Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        }

        private static bool RenderToTexture(RenderContext ctx, Texture2D destination, int size)
        {
            PreviewRenderUtility preview = ctx.Preview;
            preview.camera.backgroundColor = PrefabThumbnailSettings.BackgroundColor;
            preview.BeginPreview(new Rect(0f, 0f, size, size), GUIStyle.none);
            preview.Render(true);
            Texture rendered = preview.EndPreview();
            if (rendered == null)
                return false;

            RenderTexture captureRt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
            RenderTexture previousActive = RenderTexture.active;
            try
            {
                Graphics.Blit(rendered, captureRt);
                RenderTexture.active = captureRt;
                destination.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                destination.Apply(false, false);
                return true;
            }
            finally
            {
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(captureRt);
            }
        }

        private static Texture2D Capture(RenderContext ctx, int size)
        {
            Texture2D output = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                name = "VfxThumbnail"
            };

            if (RenderToTexture(ctx, output, size))
                return output;

            Object.DestroyImmediate(output);
            return null;
        }

        #endregion

        #region Camera

        private static void FitCameraToBounds(RenderContext ctx)
        {
            Camera camera = ctx.Camera;
            Bounds bounds = ctx.ContentBounds;
            Quaternion rotation = Quaternion.Euler(PrefabThumbnailSettings.CameraPitch, PrefabThumbnailSettings.CameraYaw, 0f);
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 extents = bounds.extents * (1f + PrefabThumbnailSettings.BoundsPadding);
            float tanHalfFov = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);

            float maxRight = 0f;
            float maxUp = 0f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = new Vector3(extents.x * sx, extents.y * sy, extents.z * sz);
                maxRight = Mathf.Max(maxRight, Mathf.Abs(Vector3.Dot(corner, right)));
                maxUp = Mathf.Max(maxUp, Mathf.Abs(Vector3.Dot(corner, up)));
            }

            camera.transform.rotation = rotation;
            // Fit the box's projected silhouette in front of its nearest face.
            float distance = Mathf.Max(maxRight, maxUp) / tanHalfFov + extents.magnitude;
            SetCameraPose(ctx, bounds.center, Mathf.Max(distance, 0.3f));
        }

        // Re-aims at the lit area found by a probe, moves in until it meets the thumbnail fill target, then backs
        // off while the lit area still touches the frame edge (perspective makes near parts grow as it moves in).
        private static void FrameVisiblePixels(RenderContext ctx, Color32[] baseline)
        {
            if (!TryProbe(ctx, baseline, out Rect visibleRect))
                return;

            Vector3 fitPivot = ctx.Pivot;
            float fitDistance = ctx.Distance;
            Transform cameraTransform = ctx.Camera.transform;
            float tanHalfFov = Mathf.Tan(ctx.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfSize = fitDistance * tanHalfFov;
            Vector2 offset = visibleRect.center * 2f - Vector2.one;
            Vector3 pivot = fitPivot + cameraTransform.right * (offset.x * halfSize) + cameraTransform.up * (offset.y * halfSize);

            float extent = Mathf.Clamp01(Mathf.Max(visibleRect.width, visibleRect.height) * (1f + PrefabThumbnailSettings.BoundsPadding));
            float scale = Mathf.Clamp(extent / PrefabThumbnailSettings.ThumbnailFillTarget, MinRefinedDistanceScale, MaxRefinedDistanceScale);
            SetCameraPose(ctx, pivot, fitDistance * scale);

            // The baseline only matches the scan pose, so the edge check cannot tell settled leftovers apart.
            if (baseline != null)
                return;

            for (int i = 0; i < MaxEdgeBackOffSteps; i++)
            {
                if (!TryProbe(ctx, null, out Rect refinedRect))
                {
                    // Nothing in view after re-aiming: keep the full-bounds framing.
                    SetCameraPose(ctx, fitPivot, fitDistance);
                    return;
                }

                if (!TouchesEdge(refinedRect))
                    return;

                SetCameraPose(ctx, ctx.Pivot, ctx.Distance * EdgeBackOffScale);
            }
        }

        internal static bool TouchesEdge(Rect visibleRect)
        {
            const float edge = 1f / ProbeSize;
            return visibleRect.xMin < edge || visibleRect.yMin < edge || visibleRect.xMax > 1f - edge || visibleRect.yMax > 1f - edge;
        }

        private static void SetCameraPose(RenderContext ctx, Vector3 pivot, float distance)
        {
            Camera camera = ctx.Camera;
            ctx.Pivot = pivot;
            ctx.Distance = distance;
            camera.transform.position = pivot - camera.transform.rotation * Vector3.forward * distance;
            camera.nearClipPlane = Mathf.Max(0.01f, distance * 0.01f);
            camera.farClipPlane = distance + ctx.ContentBounds.extents.magnitude * 2f + 10f;
        }

        #endregion
    }
}
