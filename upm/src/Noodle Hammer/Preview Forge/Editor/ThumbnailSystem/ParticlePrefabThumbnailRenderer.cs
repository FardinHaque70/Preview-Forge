using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
// Renders particle prefab thumbnails in isolated preview scenes and outputs textures suitable for Project window display.

namespace NoodleHammer.PreviewForge.Editor
{
    internal sealed class ParticlePrefabThumbnailRenderer : IPrefabThumbnailRenderer, IIncrementalPrefabThumbnailRenderer
    {
        private const float CoarseSampleStep = 1f / 30f;
        private const float RefineSampleStep = 1f / 120f;
        private const float EarlyBurstSampleStep = 1f / 180f;
        private const float EarlyBurstScanSeconds = 0.6f;
        private const float IntensityWindowSampleStep = 1f / 180f;
        private const float HighIntensityThresholdNormalized = 0.9f;
        private const float RefineWindowHalfSpan = 0.08f;
        private const float FallbackStep = 1f / 60f;
        private const float SimulationStep = 1f / 60f;
        private const int MaxParticleBuffer = 10000;
        private const int MaxRefineSeeds = 5;
        private const float MinRefineSeedSeparation = 1f / 30f;
        private const float MinAxisExtent = 0.02f;
        private const int MinParticlesForTightFraming = 8;
        private const float BaseMinFillDistanceScale = 0.68f;
        private const float TinyBurstMinFillDistanceScale = 0.50f;
        private const float TinyBurstCoverageLow = 0.06f;
        private const float TinyBurstCoverageHigh = 0.20f;
        private const float MinInViewAfterFill = 0.82f;
        private const int FillSafetyIterations = 4;
        private const uint DeterministicSeedBase = 101u;
        private const int MaxPixelCandidatesByLiveCount = 6;
        private const int MaxPixelCandidatesByCoverage = 3;
        private const float MinPixelCandidateSeparation = 0.12f;
        // Thin or sparse particles can fall below one probe pixel, so particle probes are larger than VFX ones.
        private const int ProbeSize = 128;
        private const float UnclampedMaxParticleSize = 100f;
        // Probe distances as multiples of the bounds fit: wider first so nothing outside the bounds is clipped,
        // then closer for effects too small or faint to register from the fit distance.
        private static readonly float[] ProbeDistanceScales = { 1.5f, 1f, 0.5f, 0.25f };
        private const int PixelRefinePasses = 2;
        private static readonly int GameObjectWorldPositionShaderId = Shader.PropertyToID("_GameObjectWorldPosition");

        private static readonly ParticleSystem.Particle[] ParticleBuffer = new ParticleSystem.Particle[MaxParticleBuffer];

        public PrefabThumbnailAssetKind Kind => PrefabThumbnailAssetKind.ParticlePrefab;
        public int Priority => 100;
        public bool RequiresEditorUpdates => false;

        public PrefabThumbnailSupportInfo GetSupportInfo(GameObject prefab, string guid, string assetPath)
        {
            if (prefab == null)
                return PrefabThumbnailSupportInfo.Unsupported;

            return PrefabThumbnailDetection.IsParticlePrefab(prefab)
                ? new PrefabThumbnailSupportInfo(true, PrefabThumbnailAssetKind.ParticlePrefab, Priority)
                : PrefabThumbnailSupportInfo.Unsupported;
        }

        #region Render Job

        // Everything one render owns. It lives across editor updates while the job is in progress.
        private sealed class RenderContext
        {
            public string AssetPath;
            public PrefabThumbnailSurface Surface;
            public GameObject Instance;
            public PreviewRenderUtility Preview;
            public ParticleSystem[] Systems;
            public Renderer[] Renderers;
            public bool[] RendererStates;
            public bool NeedsMotion;
            public Vector3 RootPosition;
            public Quaternion RootRotation;
            public float Elapsed;
            public bool FirstStep;
            public Texture2D Probe;
            public CameraPose Pose;
            public Texture2D Result;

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
            }
        }

        private sealed class CandidateResult
        {
            public bool Found;
            public ParticleFrameCandidate Candidate;
            // Every frame sampled during the search; the pixel pass picks its contenders from here.
            public List<ParticleFrameCandidate> Pool;
        }

        // Where the camera looks, how far back it sits, and the content depth that sets its clip planes.
        private struct CameraPose
        {
            public Vector3 Pivot;
            public float Distance;
            public float Depth;
        }

        private sealed class ScanState
        {
            public int PeakLiveCount;
            public bool HasCoverageFallback;
            public ParticleFrameCandidate CoverageFallback;
        }

