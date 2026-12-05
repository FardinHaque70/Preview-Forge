using UnityEditor;
// Listens for asset changes: invalidates thumbnail cache entries and cached settings assets.

namespace NoodleHammer.PreviewForge.Editor
{
    internal sealed class PrefabThumbnailPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets,
            string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            // Settings caches first, so handlers below read the re-imported settings asset.
            NotifySettingsPaths(importedAssets);
            NotifySettingsPaths(deletedAssets);
            NotifySettingsPaths(movedAssets);
            NotifySettingsPaths(movedFromAssetPaths);

            bool changed = false;
            changed |= Invalidate(importedAssets, deletePersistentFiles: false);
            changed |= Invalidate(movedAssets, deletePersistentFiles: false);
            changed |= Invalidate(movedFromAssetPaths, deletePersistentFiles: false);
            changed |= Invalidate(deletedAssets, deletePersistentFiles: true);

            // Settings edited outside the settings UI (version control, manual edits) must refresh cached tokens.
            if (ContainsSettingsAsset(importedAssets))
                PrefabThumbnailSettings.NotifyChanged();

            if (ContainsThumbnailAssetPath(deletedAssets))
            {
                PrefabThumbnailPersistentCache.PruneMissingAssets();
                changed = true;
            }

            if (changed)
                EditorApplication.RepaintProjectWindow();
        }

        private static void NotifySettingsPaths(string[] paths)
        {
            if (paths == null)
                return;

            for (int i = 0; i < paths.Length; i++)
                ProjectSettingsAssetUtility.NotifyAssetPathChanged(paths[i]);
        }

        private static bool Invalidate(string[] paths, bool deletePersistentFiles)
        {
            bool changed = false;
            if (paths == null)
                return false;

            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                if (string.IsNullOrEmpty(path))
                    continue;

                if (!PrefabThumbnailDetection.IsThumbnailAssetPath(path))
                    continue;

                PrefabThumbnailService.InvalidateSupportCacheForPath(path);
                PrefabThumbnailService.InvalidatePath(path, repaintProjectWindow: false, deletePersistentFiles);
                changed = true;
            }

            return changed;
        }

        private static bool ContainsSettingsAsset(string[] paths)
        {
            if (paths == null)
                return false;

            string settingsPath = PrefabThumbnailSettingsStorage.AssetPath;
            for (int i = 0; i < paths.Length; i++)
            {
                if (string.Equals(paths[i], settingsPath, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool ContainsThumbnailAssetPath(string[] paths)
        {
            if (paths == null)
                return false;

            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                if (PrefabThumbnailDetection.IsThumbnailAssetPath(path))
                    return true;
            }

            return false;
        }
    }
}
