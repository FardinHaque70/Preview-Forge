using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
// Stores shared prefab-thumbnail configuration and renders the project settings UI.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class PrefabThumbnailSettings
    {
        public const int D_GridRenderSize = 128;
        public const int D_ListRenderSize = 32;
        public const bool D_ShowGridViewBadges = true;
        public static readonly Color D_BackgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);

        public const float D_CameraFov = 30f;
        public const float D_CameraYaw = 35f;
        public const float D_CameraPitch = 25f;
        public const float D_BoundsPadding = 0.15f;

        public const float D_ScanMaxSeconds = 3f;
        public const float D_ParticleRenderTimeoutSeconds = 3f;
        public const float D_MotionPadding = 0.2f;
        public const float D_MotionRadius = 3f;
        public const float D_MotionSpeed = 60f;
        public const float D_ThumbnailFillTarget = 1f;
        public const bool D_EnableTightFraming = true;
        public const float D_ParticleFramingPercentile = 0.92f;

        public const int D_MaxRendersPerUpdate = 1;
        public const float D_RenderBudgetMs = 12f;
        public const int D_MemoryCacheMaxEntries = 200;

        private const string SettingsTokenVersion = "prefab-thumb-v5";

        public static event Action SettingsChanged;

        private static PrefabThumbnailSettingsStorage Storage => PrefabThumbnailSettingsStorage.instance;

        public static bool Enabled => Storage.enabled;
        public static bool DrawInProjectGrid => Storage.drawInProjectGrid;
        public static bool DrawInProjectList => Storage.drawInProjectList;
        public static bool ShowGridViewBadges => Storage.showGridViewBadges;
        public static int GridRenderSize => Mathf.Clamp(Storage.gridRenderSize, 32, 128);
        public static int ListRenderSize => Mathf.Clamp(Storage.listRenderSize, 16, 64);
        public static Color BackgroundColor => Storage.backgroundColor;
        public static float BoundsPadding => Mathf.Clamp(Storage.boundsPadding, 0f, 1f);
        public static float CameraFov => Mathf.Clamp(Storage.cameraFov, 10f, 90f);
        public static float CameraYaw => Mathf.Clamp(Storage.cameraYaw, -180f, 180f);
        public static float CameraPitch => Mathf.Clamp(Storage.cameraPitch, -89f, 89f);
        public static float ScanMaxSeconds => Mathf.Clamp(Storage.scanMaxSeconds, 0.5f, 10f);
        public static float ParticleRenderTimeoutSeconds => Mathf.Clamp(Storage.particleRenderTimeoutSeconds, 0.5f, 10f);
        public static float MotionPadding => Mathf.Clamp(Storage.motionPadding, 0f, 3f);
        public static float MotionRadius => Mathf.Clamp(Storage.motionRadius, 0.1f, 50f);
        public static float MotionSpeed => Mathf.Clamp(Storage.motionSpeed, 0.1f, 200f);
        public static float ThumbnailFillTarget => Mathf.Clamp(Storage.thumbnailFillTarget, 0.45f, 1f);
        public static bool EnableTightFraming => Storage.enableTightFraming;
        public static float ParticleFramingPercentile => Mathf.Clamp(Storage.particleFramingPercentile, 0.80f, 0.99f);
        public static int MaxRendersPerUpdate => Mathf.Max(1, Storage.maxRendersPerUpdate);
        public static float RenderBudgetMs => Mathf.Clamp(Storage.renderBudgetMs, 1f, 100f);
        public static int MemoryCacheMaxEntries => Mathf.Max(10, Storage.memoryCacheMaxEntries);
	        public static bool EnablePersistentCache => true;

        public static int GetRenderSize(PrefabThumbnailSurface surface)
        {
            return surface == PrefabThumbnailSurface.ProjectWindowList ? ListRenderSize : GridRenderSize;
        }

        private static string s_cachedPersistentSettingsToken;

        // Cached because it is part of every disk cache lookup; cleared whenever settings change.
        public static string GetPersistentSettingsToken()
        {
            return s_cachedPersistentSettingsToken ??= BuildPersistentSettingsToken(Storage);
        }

        internal static string BuildPersistentSettingsToken(PrefabThumbnailSettingsStorage storage)
        {
            if (storage == null)
            {
                return BuildPersistentSettingsToken(
                    gridRenderSize: D_GridRenderSize,
                    listRenderSize: D_ListRenderSize,
                    backgroundColor: D_BackgroundColor,
                    boundsPadding: D_BoundsPadding,
                    cameraFov: D_CameraFov,
                    cameraYaw: D_CameraYaw,
                    cameraPitch: D_CameraPitch,
                    scanMaxSeconds: D_ScanMaxSeconds,
                    motionPadding: D_MotionPadding,
                    motionRadius: D_MotionRadius,
                    motionSpeed: D_MotionSpeed,
                    enableTightFraming: D_EnableTightFraming,
                    particleFramingPercentile: D_ParticleFramingPercentile,
                    thumbnailFillTarget: D_ThumbnailFillTarget);
            }

            return BuildPersistentSettingsToken(
                storage.gridRenderSize,
                storage.listRenderSize,
                storage.backgroundColor,
                storage.boundsPadding,
                storage.cameraFov,
                storage.cameraYaw,
                storage.cameraPitch,
                storage.scanMaxSeconds,
                storage.motionPadding,
                storage.motionRadius,
                storage.motionSpeed,
                storage.enableTightFraming,
                storage.particleFramingPercentile,
                storage.thumbnailFillTarget);
        }

        // Only settings that change the rendered pixels belong here. Visibility toggles, scheduling budgets,
        // memory limits, and the render timeout must not invalidate the disk cache.
        internal static string BuildPersistentSettingsToken(
            int gridRenderSize,
            int listRenderSize,
            Color backgroundColor,
            float boundsPadding,
            float cameraFov,
            float cameraYaw,
            float cameraPitch,
            float scanMaxSeconds,
            float motionPadding,
            float motionRadius,
            float motionSpeed,
            bool enableTightFraming,
            float particleFramingPercentile,
            float thumbnailFillTarget)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            string payload = string.Join(
                "|",
                Mathf.Clamp(gridRenderSize, 32, 128).ToString(c),
                Mathf.Clamp(listRenderSize, 16, 64).ToString(c),
                backgroundColor.r.ToString("F4", c),
                backgroundColor.g.ToString("F4", c),
                backgroundColor.b.ToString("F4", c),
                backgroundColor.a.ToString("F4", c),
                Mathf.Clamp(boundsPadding, 0f, 1f).ToString("F4", c),
                Mathf.Clamp(cameraFov, 10f, 90f).ToString("F4", c),
                Mathf.Clamp(cameraYaw, -180f, 180f).ToString("F4", c),
                Mathf.Clamp(cameraPitch, -89f, 89f).ToString("F4", c),
                Mathf.Clamp(scanMaxSeconds, 0.5f, 10f).ToString("F4", c),
                Mathf.Clamp(motionPadding, 0f, 3f).ToString("F4", c),
                Mathf.Clamp(motionRadius, 0.1f, 50f).ToString("F4", c),
                Mathf.Clamp(motionSpeed, 0.1f, 200f).ToString("F4", c),
                enableTightFraming ? "1" : "0",
                Mathf.Clamp(particleFramingPercentile, 0.80f, 0.99f).ToString("F4", c),
                Mathf.Clamp(thumbnailFillTarget, 0.45f, 1f).ToString("F4", c),
                SettingsTokenVersion);
            return Hash128.Compute(payload).ToString();
        }

        public static void NotifyChanged()
        {
            s_cachedPersistentSettingsToken = null;
            SettingsChanged?.Invoke();
            EditorApplication.RepaintProjectWindow();
        }

        internal static void ShutdownForPlayModeTransition()
        {
            SettingsChanged = null;
            s_cachedPersistentSettingsToken = null;
        }
    }

    internal static class PrefabThumbnailSettingsProvider
    {
        internal const string SettingsPath = PreviewForgeSettingsGUI.RootSettingsPath + "/Prefab Thumbnails";
        private const string SessionKeyPrefix = "NoodleHammer.PreviewForge.ThumbnailSettings.";
        private const string RegenerateNote = "Changing settings here re-renders cached thumbnails the next time they are shown.";

        #region Tab Navigation
        private enum SettingsTab
        {
            Display = 0,
            Framing = 1,
            PerformanceAndCache = 2,
        }

        private static readonly string[] MainTabTitles =
        {
            "Display",
            "Framing",
            "Performance & Cache",
        };
        #endregion

        private static Vector2 SettingsScroll;

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new SettingsProvider(SettingsPath, SettingsScope.Project)
            {
                label = "Prefab Thumbnails",
                guiHandler = _ => DrawGui(),
                keywords = new System.Collections.Generic.HashSet<string>
                {
                    "prefab",
                    "particle",
                    "vfx",
                    "ui",
                    "thumbnail",
                    "project window",
                    "cache",
                    "badge",
                },
            };
        }

        #region Main GUI
        private static void DrawGui()
        {
            PrefabThumbnailSettingsStorage storage = PrefabThumbnailSettingsStorage.instance;
            SerializedObject serializedObject = ProjectSettingsUndoUtility.CreateSerializedObject(storage, () => SaveAndNotify(storage));

            SettingsScroll = EditorGUILayout.BeginScrollView(SettingsScroll, false, false);
            using (PreviewForgeSettingsGUI.Page())
            {
                SerializedProperty enabledProperty = serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.enabled));
                PreviewForgeSettingsGUI.MasterToggle(enabledProperty, "Enable Project Window Thumbnails", "Turn Preview Forge thumbnails for particle, VFX and UI prefabs on or off for this project.");

                using (new EditorGUI.DisabledScope(!enabledProperty.boolValue))
                {
                    SettingsTab selectedTab = (SettingsTab) PreviewForgeSettingsGUI.Tabs(SessionKeyPrefix + "Tab", MainTabTitles);
                    switch (selectedTab)
                    {
                        case SettingsTab.Framing:
                            DrawFramingTab(serializedObject);
                            break;
                        case SettingsTab.PerformanceAndCache:
                            DrawPerformanceAndCacheTab(serializedObject);
                            break;
                        default:
                            DrawDisplayTab(serializedObject);
                            break;
                    }
                }

                if (PreviewForgeSettingsGUI.ResetFooter("Reset all Prefab Thumbnail settings to their default values."))
                    ConfirmAndReset(storage);
            }

            EditorGUILayout.EndScrollView();
            ProjectSettingsUndoUtility.ApplyModifiedProperties(serializedObject);
        }
        #endregion

        #region Tab Content
        private static void DrawDisplayTab(SerializedObject serializedObject)
        {
            PreviewForgeSettingsGUI.Card("Show Thumbnails In", () =>
            {
                PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.drawInProjectGrid)), "Grid View", "Draw custom thumbnails when the Project window shows icons.");
                PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.drawInProjectList)), "List View", "Draw custom thumbnails when the Project window shows a one-column list.");
                PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.showGridViewBadges)), "Type Badges", "Draw a small badge showing the asset type on grid view thumbnails.");
            });

            PreviewForgeSettingsGUI.Card("Appearance", () =>
            {
                PreviewForgeSettingsGUI.ColorField(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.backgroundColor)), "Background Color", "Color behind the rendered prefab.");
                PreviewForgeSettingsGUI.IntSlider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.gridRenderSize)), "Grid Resolution (px)", "Pixel size thumbnails are rendered at for grid view. Higher values look sharper at large icon sizes.", 32, 128);
                PreviewForgeSettingsGUI.IntSlider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.listRenderSize)), "List Resolution (px)", "Pixel size thumbnails are rendered at for list view.", 16, 64);
            }, RegenerateNote);
        }

        private static void DrawFramingTab(SerializedObject serializedObject)
        {
            PreviewForgeSettingsGUI.Description(RegenerateNote);

            PreviewForgeSettingsGUI.Card("All Thumbnails", () =>
            {
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.boundsPadding)), "Bounds Padding", "Empty space left around the prefab's bounds, as a fraction of its size.", 0f, 1f);
            });

            PreviewForgeSettingsGUI.Card("Particle & VFX Camera", () =>
            {
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.cameraFov)), "Field of View", "Camera field of view in degrees. Lower values flatten perspective.", 10f, 90f);
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.cameraYaw)), "Yaw", "Horizontal camera angle around the effect, in degrees.", -180f, 180f);
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.cameraPitch)), "Pitch", "Vertical camera angle, in degrees. Positive values look down on the effect.", -89f, 89f);
            });

            PreviewForgeSettingsGUI.Card("Particle & VFX Fit", () =>
            {
                SerializedProperty tightFramingProperty = serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.enableTightFraming));
                PreviewForgeSettingsGUI.Toggle(tightFramingProperty, "Tight Framing", "Frame the bulk of the particles instead of the full bounds, so stray particles don't shrink the effect.");
                using (new EditorGUI.DisabledScope(!tightFramingProperty.boolValue))
                using (new EditorGUI.IndentLevelScope())
                    PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.particleFramingPercentile)), "Particles in Frame", "Share of particles that must fit in the frame. Lower values ignore more outliers.", 0.80f, 0.99f);
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.thumbnailFillTarget)), "Fill Target", "How much of the thumbnail the effect should fill. 1 fills it edge to edge.", 0.45f, 1f);
            });

            PreviewForgeSettingsGUI.Card("Particle Simulation", () =>
            {
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.scanMaxSeconds)), "Scan Duration (s)", "How far into the effect to search for its most representative frame.", 0.5f, 10f);
                PreviewForgeSettingsGUI.AdvancedFoldout(SessionKeyPrefix + "MotionAdvanced", () =>
                {
                    PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.motionPadding)), "Motion Padding", "Extra framing margin for effects that need simulated movement, such as trails.", 0f, 3f);
                    PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.motionRadius)), "Motion Radius", "Radius of the path the effect is moved along to show world-space trails.", 0.1f, 50f);
                    PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.motionSpeed)), "Motion Speed", "Speed of the simulated movement path.", 0.1f, 200f);
                });
            });
        }

        private static void DrawPerformanceAndCacheTab(SerializedObject serializedObject)
        {
            PreviewForgeSettingsGUI.Card("Render Budget", () =>
            {
                PreviewForgeSettingsGUI.IntSlider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.maxRendersPerUpdate)), "Max Renders per Update", "Most thumbnails rendered in a single editor update.", 1, 64);
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.renderBudgetMs)), "Time Budget (ms)", "Most editor time spent rendering thumbnails per update. Lower values keep the editor more responsive.", 1f, 100f);
                PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.particleRenderTimeoutSeconds)), "Effect Timeout (s)", "Give up on a particle or VFX thumbnail that takes longer than this to render.", 0.5f, 10f);
            });

            PreviewForgeSettingsGUI.Card("Cache", () =>
            {
                PrefabThumbnailService.CacheStats stats = PrefabThumbnailService.GetCacheStats();
                PreviewForgeSettingsGUI.StatRow("In memory", $"{FormatCount(stats.TotalEntries)} · {EditorUtility.FormatBytes(stats.MemoryCacheBytes)}", "Queued", stats.QueueDepth.ToString(CultureInfo.InvariantCulture));
                PreviewForgeSettingsGUI.StatRow("On disk", $"{FormatCount(stats.PersistentEntryCount)} · {EditorUtility.FormatBytes(stats.DiskCacheBytes)}", "Failed", stats.FailedCount.ToString(CultureInfo.InvariantCulture));
                EditorGUILayout.Space(4f);

                PreviewForgeSettingsGUI.IntSlider(serializedObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.memoryCacheMaxEntries)), "Memory Cache Size", "Most thumbnails kept in memory. Older ones are reloaded from disk when needed.", 10, 1000);
                EditorGUILayout.Space(4f);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (PreviewForgeSettingsGUI.Button("Clear Memory", "Drop thumbnails held in memory. They reload from the disk cache."))
                        PrefabThumbnailService.ClearMemoryCache();

                    if (PreviewForgeSettingsGUI.Button("Clear Disk Cache…", "Delete every cached thumbnail file. Thumbnails re-render when shown.", "TreeEditor.Trash"))
                        ConfirmAndClearDiskCache(stats);

                    GUILayout.FlexibleSpace();
                }
            }, "The disk cache is always on, so thumbnails survive editor restarts and are available in Play mode.");

            PreviewForgeSettingsGUI.Card("Generate", () =>
            {
                if (PreviewForgeSettingsGUI.Button("Generate All Thumbnails", "Render thumbnails for every supported prefab in the project now.", "d_PlayButton", primary: true, minWidth: 200f))
                    EditorApplication.delayCall += PrefabThumbnailService.GenerateAllThumbnailsInProjectFromSettings;
            }, "Thumbnails normally render the first time they appear in the Project window. Generate them all up front to make browsing instant. Large projects can take a while.");
        }
        #endregion

        #region Actions
        private static string FormatCount(int count)
        {
            return count == 1 ? "1 thumbnail" : $"{count.ToString(CultureInfo.InvariantCulture)} thumbnails";
        }

        private static void ConfirmAndClearDiskCache(PrefabThumbnailService.CacheStats stats)
        {
            if (!EditorUtility.DisplayDialog(
                    "Clear Thumbnail Disk Cache",
                    $"Delete {FormatCount(stats.PersistentEntryCount)} ({EditorUtility.FormatBytes(stats.DiskCacheBytes)}) from the disk cache?\n\nThumbnails re-render the next time they are shown. This can't be undone.",
                    "Delete",
                    "Cancel"))
                return;

            PrefabThumbnailService.ClearPersistentCache();
            GUIUtility.ExitGUI();
        }

        internal static void ConfirmAndReset(PrefabThumbnailSettingsStorage storage)
        {
            if (!EditorUtility.DisplayDialog(
                    "Reset Prefab Thumbnail Settings",
                    "Reset all Prefab Thumbnail settings to their default values? You can undo this.",
                    "Reset",
                    "Cancel"))
                return;

            ProjectSettingsUndoUtility.ResetToDefaultsWithUndo(
                storage,
                "Reset Prefab Thumbnail Settings",
                storage.ResetToDefaults,
                () => SaveAndNotify(storage));
            GUI.FocusControl(null);
            GUIUtility.ExitGUI();
        }

        internal static void SaveAndNotify(PrefabThumbnailSettingsStorage storage)
        {
            storage.SaveStorage();
            PrefabThumbnailSettings.NotifyChanged();
        }
        #endregion
    }
}