        public Texture2D Render(string assetPath, PrefabThumbnailSurface surface)
        {
            using (PrefabThumbnailRenderJob job = BeginRender(assetPath, surface))
            {
                job.RunToCompletion();
                return job.TakeResult();
            }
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
                    $"[Preview Forge] Skipped particle thumbnail for '{assetPath}' after {timeoutSeconds:F1}s of render work. " +
                    "Increase Particle > Render Timeout if you want to allow heavier VFX previews."));
        }

        private static IEnumerator RenderRoutine(RenderContext ctx)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ctx.AssetPath);
            if (prefab == null)
                yield break;

            int thumbnailSize = PrefabThumbnailSettings.GetRenderSize(ctx.Surface);

            ctx.Instance = Object.Instantiate(prefab);
            ctx.Instance.hideFlags = HideFlags.HideAndDontSave;
            ForceActivateHierarchy(ctx.Instance);
            ctx.RootPosition = ctx.Instance.transform.position;
            ctx.RootRotation = ctx.Instance.transform.rotation;

            ctx.Systems = ctx.Instance.GetComponentsInChildren<ParticleSystem>(true);
            if (ctx.Systems == null || ctx.Systems.Length == 0)
                yield break;
            EnsureDeterministicSeeds(ctx.Systems, ctx.Instance.transform);

            ctx.Preview = new PreviewRenderUtility(true);
            ctx.Preview.camera.clearFlags = CameraClearFlags.SolidColor;
            ctx.Preview.camera.backgroundColor = PrefabThumbnailSettings.BackgroundColor;
            PreviewCameraSceneTextures.Enable(ctx.Preview.camera);
            ctx.Preview.cameraFieldOfView = PrefabThumbnailSettings.CameraFov;
            ctx.Preview.camera.nearClipPlane = 0.01f;
            ctx.Preview.camera.farClipPlane = 1000f;
            ctx.Preview.lights[0].intensity = 1.3f;
            ctx.Preview.lights[0].transform.rotation = MainLightRotation;
            ctx.Preview.lights[1].intensity = 0f;
            ctx.Preview.AddSingleGO(ctx.Instance);
            ctx.Probe = new Texture2D(ProbeSize, ProbeSize, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };

            ctx.Renderers = ctx.Instance.GetComponentsInChildren<Renderer>(true);
            LiftScreenSizeClamp(ctx.Renderers);
            ctx.RendererStates = CaptureRendererEnabledStates(ctx.Renderers);
            PreviewRenderCompatibilityUtility.SetRenderersEnabled(ctx.Renderers, false);

            ctx.NeedsMotion = ParticleMotionDetectionUtility.NeedsMotion(ctx.Systems);
            yield return null;

            // Grid and list thumbnails share the same frame choice; only the output size differs.
            string frameSolveKey = BuildFrameSolveKey(ctx.AssetPath);
            if (TryGetFrameSolve(frameSolveKey, out FrameSolve cachedSolve))
            {
                ResetSimulation(ctx);
                yield return AdvanceSimulationRoutine(ctx, cachedSolve.Time);
                yield return null;
                SetPose(ctx, cachedSolve.Pose);
                ctx.Result = RenderCurrentFrame(ctx, thumbnailSize, cachedSolve.Time);
                yield break;
            }

            float coarseScanMax = Mathf.Min(GetScanMaxSeconds(ctx.Systems, useMaxLifetime: false), PrefabThumbnailSettings.ScanMaxSeconds);
            CandidateResult best = new CandidateResult();
            yield return FindBestCandidateRoutine(ctx, coarseScanMax, best);
            if (best.Found)
                yield return PickMostVisibleCandidateRoutine(ctx, best);

            float targetTime = best.Found ? best.Candidate.Time : CoarseSampleStep;
            Bounds targetBounds = best.Found ? best.Candidate.Bounds : new Bounds(Vector3.zero, Vector3.one * 2f);

            ResetSimulation(ctx);
            yield return AdvanceSimulationRoutine(ctx, targetTime);

            if (CountLiveParticles(ctx.Systems) <= 0)
            {
                float fallbackScanMax = Mathf.Min(GetScanMaxSeconds(ctx.Systems, useMaxLifetime: true), PrefabThumbnailSettings.ScanMaxSeconds);
                CandidateResult firstVisible = new CandidateResult();
                yield return FindFirstVisibleRoutine(ctx, fallbackScanMax, firstVisible);
                if (firstVisible.Found)
                {
                    targetTime = firstVisible.Candidate.Time;
                    targetBounds = firstVisible.Candidate.Bounds;
                    ResetSimulation(ctx);
                    yield return AdvanceSimulationRoutine(ctx, targetTime);
                }
            }

            if (targetBounds.size.sqrMagnitude <= 0.0001f)
                targetBounds = ComputeVisualBounds(ctx.Systems);

            // Frame what actually renders: particle bounds include transparent sprite padding and faint particles.
            // Fall back to the bounds-based fill when the probe sees nothing against the background.
            yield return null;
            ctx.Pose = FrameCamera(ctx.Camera, targetBounds, ctx.NeedsMotion, applyTargetFill: false);
            if (!FrameVisiblePixels(ctx, targetTime))
                ctx.Pose = FrameCamera(ctx.Camera, targetBounds, ctx.NeedsMotion, applyTargetFill: true);

            StoreFrameSolve(frameSolveKey, targetTime, ctx.Pose);

            // Start the final render in a fresh slice; it can't be split further.
            yield return null;
            ctx.Result = RenderCurrentFrame(ctx, thumbnailSize, targetTime);
        }

        #endregion

        #region Frame Solve Cache

        private readonly struct FrameSolve
        {
            public readonly float Time;
            public readonly CameraPose Pose;

            public FrameSolve(float time, CameraPose pose)
            {
                Time = time;
                Pose = pose;
            }
        }

        private const int MaxFrameSolveEntries = 64;
        private static readonly Dictionary<string, FrameSolve> FrameSolves = new(StringComparer.Ordinal);

        // Keyed by asset content and visual settings so a changed prefab or framing setting re-solves.
        private static string BuildFrameSolveKey(string assetPath)
        {
            string dependencyHash;
            try
            {
                dependencyHash = AssetDatabase.GetAssetDependencyHash(assetPath).ToString();
            }
            catch
            {
                return null;
            }

            return $"{assetPath}|{dependencyHash}|{PrefabThumbnailSettings.GetPersistentSettingsToken()}";
        }

        private static bool TryGetFrameSolve(string key, out FrameSolve solve)
        {
            solve = default;
            return key != null && FrameSolves.TryGetValue(key, out solve);
        }

        private static void StoreFrameSolve(string key, float time, CameraPose pose)
        {
            if (key == null)
                return;

            if (FrameSolves.Count >= MaxFrameSolveEntries)
                FrameSolves.Clear();

            FrameSolves[key] = new FrameSolve(time, pose);
        }

        #endregion

        #region Frame Search

        private static IEnumerator FindBestCandidateRoutine(RenderContext ctx, float scanMax, CandidateResult result)
        {
            result.Found = false;
            if (scanMax <= 0f)
                yield break;

            ScanState scan = new ScanState();
            List<ParticleFrameCandidate> coarseCandidates = new List<ParticleFrameCandidate>(96);
            yield return SampleCandidatesRoutine(ctx, 0f, scanMax, CoarseSampleStep, coarseCandidates, scan);

            if (coarseCandidates.Count == 0)
            {
                if (scan.HasCoverageFallback)
                {
                    result.Found = true;
                    result.Candidate = scan.CoverageFallback;
                }

                yield break;
            }

            List<ParticleFrameCandidate> allCandidates = new List<ParticleFrameCandidate>(coarseCandidates.Count + 128);
            allCandidates.AddRange(coarseCandidates);
            result.Pool = allCandidates;

            float earlyBurstEnd = Mathf.Min(scanMax, EarlyBurstScanSeconds);
            if (earlyBurstEnd > 0.0001f)
                yield return SampleCandidatesRoutine(ctx, 0f, earlyBurstEnd, EarlyBurstSampleStep, allCandidates, scan);

            List<float> refineSeeds = SelectTopRefineSeedTimes(coarseCandidates, MaxRefineSeeds);
            List<Vector2> refineRanges = BuildMergedRefineRanges(refineSeeds, scanMax, RefineWindowHalfSpan);
            for (int i = 0; i < refineRanges.Count; i++)
            {
                Vector2 range = refineRanges[i];
                yield return SampleCandidatesRoutine(ctx, range.x, range.y, RefineSampleStep, allCandidates, scan);
            }

            CandidateResult intensityWindow = new CandidateResult();
            yield return HighIntensityWindowMidpointRoutine(ctx, scanMax, scan.PeakLiveCount, intensityWindow);
            if (intensityWindow.Found)
            {
                result.Found = true;
                result.Candidate = intensityWindow.Candidate;
                yield break;
            }

            if (TrySelectPeakAliveCandidate(allCandidates, out ParticleFrameCandidate peakCandidate))
            {
                result.Found = true;
                result.Candidate = peakCandidate;
                yield break;
            }

            if (scan.HasCoverageFallback)
            {
                result.Found = true;
                result.Candidate = scan.CoverageFallback;
            }
        }

        private static IEnumerator HighIntensityWindowMidpointRoutine(RenderContext ctx, float scanMax, int peakLiveCount, CandidateResult result)
        {
            result.Found = false;
            if (scanMax <= 0f || peakLiveCount <= 0)
                yield break;

            int liveThreshold = Mathf.Max(1, Mathf.CeilToInt(peakLiveCount * HighIntensityThresholdNormalized));
            float sampleStep = Mathf.Max(1f / 1000f, IntensityWindowSampleStep);

            ResetSimulation(ctx);

            bool inWindow = false;
            float windowStart = 0f;
            float windowEnd = 0f;
            int windowSampleCount = 0;
            int windowLiveSum = 0;
            int windowPeakLive = 0;
            float windowPeakTime = 0f;

            bool hasBestWindow = false;
            float bestWindowStart = 0f;
            float bestWindowEnd = 0f;
            float bestWindowPeakTime = 0f;
            float bestWindowScore = -1f;
            float bestWindowDuration = 0f;

            while (ctx.Elapsed < scanMax - 0.0001f)
            {
                yield return null;
                AdvanceSimulationTo(ctx, Mathf.Min(scanMax, ctx.Elapsed + sampleStep));

                float elapsed = ctx.Elapsed;
                int liveCount = CountLiveParticles(ctx.Systems);
                bool qualifies = liveCount >= liveThreshold;

                if (qualifies)
                {
                    if (!inWindow)
                    {
                        inWindow = true;
                        windowStart = elapsed;
                        windowEnd = elapsed;
                        windowSampleCount = 0;
                        windowLiveSum = 0;
                        windowPeakLive = 0;
                        windowPeakTime = elapsed;
                    }

                    windowEnd = elapsed;
                    windowSampleCount++;
                    windowLiveSum += liveCount;
                    if (liveCount > windowPeakLive)
                    {
                        windowPeakLive = liveCount;
                        windowPeakTime = elapsed;
                    }
                }
                else if (inWindow)
                {
                    EvaluateIntensityWindow(
                        peakLiveCount,
                        windowStart,
                        windowEnd,
                        windowSampleCount,
                        windowLiveSum,
                        windowPeakLive,
                        windowPeakTime,
                        ref hasBestWindow,
                        ref bestWindowStart,
                        ref bestWindowEnd,
                        ref bestWindowPeakTime,
                        ref bestWindowScore,
                        ref bestWindowDuration);
                    inWindow = false;
                }
            }

            if (inWindow)
            {
                EvaluateIntensityWindow(
                    peakLiveCount,
                    windowStart,
                    windowEnd,
                    windowSampleCount,
                    windowLiveSum,
                    windowPeakLive,
                    windowPeakTime,
                    ref hasBestWindow,
                    ref bestWindowStart,
                    ref bestWindowEnd,
                    ref bestWindowPeakTime,
                    ref bestWindowScore,
                    ref bestWindowDuration);
            }

            if (!hasBestWindow)
                yield break;

            float midpointTime = (bestWindowStart + bestWindowEnd) * 0.5f;
            yield return SampleCandidateAtTimeRoutine(ctx, midpointTime, result);
            if (result.Found)
                yield break;

            yield return SampleCandidateAtTimeRoutine(ctx, bestWindowPeakTime, result);
        }

        private static void EvaluateIntensityWindow(
            int peakLiveCount,
            float windowStart,
            float windowEnd,
            int windowSampleCount,
            int windowLiveSum,
            int windowPeakLive,
            float windowPeakTime,
            ref bool hasBestWindow,
            ref float bestWindowStart,
            ref float bestWindowEnd,
            ref float bestWindowPeakTime,
            ref float bestWindowScore,
            ref float bestWindowDuration)
        {
            if (windowSampleCount <= 0 || peakLiveCount <= 0)
                return;

            float duration = Mathf.Max(0f, windowEnd - windowStart);
            float averageNormalized = Mathf.Clamp01((float)windowLiveSum / (windowSampleCount * peakLiveCount));
            float peakNormalized = Mathf.Clamp01((float)windowPeakLive / peakLiveCount);
            float score = averageNormalized * 0.75f + peakNormalized * 0.25f;

            bool isBetter = !hasBestWindow
                || score > bestWindowScore + 0.0001f
                || (Mathf.Abs(score - bestWindowScore) <= 0.0001f && duration > bestWindowDuration + 0.0001f)
                || (Mathf.Abs(score - bestWindowScore) <= 0.0001f
                    && Mathf.Abs(duration - bestWindowDuration) <= 0.0001f
                    && windowStart < bestWindowStart);

            if (!isBetter)
                return;

            hasBestWindow = true;
            bestWindowStart = windowStart;
            bestWindowEnd = windowEnd;
            bestWindowPeakTime = windowPeakTime;
            bestWindowScore = score;
            bestWindowDuration = duration;
        }

        private static IEnumerator SampleCandidatesRoutine(
            RenderContext ctx,
            float startTime,
            float endTime,
            float sampleStep,
            List<ParticleFrameCandidate> output,
            ScanState scan)
        {
            if (output == null)
                yield break;

            float clampedStart = Mathf.Max(0f, startTime);
            float clampedEnd = Mathf.Max(clampedStart, endTime);
            if (clampedEnd - clampedStart <= 0.0001f)
                yield break;

            float step = Mathf.Max(1f / 1000f, sampleStep);

            ResetSimulation(ctx);
            if (clampedStart > 0f)
                yield return AdvanceSimulationRoutine(ctx, clampedStart);

            while (ctx.Elapsed < clampedEnd - 0.0001f)
            {
                yield return null;
                AdvanceSimulationTo(ctx, Mathf.Min(clampedEnd, ctx.Elapsed + step));

                int liveCount = CountLiveParticles(ctx.Systems);
                if (liveCount <= 0)
                    continue;

                if (liveCount > scan.PeakLiveCount)
                    scan.PeakLiveCount = liveCount;

                Bounds bounds = ComputeVisualBounds(ctx.Systems);
                FrameCamera(ctx.Camera, bounds, ctx.NeedsMotion, applyTargetFill: false);
                EstimateVisibilityMetrics(ctx.Camera, bounds, out float coverage, out float inViewRatio, out float centerBias);

                ParticleFrameCandidate candidate = new ParticleFrameCandidate(
                    ctx.Elapsed,
                    score: 0f,
                    bounds,
                    liveCount,
                    coverage,
                    inViewRatio,
                    centerBias);

                output.Add(candidate);

                if (!scan.HasCoverageFallback
                    || coverage > scan.CoverageFallback.Coverage
                    || (Mathf.Approximately(coverage, scan.CoverageFallback.Coverage) && inViewRatio > scan.CoverageFallback.InViewRatio))
                {
                    scan.CoverageFallback = candidate;
                    scan.HasCoverageFallback = true;
                }
            }
        }

        private static bool TrySelectPeakAliveCandidate(List<ParticleFrameCandidate> candidates, out ParticleFrameCandidate bestCandidate)
        {
            bestCandidate = default;
            bool found = false;

            for (int i = 0; i < candidates.Count; i++)
            {
                ParticleFrameCandidate candidate = candidates[i];
                if (!found
                    || candidate.LiveCount > bestCandidate.LiveCount
                    || (candidate.LiveCount == bestCandidate.LiveCount && candidate.Time < bestCandidate.Time))
                {
                    bestCandidate = candidate;
                    found = true;
                }
            }

            return found;
        }

        private static IEnumerator SampleCandidateAtTimeRoutine(RenderContext ctx, float sampleTime, CandidateResult result)
        {
            result.Found = false;
            float clampedTime = Mathf.Max(0f, sampleTime);

            ResetSimulation(ctx);
            yield return AdvanceSimulationRoutine(ctx, clampedTime);

            int liveCount = CountLiveParticles(ctx.Systems);
            if (liveCount <= 0)
                yield break;

            Bounds bounds = ComputeVisualBounds(ctx.Systems);
            FrameCamera(ctx.Camera, bounds, ctx.NeedsMotion, applyTargetFill: false);
            EstimateVisibilityMetrics(ctx.Camera, bounds, out float coverage, out float inViewRatio, out float centerBias);
            result.Candidate = new ParticleFrameCandidate(
                clampedTime,
                score: 0f,
                bounds,
                liveCount,
                coverage,
                inViewRatio,
                centerBias);
            result.Found = true;
        }

        private static List<float> SelectTopRefineSeedTimes(List<ParticleFrameCandidate> coarseCandidates, int maxSeeds)
        {
            List<ParticleFrameCandidate> scored = new List<ParticleFrameCandidate>(coarseCandidates.Count);
            for (int i = 0; i < coarseCandidates.Count; i++)
            {
                scored.Add(coarseCandidates[i]);
            }

            scored.Sort((a, b) =>
            {
                int byLive = b.LiveCount.CompareTo(a.LiveCount);
                if (byLive != 0)
                    return byLive;

                int byCoverage = b.Coverage.CompareTo(a.Coverage);
                if (byCoverage != 0)
                    return byCoverage;

                return b.InViewRatio.CompareTo(a.InViewRatio);
            });

            List<float> seeds = new List<float>(Mathf.Max(0, maxSeeds));
            for (int i = 0; i < scored.Count && seeds.Count < maxSeeds; i++)
            {
                float time = scored[i].Time;
                bool tooClose = false;
                for (int j = 0; j < seeds.Count; j++)
                {
                    if (Mathf.Abs(seeds[j] - time) < MinRefineSeedSeparation)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                    seeds.Add(time);
            }

            return seeds;
        }

        private static List<Vector2> BuildMergedRefineRanges(List<float> seedTimes, float scanMax, float halfSpan)
        {
            List<Vector2> ranges = new List<Vector2>();
            if (seedTimes == null || seedTimes.Count == 0)
                return ranges;

            List<float> sorted = new List<float>(seedTimes);
            sorted.Sort();

            float clampedHalfSpan = Mathf.Max(0f, halfSpan);
            float clampedScanMax = Mathf.Max(0f, scanMax);

            for (int i = 0; i < sorted.Count; i++)
            {
                float seed = Mathf.Clamp(sorted[i], 0f, clampedScanMax);
                float start = Mathf.Max(0f, seed - clampedHalfSpan);
                float end = Mathf.Min(clampedScanMax, seed + clampedHalfSpan);
                if (end <= start + 0.0001f)
                    continue;

                if (ranges.Count == 0)
                {
                    ranges.Add(new Vector2(start, end));
                    continue;
                }

                int last = ranges.Count - 1;
                Vector2 previous = ranges[last];
                if (start <= previous.y + 0.0001f)
                {
                    ranges[last] = new Vector2(previous.x, Mathf.Max(previous.y, end));
                }
                else
                {
                    ranges.Add(new Vector2(start, end));
                }
            }

            return ranges;
        }

        internal static List<float> BuildRefineSampleTimelineForTests(float[] seedTimes, float scanMax, float halfSpan, float step)
        {
            List<float> seeds = new List<float>();
            if (seedTimes != null)
            {
                for (int i = 0; i < seedTimes.Length; i++)
                    seeds.Add(seedTimes[i]);
            }

            List<Vector2> ranges = BuildMergedRefineRanges(seeds, scanMax, halfSpan);
            List<float> timeline = new List<float>();
            float sampleStep = Mathf.Max(1f / 1000f, step);

            for (int i = 0; i < ranges.Count; i++)
            {
                float elapsed = ranges[i].x;
                while (elapsed < ranges[i].y - 0.0001f)
                {
                    elapsed = Mathf.Min(ranges[i].y, elapsed + sampleStep);
                    timeline.Add(elapsed);
                }
            }

            return timeline;
        }

        private static IEnumerator FindFirstVisibleRoutine(RenderContext ctx, float scanMax, CandidateResult result)
        {
            result.Found = false;
            ResetSimulation(ctx);

            while (ctx.Elapsed < scanMax - 0.0001f)
            {
                yield return null;
                AdvanceSimulationTo(ctx, Mathf.Min(scanMax, ctx.Elapsed + FallbackStep));

                int liveCount = CountLiveParticles(ctx.Systems);
                if (liveCount <= 0)
                    continue;

                Bounds bounds = ComputeVisualBounds(ctx.Systems);
                FrameCamera(ctx.Camera, bounds, ctx.NeedsMotion, applyTargetFill: false);
                EstimateVisibilityMetrics(ctx.Camera, bounds, out float coverage, out _, out _);
                if (coverage > 0.0001f)
                {
                    result.Candidate = new ParticleFrameCandidate(ctx.Elapsed, 0f, bounds, liveCount, coverage, 0f, 0f);
                    result.Found = true;
                    yield break;
                }
            }
        }

        #endregion

        #region Pixel Framing

        // Renders the contenders from one shared camera and keeps the frame that shows the most: live particle
        // counts include faded and tiny particles, while the probe sees what the thumbnail will actually show.
        private static IEnumerator PickMostVisibleCandidateRoutine(RenderContext ctx, CandidateResult best)
        {
            List<ParticleFrameCandidate> contenders = SelectPixelContenders(best.Candidate, best.Pool);
            if (contenders.Count <= 1)
                yield break;

            Bounds union = contenders[0].Bounds;
            for (int i = 1; i < contenders.Count; i++)
                union.Encapsulate(contenders[i].Bounds);

            FrameCamera(ctx.Camera, union, ctx.NeedsMotion, applyTargetFill: false);
            ResetSimulation(ctx);

            float bestScore = 0f;
            int bestIndex = -1;
            for (int i = 0; i < contenders.Count; i++)
            {
                yield return AdvanceSimulationRoutine(ctx, contenders[i].Time);
                if (TryProbe(ctx, contenders[i].Time, out float score, out _) && score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0)
                best.Candidate = contenders[bestIndex];
        }

        // The current pick, the frames with the most live particles and the frames with the widest bounds, kept
        // apart in time so similar neighbouring frames don't crowd out other moments. Sorted by time so one
        // simulation pass visits them all.
        private static List<ParticleFrameCandidate> SelectPixelContenders(ParticleFrameCandidate current, List<ParticleFrameCandidate> pool)
        {
            List<ParticleFrameCandidate> contenders = new List<ParticleFrameCandidate> { current };
            if (pool == null || pool.Count == 0)
                return contenders;

            List<ParticleFrameCandidate> sorted = new List<ParticleFrameCandidate>(pool);
            sorted.Sort((a, b) => b.LiveCount != a.LiveCount ? b.LiveCount.CompareTo(a.LiveCount) : b.Coverage.CompareTo(a.Coverage));
            AddSeparatedContenders(sorted, contenders, MaxPixelCandidatesByLiveCount);

            sorted.Sort((a, b) => b.Coverage.CompareTo(a.Coverage));
            AddSeparatedContenders(sorted, contenders, MaxPixelCandidatesByCoverage);

            contenders.Sort((a, b) => a.Time.CompareTo(b.Time));
            return contenders;
        }

        private static void AddSeparatedContenders(List<ParticleFrameCandidate> ranked, List<ParticleFrameCandidate> contenders, int maxToAdd)
        {
            int added = 0;
            for (int i = 0; i < ranked.Count && added < maxToAdd; i++)
            {
                bool tooClose = false;
                for (int j = 0; j < contenders.Count; j++)
                {
                    if (Mathf.Abs(contenders[j].Time - ranked[i].Time) < MinPixelCandidateSeparation)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (tooClose)
                    continue;

                contenders.Add(ranked[i]);
                added++;
            }
        }

        // Probes from the widest distance that shows something (see ProbeDistanceScales), re-aims at
        // the lit area and moves in to the fill target, then backs off while the lit area touches the frame edge.
        private static bool FrameVisiblePixels(RenderContext ctx, float frameTime)
        {
            CameraPose fit = ctx.Pose;
            CameraPose pose = fit;
            Rect visibleRect = default;
            bool found = false;
            for (int i = 0; i < ProbeDistanceScales.Length && !found; i++)
            {
                pose.Distance = fit.Distance * ProbeDistanceScales[i];
                SetPose(ctx, pose);
                found = TryProbe(ctx, frameTime, out _, out visibleRect);
            }

            if (!found)
            {
                SetPose(ctx, fit);
                return false;
            }

            Quaternion rotation = GetCameraRotation();
            for (int pass = 0; pass < PixelRefinePasses; pass++)
            {
                ThumbnailPixelFraming.RefinePose(visibleRect, pose.Pivot, pose.Distance, rotation, ctx.Camera.fieldOfView, out pose.Pivot, out pose.Distance);
                SetPose(ctx, pose);
                if (!TryProbe(ctx, frameTime, out _, out visibleRect))
                {
                    SetPose(ctx, fit);
                    return false;
                }

                if (ThumbnailPixelFraming.TouchesEdge(visibleRect))
                    break;
            }

            for (int i = 0; i < ThumbnailPixelFraming.MaxEdgeBackOffSteps && ThumbnailPixelFraming.TouchesEdge(visibleRect); i++)
            {
                pose.Distance *= ThumbnailPixelFraming.EdgeBackOffScale;
                SetPose(ctx, pose);
                if (!TryProbe(ctx, frameTime, out _, out visibleRect))
                    break;
            }

            return true;
        }

        private static bool TryProbe(RenderContext ctx, float frameTime, out float score, out Rect visibleRect)
        {
            score = 0f;
            visibleRect = default;
            int size = ProbeSize;
            if (!RenderInto(ctx, ctx.Probe, size, frameTime))
                return false;

            Color32 clear = PrefabThumbnailSettings.BackgroundColor;
            return ThumbnailPixelFraming.TryMeasureVisiblePixels(ctx.Probe.GetPixels32(), size, size, clear, null, out score, out visibleRect);
        }

        #endregion

        private static Texture2D RenderCurrentFrame(RenderContext ctx, int thumbnailSize, float frameTime)
        {
            Texture2D output = new Texture2D(thumbnailSize, thumbnailSize, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                name = "ParticleThumbnail"
            };

            if (RenderInto(ctx, output, thumbnailSize, frameTime))
                return output;

            Object.DestroyImmediate(output);
            return null;
        }

        private static bool RenderInto(RenderContext ctx, Texture2D destination, int size, float frameTime)
        {
            PreviewRenderUtility preview = ctx.Preview;
            using (PreviewRenderCompatibilityUtility.PushShaderTime(frameTime))
            {
                SyncWorldPositionShaderOffsets(ctx.Renderers);
                preview.camera.backgroundColor = PrefabThumbnailSettings.BackgroundColor;
                preview.BeginPreview(new Rect(0f, 0f, size, size), GUIStyle.none);
                using (PreviewRenderCompatibilityUtility.EnableRenderersScoped(ctx.Renderers, ctx.RendererStates))
                {
                    PreviewRenderCompatibilityUtility.RenderPreviewWithCameraPath(preview);
                }

                Texture rendered = preview.EndPreview();
                if (rendered == null)
                    return false;

                RenderTexture captureRt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
                captureRt.filterMode = FilterMode.Bilinear;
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
        }

        // Max Particle Size caps each particle's size as a fraction of the screen. The thumbnail camera moves close on
        // purpose, so the cap would shrink the effect relative to the frame; lift it on the temporary instance.
        private static void LiftScreenSizeClamp(Renderer[] renderers)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer particleRenderer)
                    particleRenderer.maxParticleSize = Mathf.Max(particleRenderer.maxParticleSize, UnclampedMaxParticleSize);
            }
        }

        private static bool[] CaptureRendererEnabledStates(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0)
                return new bool[0];

            var states = new bool[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                states[i] = renderer != null && renderer.enabled;
            }

            return states;
        }

        private static void SyncWorldPositionShaderOffsets(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0)
                return;

            MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                    continue;

                Material[] sharedMaterials = renderer.sharedMaterials;
                bool requiresOffsetSync = false;
                for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
                {
                    Material material = sharedMaterials[materialIndex];
                    if (material == null
                        || !material.HasProperty(GameObjectWorldPositionShaderId)
                        || !material.IsKeywordEnabled("_CFXR_LIGHTING_WPOS_OFFSET"))
                    {
                        continue;
                    }

                    requiresOffsetSync = true;
                    break;
                }

                if (!requiresOffsetSync)
                {
                    continue;
                }

                renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetVector(GameObjectWorldPositionShaderId, renderer.transform.position);
                renderer.SetPropertyBlock(propertyBlock);
                propertyBlock.Clear();
            }
        }

        private static float GetScanMaxSeconds(ParticleSystem[] systems, bool useMaxLifetime)
        {
            float max = 0.1f;
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                ParticleSystem.MainModule main = ps.main;
                float lifetime = useMaxLifetime
                    ? GetLifetime(main.startLifetime, wantMax: true)
                    : GetLifetime(main.startLifetime, wantMax: false);
                max = Mathf.Max(max, main.duration + lifetime);
            }

            return max;
        }

        private static float GetLifetime(ParticleSystem.MinMaxCurve curve, bool wantMax)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant:
                    return curve.constant;
                case ParticleSystemCurveMode.TwoConstants:
                    return wantMax ? Mathf.Max(curve.constantMin, curve.constantMax) : Mathf.Min(curve.constantMin, curve.constantMax);
                default:
                    return curve.curveMultiplier;
            }
        }

        private static void ResetSimulation(RenderContext ctx)
        {
            ParticleSystem[] systems = ctx.Systems;
            GameObject instance = ctx.Instance;
            ctx.Elapsed = 0f;
            ctx.FirstStep = true;
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                ps.Stop(withChildren: false, stopBehavior: ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Clear(withChildren: false);
            }

            if (instance == null)
                return;

            if (ctx.NeedsMotion)
            {
                ApplyMotionPose(instance, 0f, ctx.RootPosition, ctx.RootRotation);
            }
            else
            {
                instance.transform.position = ctx.RootPosition;
                instance.transform.rotation = ctx.RootRotation;
            }
        }

        private static IEnumerator AdvanceSimulationRoutine(RenderContext ctx, float targetTime)
        {
            while (ctx.Elapsed < targetTime - 0.0001f)
            {
                StepSimulation(ctx, targetTime);
                yield return null;
            }
        }

        private static void AdvanceSimulationTo(RenderContext ctx, float targetTime)
        {
            while (ctx.Elapsed < targetTime - 0.0001f)
                StepSimulation(ctx, targetTime);
        }

        private static void StepSimulation(RenderContext ctx, float targetTime)
        {
            float dt = Mathf.Min(SimulationStep, targetTime - ctx.Elapsed);
            float nextElapsed = ctx.Elapsed + dt;

            if (ctx.NeedsMotion && ctx.Instance != null)
                ApplyMotionPose(ctx.Instance, nextElapsed, ctx.RootPosition, ctx.RootRotation);

            ParticleSystem[] systems = ctx.Systems;
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                ps.Simulate(dt, withChildren: false, restart: ctx.FirstStep, fixedTimeStep: false);
            }

            ctx.Elapsed = nextElapsed;
            ctx.FirstStep = false;
        }

        private static int CountLiveParticles(ParticleSystem[] systems)
        {
            int total = 0;
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps != null)
                    total += ps.particleCount;
            }

            return total;
        }

        private static void EnsureDeterministicSeeds(ParticleSystem[] systems, Transform root)
        {
            if (systems == null || systems.Length == 0 || root == null)
                return;

            List<(string key, ParticleSystem system)> orderedSystems = new List<(string, ParticleSystem)>(systems.Length);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                string seedKey = BuildSeedKey(ps, root);
                orderedSystems.Add((seedKey, ps));
            }

            orderedSystems.Sort((a, b) => string.CompareOrdinal(a.key, b.key));

            uint seed = DeterministicSeedBase;
            for (int i = 0; i < orderedSystems.Count; i++)
            {
                ParticleSystem ps = orderedSystems[i].system;
                if (ps == null)
                    continue;

                ps.Stop(withChildren: false, stopBehavior: ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Clear(withChildren: false);
                ps.useAutoRandomSeed = false;
                ps.randomSeed = seed++;
            }
        }

        private static string BuildSeedKey(ParticleSystem ps, Transform root)
        {
            if (ps == null || root == null)
                return "<null>";

            StringBuilder builder = new StringBuilder(96);
            Transform current = ps.transform;
            if (current == root)
            {
                builder.Append("<root>");
            }
            else
            {
                List<string> segments = new List<string>(8);
                while (current != null && current != root)
                {
                    segments.Add(current.name);
                    current = current.parent;
                }

                for (int i = segments.Count - 1; i >= 0; i--)
                {
                    if (builder.Length > 0)
                        builder.Append('/');

                    builder.Append(segments[i]);
                }
            }

            ParticleSystem[] systemsOnTransform = ps.transform.GetComponents<ParticleSystem>();
            int localIndex = 0;
            for (int i = 0; i < systemsOnTransform.Length; i++)
            {
                if (systemsOnTransform[i] == ps)
                {
                    localIndex = i;
                    break;
                }
            }

            builder.Append('#');
            builder.Append(localIndex);
            return builder.ToString();
        }

        private static Bounds ComputeVisualBounds(ParticleSystem[] systems)
        {
            bool hasParticles = false;
            Bounds fullBounds = new Bounds(Vector3.zero, Vector3.zero);
            List<float> minXs = PrefabThumbnailSettings.EnableTightFraming ? new List<float>(128) : null;
            List<float> minYs = PrefabThumbnailSettings.EnableTightFraming ? new List<float>(128) : null;
            List<float> minZs = PrefabThumbnailSettings.EnableTightFraming ? new List<float>(128) : null;
            List<float> maxXs = PrefabThumbnailSettings.EnableTightFraming ? new List<float>(128) : null;
            List<float> maxYs = PrefabThumbnailSettings.EnableTightFraming ? new List<float>(128) : null;
            List<float> maxZs = PrefabThumbnailSettings.EnableTightFraming ? new List<float>(128) : null;

            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null)
                    continue;

                int count = ps.GetParticles(ParticleBuffer);
                for (int j = 0; j < count; j++)
                {
                    Vector3 position = ps.main.simulationSpace == ParticleSystemSimulationSpace.World
                        ? ParticleBuffer[j].position
                        : ps.transform.TransformPoint(ParticleBuffer[j].position);

                    Vector3 size3 = ParticleBuffer[j].GetCurrentSize3D(ps);
                    Vector3 particleSize = new Vector3(
                        Mathf.Max(Mathf.Abs(size3.x), MinAxisExtent),
                        Mathf.Max(Mathf.Abs(size3.y), MinAxisExtent),
                        Mathf.Max(Mathf.Abs(size3.z), MinAxisExtent));
                    Bounds particleBounds = new Bounds(position, particleSize);

                    if (!hasParticles)
                    {
                        fullBounds = particleBounds;
                        hasParticles = true;
                    }
                    else
                    {
                        fullBounds.Encapsulate(particleBounds);
                    }

                    if (minXs != null)
                    {
                        Vector3 extents = particleBounds.extents;
                        minXs.Add(position.x - extents.x);
                        minYs.Add(position.y - extents.y);
                        minZs.Add(position.z - extents.z);
                        maxXs.Add(position.x + extents.x);
                        maxYs.Add(position.y + extents.y);
                        maxZs.Add(position.z + extents.z);
                    }
                }
            }

            if (!hasParticles || fullBounds.size.sqrMagnitude <= 0.0001f)
                return new Bounds(Vector3.zero, Vector3.one * 2f);

            Bounds result = fullBounds;
            if (PrefabThumbnailSettings.EnableTightFraming
                && minXs != null
                && minXs.Count >= MinParticlesForTightFraming
                && TryBuildPercentileBounds(
                    minXs,
                    minYs,
                    minZs,
                    maxXs,
                    maxYs,
                    maxZs,
                    PrefabThumbnailSettings.ParticleFramingPercentile,
                    out Bounds tightBounds))
            {
                result = tightBounds;
            }

            Vector3 minSize = new Vector3(MinAxisExtent, MinAxisExtent, MinAxisExtent);
            result.size = Vector3.Max(result.size, minSize);
            return result;
        }

        private static bool TryBuildPercentileBounds(
            List<float> minXs,
            List<float> minYs,
            List<float> minZs,
            List<float> maxXs,
            List<float> maxYs,
            List<float> maxZs,
            float percentile,
            out Bounds bounds)
        {
            bounds = default;
            if (minXs == null
                || minYs == null
                || minZs == null
                || maxXs == null
                || maxYs == null
                || maxZs == null)
            {
                return false;
            }

            int count = minXs.Count;
            if (count == 0
                || minYs.Count != count
                || minZs.Count != count
                || maxXs.Count != count
                || maxYs.Count != count
                || maxZs.Count != count)
            {
                return false;
            }

            float trimFraction = Mathf.Clamp01((1f - Mathf.Clamp(percentile, 0.80f, 0.99f)) * 0.5f);
            int trimCount = Mathf.Clamp(Mathf.CeilToInt(count * trimFraction), 0, Mathf.Max(0, (count - 1) / 2));
            if (trimCount <= 0)
                return false;

            minXs.Sort();
            minYs.Sort();
            minZs.Sort();
            maxXs.Sort();
            maxYs.Sort();
            maxZs.Sort();

            int lowIndex = trimCount;
            int highIndex = count - trimCount - 1;
            if (lowIndex >= highIndex)
                return false;

            Vector3 min = new Vector3(minXs[lowIndex], minYs[lowIndex], minZs[lowIndex]);
            Vector3 max = new Vector3(maxXs[highIndex], maxYs[highIndex], maxZs[highIndex]);
            if (max.x < min.x || max.y < min.y || max.z < min.z)
                return false;

            bounds = new Bounds((min + max) * 0.5f, max - min);
            return true;
        }

        private static void EstimateVisibilityMetrics(Camera camera, Bounds bounds, out float coverage, out float inViewRatio, out float centerBias)
        {
            TryGetViewportMetrics(camera, bounds, out coverage, out inViewRatio);
            centerBias = EstimateCenterBias(camera, bounds);
        }

        private static bool TryGetViewportMetrics(Camera camera, Bounds bounds, out float coverage, out float inViewRatio)
        {
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            int inFrontCorners = 0;

            Vector3 extents = bounds.extents;
            Vector3 center = bounds.center;

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = center + Vector3.Scale(extents, new Vector3(sx, sy, sz));
                Vector3 viewport = camera.WorldToViewportPoint(corner);
                if (viewport.z <= 0f)
                    continue;

                inFrontCorners++;
                minX = Mathf.Min(minX, viewport.x);
                minY = Mathf.Min(minY, viewport.y);
                maxX = Mathf.Max(maxX, viewport.x);
                maxY = Mathf.Max(maxY, viewport.y);
            }

            if (inFrontCorners <= 0)
            {
                coverage = 0f;
                inViewRatio = 0f;
                return false;
            }

            float unclampedWidth = Mathf.Max(0f, maxX - minX);
            float unclampedHeight = Mathf.Max(0f, maxY - minY);
            float unclampedArea = unclampedWidth * unclampedHeight;

            float clampedMinX = Mathf.Clamp01(minX);
            float clampedMinY = Mathf.Clamp01(minY);
            float clampedMaxX = Mathf.Clamp01(maxX);
            float clampedMaxY = Mathf.Clamp01(maxY);
            float clampedWidth = Mathf.Max(0f, clampedMaxX - clampedMinX);
            float clampedHeight = Mathf.Max(0f, clampedMaxY - clampedMinY);
            float clampedArea = Mathf.Clamp01(clampedWidth * clampedHeight);

            coverage = clampedArea;

            float inFrontRatio = inFrontCorners / 8f;
            if (unclampedArea <= 0.000001f)
            {
                inViewRatio = inFrontRatio;
            }
            else
            {
                inViewRatio = Mathf.Clamp01((clampedArea / unclampedArea) * inFrontRatio);
            }

            return true;
        }

        private static float EstimateScreenCoverage(Camera camera, Bounds bounds)
        {
            return TryGetViewportMetrics(camera, bounds, out float coverage, out _) ? coverage : 0f;
        }

        private static float EstimateInViewRatio(Camera camera, Bounds bounds)
        {
            return TryGetViewportMetrics(camera, bounds, out _, out float inViewRatio) ? inViewRatio : 0f;
        }

        private static float EstimateCenterBias(Camera camera, Bounds bounds)
        {
            Vector3 viewport = camera.WorldToViewportPoint(bounds.center);
            if (viewport.z <= 0f)
                return 0f;

            float distance = Vector2.Distance(new Vector2(viewport.x, viewport.y), new Vector2(0.5f, 0.5f));
            return 1f - Mathf.Clamp01(distance / 0.70710677f);
        }

        private static readonly Quaternion MainLightRotation = Quaternion.Euler(35f, 45f, 0f);

        private static Quaternion GetCameraRotation()
        {
            return Quaternion.Euler(PrefabThumbnailSettings.CameraPitch, PrefabThumbnailSettings.CameraYaw, 0f);
        }

        private static CameraPose FrameCamera(Camera camera, Bounds bounds, bool needsMotion, bool applyTargetFill)
        {
            Quaternion cameraRotation = GetCameraRotation();
            Vector3 forward = cameraRotation * Vector3.forward;
            Vector3 right = cameraRotation * Vector3.right;
            Vector3 up = cameraRotation * Vector3.up;

            float distance;
            float maxDepth;
            Vector3 center;

            if (needsMotion)
            {
                center = Vector3.zero;
                float halfFov = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
                float radius = PrefabThumbnailSettings.MotionRadius;
                float padding = PrefabThumbnailSettings.MotionPadding;
                distance = Mathf.Max((radius * (1.5f + padding)) / Mathf.Tan(halfFov), 0.3f);
                maxDepth = radius * 3f;
            }
            else
            {
                center = bounds.center;
                float fitDistance = ComputeContainmentDistance(camera, bounds, right, up, forward, out maxDepth);
                distance = fitDistance;

                if (applyTargetFill)
                {
                    SetCameraPose(camera, center, forward, cameraRotation, fitDistance);
                    float coverageAtFit = EstimateScreenCoverage(camera, bounds);
                    float distanceScale = ComputeTargetFillDistanceScale(coverageAtFit, PrefabThumbnailSettings.ThumbnailFillTarget);
                    distance = fitDistance * distanceScale;

                    for (int i = 0; i < FillSafetyIterations && distance < fitDistance; i++)
                    {
                        SetCameraPose(camera, center, forward, cameraRotation, distance);
                        float inViewRatio = EstimateInViewRatio(camera, bounds);
                        if (inViewRatio >= MinInViewAfterFill)
                            break;

                        distance = Mathf.Lerp(distance, fitDistance, 0.5f);
                    }
                }
            }

            CameraPose pose = new CameraPose { Pivot = center, Distance = distance, Depth = maxDepth };
            ApplyPose(camera, pose);
            return pose;
        }

        private static void SetPose(RenderContext ctx, CameraPose pose)
        {
            ctx.Pose = pose;
            ApplyPose(ctx.Camera, pose);
        }

        private static void ApplyPose(Camera camera, CameraPose pose)
        {
            Quaternion cameraRotation = GetCameraRotation();
            SetCameraPose(camera, pose.Pivot, cameraRotation * Vector3.forward, cameraRotation, pose.Distance);
            camera.nearClipPlane = Mathf.Max(0.01f, pose.Distance - pose.Depth - 0.5f);
            camera.farClipPlane = pose.Distance + pose.Depth + 1f;
        }

        private static float ComputeContainmentDistance(Camera camera, Bounds bounds, Vector3 right, Vector3 up, Vector3 forward, out float maxDepth)
        {
            float padding = PrefabThumbnailSettings.BoundsPadding;
            Vector3 extents = bounds.extents * (1f + padding);
            float halfFov = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float tanHalf = Mathf.Tan(halfFov);
            float maxRight = 0f;
            float maxUp = 0f;
            maxDepth = 0f;

            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 corner = new Vector3(extents.x * sx, extents.y * sy, extents.z * sz);
                maxRight = Mathf.Max(maxRight, Mathf.Abs(Vector3.Dot(corner, right)));
                maxUp = Mathf.Max(maxUp, Mathf.Abs(Vector3.Dot(corner, up)));
                maxDepth = Mathf.Max(maxDepth, Mathf.Abs(Vector3.Dot(corner, forward)));
            }

            return Mathf.Max(maxRight / tanHalf, maxUp / tanHalf, 0.3f);
        }

        private static float ComputeTargetFillDistanceScale(float coverageAtFit, float targetFill)
        {
            if (coverageAtFit <= 0.0001f || targetFill <= 0.0001f)
                return 1f;

            float ratio = Mathf.Clamp(coverageAtFit / targetFill, 0.0001f, 1f);
            float distanceScale = Mathf.Sqrt(ratio);
            float dynamicMinScale = ComputeDynamicMinFillDistanceScale(coverageAtFit);
            return Mathf.Clamp(distanceScale, dynamicMinScale, 1f);
        }

        private static float ComputeDynamicMinFillDistanceScale(float coverageAtFit)
        {
            float t = Mathf.InverseLerp(TinyBurstCoverageLow, TinyBurstCoverageHigh, Mathf.Clamp01(coverageAtFit));
            return Mathf.Lerp(TinyBurstMinFillDistanceScale, BaseMinFillDistanceScale, t);
        }

        internal static float ComputeTargetFillDistanceScaleForTests(float coverageAtFit, float targetFill)
        {
            return ComputeTargetFillDistanceScale(coverageAtFit, targetFill);
        }

        internal static float GetMinFillDistanceScaleForTests(float coverageAtFit)
        {
            return ComputeDynamicMinFillDistanceScale(coverageAtFit);
        }

        internal static List<float> BuildEarlyBurstSampleTimelineForTests(float scanMax)
        {
            List<float> timeline = new List<float>();
            float endTime = Mathf.Min(Mathf.Max(scanMax, 0f), EarlyBurstScanSeconds);
            float elapsed = 0f;

            while (elapsed < endTime - 0.0001f)
            {
                elapsed = Mathf.Min(endTime, elapsed + EarlyBurstSampleStep);
                timeline.Add(elapsed);
            }

            return timeline;
        }

        private static void SetCameraPose(Camera camera, Vector3 center, Vector3 forward, Quaternion cameraRotation, float distance)
        {
            camera.transform.position = center - forward * distance;
            camera.transform.rotation = cameraRotation;
        }

        private static void ApplyMotionPose(
            GameObject instance,
            float time,
            Vector3 authoredRootPosition,
            Quaternion authoredRootRotation)
        {
            const float lookAheadTime = 0.001f;

            Vector3 offset = CirclePosition(time);
            Vector3 nextOffset = CirclePosition(time + lookAheadTime);
            Vector3 direction = nextOffset - offset;

            instance.transform.position = authoredRootPosition + offset;
            if (direction.sqrMagnitude > 0.000001f)
            {
                instance.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up) * authoredRootRotation;
            }
            else
            {
                instance.transform.rotation = authoredRootRotation;
            }
        }

        private static Vector3 CirclePosition(float time)
        {
            float radius = PrefabThumbnailSettings.MotionRadius;
            float speed = PrefabThumbnailSettings.MotionSpeed;
            float angle = time * (speed / Mathf.Max(radius, 0.0001f));
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        private static void ForceActivateHierarchy(GameObject root)
        {
            if (root == null)
                return;

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform t = transforms[i];
                t.gameObject.SetActive(true);
                t.gameObject.layer = 0;
            }
        }


    }
}
