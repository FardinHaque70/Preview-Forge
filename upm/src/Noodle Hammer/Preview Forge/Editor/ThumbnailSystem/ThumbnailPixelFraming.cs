using UnityEngine;
// Measures what a rendered thumbnail probe actually shows and turns that into a tighter camera pose. Shared by the
// renderers whose content bounds rarely match their visible pixels (particles and VFX Graph).

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class ThumbnailPixelFraming
    {
        internal const int ProbeSize = 64;
        internal const float EdgeBackOffScale = 1.15f;
        internal const int MaxEdgeBackOffSteps = 4;

        private const byte VisibleChannelTolerance = 8;
        private const byte BlownOutChannel = 235;
        private const float BlownOutWeight = 0.3f;
        private const float MinRefinedDistanceScale = 0.15f;
        private const float MaxRefinedDistanceScale = 1.25f;

        #region Pixels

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

        internal static bool TouchesEdge(Rect visibleRect)
        {
            const float edge = 1f / ProbeSize;
            return visibleRect.xMin < edge || visibleRect.yMin < edge || visibleRect.xMax > 1f - edge || visibleRect.yMax > 1f - edge;
        }

        internal static bool IsVisibleDifference(Color32 a, Color32 b)
        {
            return ChannelDifference(a, b) > VisibleChannelTolerance;
        }

        private static int ChannelDifference(Color32 a, Color32 b)
        {
            return Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));
        }

        #endregion

        #region Camera

        // Re-aims a square perspective camera at the lit area a probe found and sets the distance so that area meets
        // the thumbnail fill target. The result is approximate under perspective; callers re-probe to check edges.
        internal static void RefinePose(Rect visibleRect, Vector3 pivot, float distance, Quaternion rotation, float fieldOfView, out Vector3 refinedPivot, out float refinedDistance)
        {
            float halfSize = distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 offset = visibleRect.center * 2f - Vector2.one;
            refinedPivot = pivot + rotation * Vector3.right * (offset.x * halfSize) + rotation * Vector3.up * (offset.y * halfSize);

            float extent = Mathf.Clamp01(Mathf.Max(visibleRect.width, visibleRect.height) * (1f + PrefabThumbnailSettings.BoundsPadding));
            float scale = Mathf.Clamp(extent / PrefabThumbnailSettings.ThumbnailFillTarget, MinRefinedDistanceScale, MaxRefinedDistanceScale);
            refinedDistance = distance * scale;
        }

        #endregion
    }
}
