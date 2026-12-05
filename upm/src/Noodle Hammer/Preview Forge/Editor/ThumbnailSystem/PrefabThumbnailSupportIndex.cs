using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
// Persists prefab thumbnail support classification (guid -> asset kind) keyed by dependency hash, so cached
// thumbnails can be drawn after a domain reload or editor restart without loading every prefab again.

namespace NoodleHammer.PreviewForge.Editor
{
    internal static class PrefabThumbnailSupportIndex
    {
        private const string IndexFileName = "support-index.txt";
        // Bumped whenever detection starts supporting prefabs that older indexes recorded as unsupported, so those
        // entries are discarded: v2 added VFX Graph prefabs, v3 effect-only prefabs with particles on child objects.
        private const string FormatHeader = "preview-forge-support-index-v3";

        private struct Entry
        {
            public PrefabThumbnailAssetKind Kind;
            public string DependencyToken;
        }

        private static readonly Dictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase);
        private static bool s_loaded;
        private static bool s_dirty;
        private static string s_directoryOverrideForTests;

        #region Lookup

        public static bool TryGetKind(string guid, string dependencyToken, out PrefabThumbnailAssetKind kind)
        {
            kind = PrefabThumbnailAssetKind.Unsupported;
            if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(dependencyToken))
                return false;

            EnsureLoaded();
            if (!Entries.TryGetValue(guid, out Entry entry)
                || !string.Equals(entry.DependencyToken, dependencyToken, StringComparison.Ordinal))
            {
                return false;
            }

            kind = entry.Kind;
            return true;
        }

        public static void Set(string guid, PrefabThumbnailAssetKind kind, string dependencyToken)
        {
            if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(dependencyToken))
                return;

            EnsureLoaded();
            if (Entries.TryGetValue(guid, out Entry existing)
                && existing.Kind == kind
                && string.Equals(existing.DependencyToken, dependencyToken, StringComparison.Ordinal))
            {
                return;
            }

            Entries[guid] = new Entry { Kind = kind, DependencyToken = dependencyToken };
            s_dirty = true;
        }

        #endregion

        #region Persistence

        // Called before assembly reloads, on editor quit, and on play mode transitions; never per frame.
        public static void SaveIfDirty()
        {
            if (!s_loaded || !s_dirty)
                return;

            s_dirty = false;
            try
            {
                string path = GetIndexPath();
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                StringBuilder builder = new StringBuilder(Entries.Count * 64);
                builder.Append(FormatHeader).Append('\n');
                foreach (KeyValuePair<string, Entry> pair in Entries)
                {
                    // Drop entries for assets that no longer exist.
                    if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(pair.Key)))
                        continue;

                    builder.Append(pair.Key).Append('\t')
                        .Append((int)pair.Value.Kind).Append('\t')
                        .Append(pair.Value.DependencyToken).Append('\n');
                }

                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, builder.ToString());
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tempPath, path);
            }
            catch (Exception)
            {
                // The index is an optimization; losing it only costs a slower first draw.
            }
        }

        public static void Clear()
        {
            Entries.Clear();
            s_loaded = true;
            s_dirty = false;
            try
            {
                string path = GetIndexPath();
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception)
            {
            }
        }

        private static void EnsureLoaded()
        {
            if (s_loaded)
                return;

            s_loaded = true;
            Entries.Clear();
            try
            {
                string path = GetIndexPath();
                if (!File.Exists(path))
                    return;

                string[] lines = File.ReadAllLines(path);
                if (lines.Length == 0 || !string.Equals(lines[0], FormatHeader, StringComparison.Ordinal))
                    return;

                for (int i = 1; i < lines.Length; i++)
                {
                    string[] parts = lines[i].Split('\t');
                    if (parts.Length != 3 || !int.TryParse(parts[1], out int kindValue))
                        continue;

                    if (!Enum.IsDefined(typeof(PrefabThumbnailAssetKind), kindValue))
                        continue;

                    Entries[parts[0]] = new Entry { Kind = (PrefabThumbnailAssetKind)kindValue, DependencyToken = parts[2] };
                }
            }
            catch (Exception)
            {
                Entries.Clear();
            }
        }

        private static string GetIndexPath()
        {
            string directory = !string.IsNullOrEmpty(s_directoryOverrideForTests)
                ? s_directoryOverrideForTests
                : PrefabThumbnailPersistentCache.GetCacheDirectoryPath();
            return Path.Combine(directory, IndexFileName);
        }

        #endregion

        #region Test Hooks

        internal static void SetDirectoryOverrideForTests(string directory)
        {
            s_directoryOverrideForTests = directory;
            ResetForTests();
        }

        internal static void ResetForTests()
        {
            Entries.Clear();
            s_loaded = false;
            s_dirty = false;
        }

        #endregion
    }
}
