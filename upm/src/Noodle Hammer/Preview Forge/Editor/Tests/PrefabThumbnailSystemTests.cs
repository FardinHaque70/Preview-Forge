using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NoodleHammer.PreviewForge.Editor.Tests
{
    public sealed class PrefabThumbnailSystemTests
    {
        [Test]
        public void RendererRegistry_ParticlePrefab_ResolvesParticleRenderer()
        {
            GameObject root = new GameObject("ParticleRoot");
            try
            {
                root.AddComponent<ParticleSystem>();

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "particle-guid",
                    assetPath: "Assets/Particle.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.TypeOf<ParticlePrefabThumbnailRenderer>());
                Assert.That(supportInfo.Supported, Is.True);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.ParticlePrefab));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_EffectOnlyChildParticlePrefab_ResolvesParticleRenderer()
        {
            GameObject root = new GameObject("EffectRoot");
            try
            {
                GameObject flash = new GameObject("Flash");
                flash.transform.SetParent(root.transform, false);
                flash.AddComponent<ParticleSystem>();
                GameObject trail = new GameObject("Trail");
                trail.transform.SetParent(root.transform, false);
                trail.AddComponent<TrailRenderer>();

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "particle-guid",
                    assetPath: "Assets/Particle.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.TypeOf<ParticlePrefabThumbnailRenderer>());
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.ParticlePrefab));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ParticleDetection_ChildParticlesWithMeshOrUi_AreNotParticlePrefabs()
        {
            GameObject torch = new GameObject("Torch");
            GameObject panel = new GameObject("Panel");
            try
            {
                torch.AddComponent<MeshFilter>();
                torch.AddComponent<MeshRenderer>();
                GameObject fire = new GameObject("Fire");
                fire.transform.SetParent(torch.transform, false);
                fire.AddComponent<ParticleSystem>();

                panel.AddComponent<CanvasRenderer>();
                GameObject sparkle = new GameObject("Sparkle");
                sparkle.transform.SetParent(panel.transform, false);
                sparkle.AddComponent<ParticleSystem>();

                Assert.That(PrefabThumbnailDetection.IsParticlePrefab(torch), Is.False, "A mesh with a child effect stays a model.");
                Assert.That(PrefabThumbnailDetection.IsParticlePrefab(panel), Is.False, "UI with a child effect stays UI.");
            }
            finally
            {
                Object.DestroyImmediate(torch);
                Object.DestroyImmediate(panel);
            }
        }

        [Test]
        public void RendererRegistry_CanvasUiPrefab_ResolvesUiRenderer()
        {
            GameObject root = new GameObject("CanvasRoot", typeof(RectTransform), typeof(Canvas));
            try
            {
                CreateImageChild(root.transform, "Image", new Vector2(120f, 60f), new Vector2(10f, 0f));

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "ui-canvas-guid",
                    assetPath: "Assets/CanvasUi.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.TypeOf<UiPrefabThumbnailRenderer>());
                Assert.That(supportInfo.Supported, Is.True);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.UiPrefab));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_LooseRectTransformUiPrefab_ResolvesUiRenderer()
        {
            GameObject root = new GameObject("LooseUi", typeof(RectTransform));
            try
            {
                RectTransform rectTransform = root.GetComponent<RectTransform>();
                rectTransform.sizeDelta = new Vector2(220f, 80f);
                root.AddComponent<Image>();

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "ui-loose-guid",
                    assetPath: "Assets/LooseImage.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.TypeOf<UiPrefabThumbnailRenderer>());
                Assert.That(supportInfo.Supported, Is.True);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.UiPrefab));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_LooseTmpTextPrefab_ResolvesUiRenderer()
        {
            GameObject root = new GameObject("LooseTmp", typeof(RectTransform));
            try
            {
                RectTransform rectTransform = root.GetComponent<RectTransform>();
                rectTransform.sizeDelta = new Vector2(260f, 70f);
                TextMeshProUGUI text = root.AddComponent<TextMeshProUGUI>();
                text.text = "Preview Forge";

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "ui-tmp-guid",
                    assetPath: "Assets/LooseTmp.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.TypeOf<UiPrefabThumbnailRenderer>());
                Assert.That(supportInfo.Supported, Is.True);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.UiPrefab));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_InactiveUiGraphicOnly_IsUnsupported()
        {
            GameObject root = new GameObject("InactiveUiRoot", typeof(RectTransform));
            try
            {
                GameObject child = CreateImageChild(root.transform, "InactiveImage", new Vector2(120f, 60f), Vector2.zero);
                child.SetActive(false);

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "inactive-ui-guid",
                    assetPath: "Assets/InactiveUi.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.Null);
                Assert.That(supportInfo.Supported, Is.False);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.Unsupported));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_DisabledUiGraphicOnly_IsUnsupported()
        {
            GameObject root = new GameObject("DisabledUiRoot", typeof(RectTransform));
            try
            {
                Image image = root.AddComponent<Image>();
                image.enabled = false;

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "disabled-ui-guid",
                    assetPath: "Assets/DisabledUi.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.Null);
                Assert.That(supportInfo.Supported, Is.False);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.Unsupported));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_MixedMeshAndUiPrefab_IsUnsupported()
        {
            GameObject root = new GameObject("MixedUiMesh", typeof(RectTransform));
            try
            {
                root.AddComponent<Image>();
                GameObject meshChild = GameObject.CreatePrimitive(PrimitiveType.Cube);
                meshChild.transform.SetParent(root.transform, false);

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "mixed-guid",
                    assetPath: "Assets/Mixed.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.Null);
                Assert.That(supportInfo.Supported, Is.False);
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.Unsupported));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_SpritePrefab_IsUnsupported()
        {
            GameObject root = new GameObject("SpriteRoot");
            try
            {
                root.AddComponent<SpriteRenderer>();

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "sprite-guid",
                    assetPath: "Assets/Sprite.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.Null);
                Assert.That(supportInfo.Supported, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MissingScriptProbe_UnresolvedScriptGuid_IsDetected()
        {
            const string prefabText =
                "--- !u!114 &1\n" +
                "MonoBehaviour:\n" +
                "  m_Script: {fileID: 11500000, guid: 0123456789abcdef0123456789abcdef, type: 3}\n";

            bool hasMissingScripts = PrefabThumbnailPrefabHealthProbe.HasMissingScriptsInPrefabTextForTests(
                prefabText,
                guid => guid == "0123456789abcdef0123456789abcdef" ? string.Empty : "Assets/Resolved.cs");

            Assert.That(hasMissingScripts, Is.True);
        }

        [Test]
        public void MissingScriptProbe_ResolvedScriptGuid_IsAccepted()
        {
            const string prefabText =
                "--- !u!114 &1\n" +
                "MonoBehaviour:\n" +
                "  m_Script: {fileID: 11500000, guid: fedcba9876543210fedcba9876543210, type: 3}\n";

            bool hasMissingScripts = PrefabThumbnailPrefabHealthProbe.HasMissingScriptsInPrefabTextForTests(
                prefabText,
                guid => guid == "fedcba9876543210fedcba9876543210" ? "Assets/Resolved.cs" : string.Empty);

            Assert.That(hasMissingScripts, Is.False);
        }

        [Test]
        public void MissingScriptProbe_UnsetScriptGuid_IsIgnored()
        {
            const string prefabText =
                "--- !u!114 &1\n" +
                "MonoBehaviour:\n" +
                "  m_Script: {fileID: 0, guid: 00000000000000000000000000000000, type: 0}\n";

            bool hasMissingScripts = PrefabThumbnailPrefabHealthProbe.HasMissingScriptsInPrefabTextForTests(
                prefabText,
                _ => string.Empty);

            Assert.That(hasMissingScripts, Is.False);
        }

        [Test]
        public void MissingScriptProbe_UnreadablePrefabPath_FailsOpen()
        {
            bool hasMissingScripts = PrefabThumbnailPrefabHealthProbe.HasMissingScriptsAtPathForTests(
                "Assets/Definitely/Not/A/Real/Prefab.prefab");

            Assert.That(hasMissingScripts, Is.False);
        }

        [Test]
        public void PrefabThumbnailRequest_AssetKindParticipatesInEqualityAndHash()
        {
            PrefabThumbnailRequest particleRequest = new PrefabThumbnailRequest(
                "guid",
                "Assets/Test.prefab",
                PrefabThumbnailAssetKind.ParticlePrefab,
                PrefabThumbnailSurface.ProjectWindowGrid);
            PrefabThumbnailRequest uiRequest = new PrefabThumbnailRequest(
                "guid",
                "Assets/Test.prefab",
                PrefabThumbnailAssetKind.UiPrefab,
                PrefabThumbnailSurface.ProjectWindowGrid);

            Assert.That(particleRequest.Equals(uiRequest), Is.False);
            Assert.That(particleRequest.GetHashCode(), Is.Not.EqualTo(uiRequest.GetHashCode()));
        }

        [Test]
        public void PersistentCacheKey_ChangesWhenAssetKindChanges()
        {
            string settingsToken = "settings";
            string dependencyToken = "dependency";
            PrefabThumbnailRequest particleRequest = new PrefabThumbnailRequest(
                "guid",
                "Assets/Test.prefab",
                PrefabThumbnailAssetKind.ParticlePrefab,
                PrefabThumbnailSurface.ProjectWindowGrid);
            PrefabThumbnailRequest uiRequest = new PrefabThumbnailRequest(
                "guid",
                "Assets/Test.prefab",
                PrefabThumbnailAssetKind.UiPrefab,
                PrefabThumbnailSurface.ProjectWindowGrid);

            string particleKey = PrefabThumbnailPersistentCache.BuildCacheKey(particleRequest, dependencyToken, settingsToken);
            string uiKey = PrefabThumbnailPersistentCache.BuildCacheKey(uiRequest, dependencyToken, settingsToken);

            Assert.That(particleKey, Is.Not.EqualTo(uiKey));
        }

        [Test]
        public void PersistentCacheDirectory_UsesGenericPrefabFolderName()
        {
            string libraryDirectory = Path.Combine("ProjectRoot", "Library");

            string directory = PrefabThumbnailPersistentCache.BuildCurrentCacheDirectoryPathForTests(libraryDirectory);

            Assert.That(
                directory,
                Is.EqualTo(Path.Combine(libraryDirectory, "Noodle Hammer", "Preview Forge", "PrefabThumbnailCache")));
        }

        [Test]
        public void PersistentCacheDirectory_LegacyParticlePathsRemainMigrationSources()
        {
            string libraryDirectory = Path.Combine("ProjectRoot", "Library");

            string nestedLegacyDirectory = PrefabThumbnailPersistentCache.BuildNestedLegacyCacheDirectoryPathForTests(libraryDirectory);
            string flatLegacyDirectory = PrefabThumbnailPersistentCache.BuildFlatLegacyCacheDirectoryPathForTests(libraryDirectory);
            string currentDirectory = PrefabThumbnailPersistentCache.BuildCurrentCacheDirectoryPathForTests(libraryDirectory);

            Assert.That(
                nestedLegacyDirectory,
                Is.EqualTo(Path.Combine(libraryDirectory, "Noodle Hammer", "Preview Forge", "ParticleThumbnailCache")));
            Assert.That(
                flatLegacyDirectory,
                Is.EqualTo(Path.Combine(libraryDirectory, "ParticleThumbnailCache")));
            Assert.That(currentDirectory, Is.Not.EqualTo(nestedLegacyDirectory));
            Assert.That(currentDirectory, Is.Not.EqualTo(flatLegacyDirectory));
        }

        [Test]
        public void SettingsStorage_UsesPrefabNamedSettingsAssetPath()
        {
            Assert.That(
                PrefabThumbnailSettingsStorage.GetSettingsPathForTests(),
                Is.EqualTo("Assets/Noodle Hammer/Preview Forge/Settings/PrefabThumbnailSettings.asset"));
        }

        [Test]
        public void SettingsStorage_LegacyParticleSettingsPath_RemainsMigrationSource()
        {
            Assert.That(
                PrefabThumbnailSettingsStorage.GetLegacySettingsPathForTests(),
                Is.EqualTo("Assets/Noodle Hammer/Preview Forge/Settings/ParticleThumbnailSettings.asset"));
        }

        [Test]
        public void BulkGenerationSurfaceSelection_UsesOnlyEnabledSurfaces()
        {
            Assert.That(
                PrefabThumbnailService.GetEnabledGenerationSurfacesForTests(drawInProjectGrid: true, drawInProjectList: true),
                Is.EqualTo(new[]
                {
                    PrefabThumbnailSurface.ProjectWindowGrid,
                    PrefabThumbnailSurface.ProjectWindowList,
                }));

            Assert.That(
                PrefabThumbnailService.GetEnabledGenerationSurfacesForTests(drawInProjectGrid: true, drawInProjectList: false),
                Is.EqualTo(new[]
                {
                    PrefabThumbnailSurface.ProjectWindowGrid,
                }));

            Assert.That(
                PrefabThumbnailService.GetEnabledGenerationSurfacesForTests(drawInProjectGrid: false, drawInProjectList: true),
                Is.EqualTo(new[]
                {
                    PrefabThumbnailSurface.ProjectWindowList,
                }));

            Assert.That(
                PrefabThumbnailService.GetEnabledGenerationSurfacesForTests(drawInProjectGrid: false, drawInProjectList: false),
                Is.Empty);
        }

        [Test]
        public void BulkGenerationProgress_UsesExactCompletedRequestFraction()
        {
            Assert.That(PrefabThumbnailService.GetGenerateAllProgressForTests(0, 0), Is.EqualTo(0f));
            Assert.That(PrefabThumbnailService.GetGenerateAllProgressForTests(1, 4), Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(PrefabThumbnailService.GetGenerateAllProgressForTests(4, 4), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void BulkGenerationProgressDetail_ReportsExactCounters()
        {
            string detail = PrefabThumbnailService.BuildGenerateAllProgressDetailForTests(
                completedCount: 3,
                totalCount: 10,
                renderedCount: 1,
                cacheHitCount: 2,
                failedCount: 0,
                assetPath: "Assets/Test.prefab");

            Assert.That(detail, Does.Contain("Completed 3/10"));
            Assert.That(detail, Does.Contain("Rendered 1"));
            Assert.That(detail, Does.Contain("Cache hits 2"));
            Assert.That(detail, Does.Contain("Failed 0"));
            Assert.That(detail, Does.Contain("Assets/Test.prefab"));
        }

        [Test]
        public void SupportIndex_RoundTripsThroughDiskAndRejectsChangedDependencyHash()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), "PreviewForgeTests", System.Guid.NewGuid().ToString("N"));
            // Saving drops guids that no longer resolve, so use a guid that exists in every project.
            string guid = AssetDatabase.AssetPathToGUID("Assets");
            try
            {
                Assume.That(guid, Is.Not.Empty);
                PrefabThumbnailSupportIndex.SetDirectoryOverrideForTests(tempDirectory);
                PrefabThumbnailSupportIndex.Set(guid, PrefabThumbnailAssetKind.ParticlePrefab, "hash-a");
                PrefabThumbnailSupportIndex.SaveIfDirty();

                PrefabThumbnailSupportIndex.ResetForTests();
                Assert.That(PrefabThumbnailSupportIndex.TryGetKind(guid, "hash-a", out PrefabThumbnailAssetKind kind), Is.True);
                Assert.That(kind, Is.EqualTo(PrefabThumbnailAssetKind.ParticlePrefab));
                Assert.That(PrefabThumbnailSupportIndex.TryGetKind(guid, "hash-b", out _), Is.False);
            }
            finally
            {
                PrefabThumbnailSupportIndex.SetDirectoryOverrideForTests(null);
                if (Directory.Exists(tempDirectory))
                    Directory.Delete(tempDirectory, true);
            }
        }

        [Test]
        public void SupportIndex_IgnoresV1FilesThatListedVfxPrefabsAsUnsupported()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), "PreviewForgeTests", System.Guid.NewGuid().ToString("N"));
            string guid = AssetDatabase.AssetPathToGUID("Assets");
            try
            {
                Assume.That(guid, Is.Not.Empty);
                PrefabThumbnailSupportIndex.SetDirectoryOverrideForTests(tempDirectory);
                PrefabThumbnailSupportIndex.Set(guid, PrefabThumbnailAssetKind.Unsupported, "hash-a");
                PrefabThumbnailSupportIndex.SaveIfDirty();

                string indexPath = Directory.GetFiles(tempDirectory, "support-index.txt", SearchOption.AllDirectories)[0];
                string[] lines = File.ReadAllLines(indexPath);
                lines[0] = "preview-forge-support-index-v1";
                File.WriteAllLines(indexPath, lines);

                PrefabThumbnailSupportIndex.ResetForTests();
                Assert.That(PrefabThumbnailSupportIndex.TryGetKind(guid, "hash-a", out _), Is.False);
            }
            finally
            {
                PrefabThumbnailSupportIndex.SetDirectoryOverrideForTests(null);
                if (Directory.Exists(tempDirectory))
                    Directory.Delete(tempDirectory, true);
            }
        }

        [Test]
        public void PersistentCache_SaveRemovesSupersededRendersForSameSurface()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), "PreviewForgeTests", System.Guid.NewGuid().ToString("N"));
            PrefabThumbnailRequest request = new PrefabThumbnailRequest(
                "superseded-guid",
                "Assets/Superseded.prefab",
                PrefabThumbnailAssetKind.ParticlePrefab,
                PrefabThumbnailSurface.ProjectWindowGrid);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(tempDirectory);
                texture.Apply();
                PrefabThumbnailPersistentCache.SaveTexture(request, "old-hash", texture);
                PrefabThumbnailPersistentCache.SaveTexture(request, "new-hash", texture);

                string[] files = Directory.GetFiles(tempDirectory, "superseded-guid_*.png");
                Assert.That(files.Length, Is.EqualTo(1));
                StringAssert.Contains("_new-hash_", Path.GetFileName(files[0]));
            }
            finally
            {
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(null);
                PrefabThumbnailPersistentCache.ResetCachedDiskStatsForTests();
                if (Directory.Exists(tempDirectory))
                    Directory.Delete(tempDirectory, true);

                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void BulkGeneration_PersistentCacheHit_LoadsSynchronouslyWithoutDeferredQueue()
        {
            string tempDirectory = Path.Combine(Path.GetTempPath(), "PreviewForgeTests", System.Guid.NewGuid().ToString("N"));
            const string assetPath = "Assets/CacheHit.prefab";
            // Match the token the service computes for this path (an all-zero hash for a missing asset).
            string dependencyToken = AssetDatabase.GetAssetDependencyHash(assetPath).ToString();
            PrefabThumbnailRequest request = new PrefabThumbnailRequest(
                "cache-hit-guid",
                assetPath,
                PrefabThumbnailAssetKind.ParticlePrefab,
                PrefabThumbnailSurface.ProjectWindowGrid);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(tempDirectory);
                PrefabThumbnailPersistentCache.ResetCachedDiskStatsForTests();
                PrefabThumbnailService.ClearMemoryCache();

                texture.SetPixels(new[]
                {
                    Color.white,
                    Color.white,
                    Color.white,
                    Color.white,
                });
                texture.Apply();
                PrefabThumbnailPersistentCache.SaveTexture(request, dependencyToken, texture);

                PrefabThumbnailService.ModalGenerateRequestResult result =
                    PrefabThumbnailService.ResolveModalGenerateRequestForTests(request);

                Assert.That(result, Is.EqualTo(PrefabThumbnailService.ModalGenerateRequestResult.CacheHit));
                Assert.That(PrefabThumbnailService.GetPendingPersistentLoadCountForTests(), Is.EqualTo(0));
            }
            finally
            {
                PrefabThumbnailService.ClearMemoryCache();
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(null);
                if (Directory.Exists(tempDirectory))
                    Directory.Delete(tempDirectory, true);

                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void BadgeResolver_ParticlePrefab_ResolvesParticleBadge()
        {
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.ParticlePrefab),
                Is.EqualTo(PrefabThumbnailBadgeType.Particle));
        }

        [Test]
        public void BadgeResolver_UiPrefab_ResolvesUiBadge()
        {
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.UiPrefab),
                Is.EqualTo(PrefabThumbnailBadgeType.Ui));
        }

        [Test]
        public void BadgeResolver_UnsupportedKind_ResolvesNoBadge()
        {
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.Unsupported),
                Is.EqualTo(PrefabThumbnailBadgeType.None));
        }

        [Test]
        public void BadgeDrawer_ListView_DoesNotDraw()
        {
            bool shouldDraw = PrefabThumbnailBadgeDrawer.ShouldDraw(
                PrefabThumbnailBadgeType.Ui,
                PrefabThumbnailSurface.ProjectWindowList,
                showGridViewBadges: true);

            Assert.That(shouldDraw, Is.False);
        }

        [Test]
        public void BadgeDrawer_DisabledToggle_DoesNotDraw()
        {
            bool shouldDraw = PrefabThumbnailBadgeDrawer.ShouldDraw(
                PrefabThumbnailBadgeType.Particle,
                PrefabThumbnailSurface.ProjectWindowGrid,
                showGridViewBadges: false);

            Assert.That(shouldDraw, Is.False);
        }

        [Test]
        public void SharedSettingsToken_DoesNotChangeWhenBadgeToggleChanges()
        {
            PrefabThumbnailSettingsStorage withBadges = ScriptableObject.CreateInstance<PrefabThumbnailSettingsStorage>();
            PrefabThumbnailSettingsStorage withoutBadges = ScriptableObject.CreateInstance<PrefabThumbnailSettingsStorage>();
            try
            {
                withBadges.ResetToDefaults();
                withoutBadges.ResetToDefaults();
                withBadges.showGridViewBadges = true;
                withoutBadges.showGridViewBadges = false;

                string withBadgesToken = PrefabThumbnailSettings.BuildPersistentSettingsToken(withBadges);
                string withoutBadgesToken = PrefabThumbnailSettings.BuildPersistentSettingsToken(withoutBadges);

                Assert.That(withBadgesToken, Is.EqualTo(withoutBadgesToken));
            }
            finally
            {
                Object.DestroyImmediate(withBadges);
                Object.DestroyImmediate(withoutBadges);
            }
        }

        [Test]
        public void UiFraming_MultiGraphicBoundsUnion_IsCorrect()
        {
            GameObject root = new GameObject("BoundsRoot", typeof(RectTransform));
            try
            {
                GameObject left = CreateImageChild(root.transform, "Left", new Vector2(100f, 50f), new Vector2(-120f, 0f));
                GameObject right = CreateImageChild(root.transform, "Right", new Vector2(80f, 120f), new Vector2(140f, 30f));
                Component[] graphics = root.GetComponentsInChildren<Graphic>(true);

                Bounds bounds = UiPrefabThumbnailRenderer.ComputeGraphicBoundsForTests(graphics, root.transform);

                Assert.That(bounds.min.x, Is.EqualTo(-170f).Within(0.01f));
                Assert.That(bounds.max.x, Is.EqualTo(180f).Within(0.01f));
                // The right image (height 120 centered at y=30) extends lower than the left one.
                Assert.That(bounds.min.y, Is.EqualTo(-30f).Within(0.01f));
                Assert.That(bounds.max.y, Is.EqualTo(90f).Within(0.01f));

                Object.DestroyImmediate(left);
                Object.DestroyImmediate(right);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UiFraming_InactiveChildGraphic_IsExcludedFromBoundsUnion()
        {
            GameObject root = new GameObject("BoundsRoot", typeof(RectTransform));
            try
            {
                CreateImageChild(root.transform, "Active", new Vector2(100f, 50f), new Vector2(-40f, 0f));
                GameObject inactive = CreateImageChild(root.transform, "Inactive", new Vector2(80f, 120f), new Vector2(200f, 30f));
                inactive.SetActive(false);
                Component[] graphics = root.GetComponentsInChildren<Graphic>(true);

                Bounds bounds = UiPrefabThumbnailRenderer.ComputeGraphicBoundsForTests(graphics, root.transform);

                Assert.That(bounds.min.x, Is.EqualTo(-90f).Within(0.01f));
                Assert.That(bounds.max.x, Is.EqualTo(10f).Within(0.01f));
                Assert.That(bounds.min.y, Is.EqualTo(-25f).Within(0.01f));
                Assert.That(bounds.max.y, Is.EqualTo(25f).Within(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UiFraming_CenteredLooseElement_ComputesExpectedCenterAndSize()
        {
            GameObject root = new GameObject("CenteredRoot", typeof(RectTransform));
            try
            {
                RectTransform rectTransform = root.GetComponent<RectTransform>();
                rectTransform.anchoredPosition3D = new Vector3(30f, -20f, 0f);
                rectTransform.sizeDelta = new Vector2(160f, 40f);
                root.AddComponent<Image>();

                Component[] graphics = root.GetComponentsInChildren<Graphic>(true);
                Bounds bounds = UiPrefabThumbnailRenderer.ComputeGraphicBoundsForTests(graphics, root.transform);
                float orthographicSize = UiPrefabThumbnailRenderer.ComputeOrthographicSizeForBoundsForTests(bounds);

                Assert.That(bounds.center.x, Is.EqualTo(30f).Within(0.01f));
                Assert.That(bounds.center.y, Is.EqualTo(-20f).Within(0.01f));
                Assert.That(orthographicSize, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UiFraming_InactiveChildGraphic_IsExcludedFromFrameData()
        {
            GameObject root = new GameObject("RotatedCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                CreateImageChild(root.transform, "Active", new Vector2(200f, 80f), Vector2.zero);
                GameObject inactive = CreateImageChild(root.transform, "Inactive", new Vector2(80f, 80f), new Vector2(220f, 0f));
                inactive.SetActive(false);
                Component[] graphics = root.GetComponentsInChildren<Graphic>(true);

                bool success = UiPrefabThumbnailRenderer.TryComputeFrameDataForTests(graphics, root.transform, out UiGraphicFrameData frameData);

                Assert.That(success, Is.True);
                Assert.That(frameData.PlaneExtents.x, Is.EqualTo(100f).Within(0.01f));
                Assert.That(frameData.PlaneExtents.y, Is.EqualTo(40f).Within(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UiFraming_RotatedCanvas_UsesUiPlaneInsteadOfWorldAxes()
        {
            GameObject root = new GameObject("RotatedCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                RectTransform rootRectTransform = root.GetComponent<RectTransform>();
                rootRectTransform.rotation = Quaternion.Euler(90f, 0f, 0f);

                CreateImageChild(root.transform, "Panel", new Vector2(200f, 80f), Vector2.zero);
                Component[] graphics = root.GetComponentsInChildren<Graphic>(true);

                bool success = UiPrefabThumbnailRenderer.TryComputeFrameDataForTests(graphics, root.transform, out UiGraphicFrameData frameData);

                Assert.That(success, Is.True);
                Assert.That(Vector3.Dot(frameData.Forward, root.transform.forward), Is.GreaterThan(0.999f));
                Assert.That(frameData.PlaneExtents.x, Is.EqualTo(100f).Within(0.01f));
                Assert.That(frameData.PlaneExtents.y, Is.EqualTo(40f).Within(0.01f));
                Assert.That(frameData.DepthExtent, Is.LessThan(0.05f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UiFraming_VisiblePixelScan_FindsTinyCenteredContent()
        {
            Color32[] pixels = new Color32[64 * 64];
            for (int y = 30; y < 34; y++)
            {
                for (int x = 29; x < 35; x++)
                    pixels[y * 64 + x] = new Color32(255, 255, 255, 255);
            }

            bool success = UiPrefabThumbnailRenderer.TryComputeVisiblePixelRectForTests(pixels, 64, 64, out RectInt pixelRect);

            Assert.That(success, Is.True);
            Assert.That(pixelRect.xMin, Is.EqualTo(29));
            Assert.That(pixelRect.yMin, Is.EqualTo(30));
            Assert.That(pixelRect.width, Is.EqualTo(6));
            Assert.That(pixelRect.height, Is.EqualTo(4));
        }

        [Test]
        public void UiFraming_VisiblePixelScan_FindsContentAgainstKeyedBackground()
        {
            Color32 clearPixel = new Color32(255, 0, 255, 255);
            Color32[] pixels = new Color32[64 * 64];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clearPixel;

            for (int y = 30; y < 34; y++)
            {
                for (int x = 29; x < 35; x++)
                    pixels[y * 64 + x] = new Color32(255, 255, 255, 255);
            }

            bool success = UiPrefabThumbnailRenderer.TryComputeVisiblePixelRectForTests(pixels, 64, 64, clearPixel, out RectInt pixelRect);

            Assert.That(success, Is.True);
            Assert.That(pixelRect.xMin, Is.EqualTo(29));
            Assert.That(pixelRect.yMin, Is.EqualTo(30));
            Assert.That(pixelRect.width, Is.EqualTo(6));
            Assert.That(pixelRect.height, Is.EqualTo(4));
        }

        [Test]
        public void UiFraming_AlphaTighten_ShrinksFrameForTinyCenteredContent()
        {
            UiPrefabThumbnailRenderer.ComputeRefinedFrameForTests(
                new Vector2(200f, 80f),
                currentOrthographicSize: 230f,
                visiblePixelRect: new RectInt(29, 30, 6, 4),
                width: 64,
                height: 64,
                out float refinedOrthographicSize,
                out Vector2 normalizedCenterOffset);

            Assert.That(refinedOrthographicSize, Is.LessThan(230f));
            Assert.That(Mathf.Abs(normalizedCenterOffset.x), Is.LessThan(0.02f));
            Assert.That(Mathf.Abs(normalizedCenterOffset.y), Is.LessThan(0.02f));
        }

        [Test]
        public void UiFraming_AlphaTighten_RecentersOffAxisContent()
        {
            UiPrefabThumbnailRenderer.ComputeRefinedFrameForTests(
                new Vector2(200f, 80f),
                currentOrthographicSize: 230f,
                visiblePixelRect: new RectInt(44, 10, 10, 8),
                width: 64,
                height: 64,
                out _,
                out Vector2 normalizedCenterOffset);

            Assert.That(normalizedCenterOffset.x, Is.GreaterThan(0.1f));
            Assert.That(normalizedCenterOffset.y, Is.LessThan(-0.1f));
        }

        [Test]
        public void UiFraming_ExtremeAspectRatio_RemainsFullyInView()
        {
            float orthographicSize = UiPrefabThumbnailRenderer.ComputeOrthographicSizeForPlaneExtentsForTests(new Vector2(200f, 20f), 1f);

            Assert.That(orthographicSize, Is.GreaterThanOrEqualTo(200f));
            Assert.That(orthographicSize, Is.GreaterThanOrEqualTo(20f));
        }

        [Test]
        public void SharedSettingsToken_ChangesWhenSharedDisplaySettingsChange()
        {
            string baseline = PrefabThumbnailSettings.BuildPersistentSettingsToken(
                gridRenderSize: 128,
                listRenderSize: 32,
                backgroundColor: new Color(0.15f, 0.15f, 0.15f, 1f),
                boundsPadding: 0.15f,
                cameraFov: 30f,
                cameraYaw: 35f,
                cameraPitch: 25f,
                scanMaxSeconds: 3f,
                motionPadding: 0.2f,
                motionRadius: 3f,
                motionSpeed: 60f,
                enableTightFraming: true,
                particleFramingPercentile: 0.92f,
                thumbnailFillTarget: 1f);

            string changed = PrefabThumbnailSettings.BuildPersistentSettingsToken(
                gridRenderSize: 96,
                listRenderSize: 32,
                backgroundColor: new Color(0.15f, 0.15f, 0.15f, 1f),
                boundsPadding: 0.15f,
                cameraFov: 30f,
                cameraYaw: 35f,
                cameraPitch: 25f,
                scanMaxSeconds: 3f,
                motionPadding: 0.2f,
                motionRadius: 3f,
                motionSpeed: 60f,
                enableTightFraming: true,
                particleFramingPercentile: 0.92f,
                thumbnailFillTarget: 1f);

            Assert.That(changed, Is.Not.EqualTo(baseline));
        }

        [Test]
        public void SharedSettingsToken_ChangesWhenParticleFramingSettingsChange()
        {
            string baseline = PrefabThumbnailSettings.BuildPersistentSettingsToken(
                gridRenderSize: 128,
                listRenderSize: 32,
                backgroundColor: new Color(0.15f, 0.15f, 0.15f, 1f),
                boundsPadding: 0.15f,
                cameraFov: 30f,
                cameraYaw: 35f,
                cameraPitch: 25f,
                scanMaxSeconds: 3f,
                motionPadding: 0.2f,
                motionRadius: 3f,
                motionSpeed: 60f,
                enableTightFraming: true,
                particleFramingPercentile: 0.92f,
                thumbnailFillTarget: 1f);

            string changed = PrefabThumbnailSettings.BuildPersistentSettingsToken(
                gridRenderSize: 128,
                listRenderSize: 32,
                backgroundColor: new Color(0.15f, 0.15f, 0.15f, 1f),
                boundsPadding: 0.15f,
                cameraFov: 30f,
                cameraYaw: 35f,
                cameraPitch: 25f,
                scanMaxSeconds: 3f,
                motionPadding: 0.2f,
                motionRadius: 3f,
                motionSpeed: 60f,
                enableTightFraming: true,
                particleFramingPercentile: 0.97f,
                thumbnailFillTarget: 1f);

            Assert.That(changed, Is.Not.EqualTo(baseline));
        }

        [Test]
        public void SharedSettingsToken_IgnoresVisibilityPerformanceAndTimeoutSettings()
        {
            PrefabThumbnailSettingsStorage baseline = ScriptableObject.CreateInstance<PrefabThumbnailSettingsStorage>();
            PrefabThumbnailSettingsStorage changed = ScriptableObject.CreateInstance<PrefabThumbnailSettingsStorage>();
            try
            {
                baseline.ResetToDefaults();
                changed.ResetToDefaults();
                changed.drawInProjectList = !baseline.drawInProjectList;
                changed.drawInProjectGrid = !baseline.drawInProjectGrid;
                changed.particleRenderTimeoutSeconds = baseline.particleRenderTimeoutSeconds + 2f;
                changed.maxRendersPerUpdate = baseline.maxRendersPerUpdate + 3;
                changed.renderBudgetMs = baseline.renderBudgetMs + 10f;
                changed.memoryCacheMaxEntries = baseline.memoryCacheMaxEntries + 100;

                Assert.That(
                    PrefabThumbnailSettings.BuildPersistentSettingsToken(changed),
                    Is.EqualTo(PrefabThumbnailSettings.BuildPersistentSettingsToken(baseline)));
            }
            finally
            {
                Object.DestroyImmediate(baseline);
                Object.DestroyImmediate(changed);
            }
        }

        [Test]
        public void PreviewEditorTransitionGuard_UnsafeTransitionMatchesFlags()
        {
            Assert.That(PreviewEditorTransitionGuard.ComputeIsUnsafeTransitionForTests(false, false, false), Is.False);
            Assert.That(PreviewEditorTransitionGuard.ComputeIsUnsafeTransitionForTests(true, false, false), Is.True);
            Assert.That(PreviewEditorTransitionGuard.ComputeIsUnsafeTransitionForTests(false, true, false), Is.True);
            Assert.That(PreviewEditorTransitionGuard.ComputeIsUnsafeTransitionForTests(false, false, true), Is.True);
        }

        [Test]
        public void PreviewEditorTransitionGuard_AssetUpdateOnlyExcludesCompileAndPlayMode()
        {
            Assert.That(PreviewEditorTransitionGuard.ComputeIsAssetUpdateOnlyForTests(false, true, false), Is.True);
            Assert.That(PreviewEditorTransitionGuard.ComputeIsAssetUpdateOnlyForTests(false, false, false), Is.False);
            Assert.That(PreviewEditorTransitionGuard.ComputeIsAssetUpdateOnlyForTests(true, true, false), Is.False);
            Assert.That(PreviewEditorTransitionGuard.ComputeIsAssetUpdateOnlyForTests(false, true, true), Is.False);
        }

        [Test]
        public void PreviewSettings_ShutdownClearsStaticSubscribers()
        {
            PreviewSettings.ShutdownForPlayModeTransition();

            int notificationCount = 0;
            Action handler = () => notificationCount++;

            PreviewSettings.SettingsChanged += handler;
            PreviewSettings.NotifyChanged();
            Assert.That(notificationCount, Is.EqualTo(1));

            PreviewSettings.ShutdownForPlayModeTransition();
            PreviewSettings.NotifyChanged();
            Assert.That(notificationCount, Is.EqualTo(1));

            PreviewSettings.SettingsChanged += handler;
            PreviewSettings.NotifyChanged();
            Assert.That(notificationCount, Is.EqualTo(2));

            PreviewSettings.ShutdownForPlayModeTransition();
        }

        [Test]
        public void PrefabThumbnailSettings_ShutdownClearsStaticSubscribers()
        {
            PrefabThumbnailSettings.ShutdownForPlayModeTransition();

            int notificationCount = 0;
            Action handler = () => notificationCount++;

            PrefabThumbnailSettings.SettingsChanged += handler;
            PrefabThumbnailSettings.NotifyChanged();
            Assert.That(notificationCount, Is.EqualTo(1));

            PrefabThumbnailSettings.ShutdownForPlayModeTransition();
            PrefabThumbnailSettings.NotifyChanged();
            Assert.That(notificationCount, Is.EqualTo(1));

            PrefabThumbnailSettings.SettingsChanged += handler;
            PrefabThumbnailSettings.NotifyChanged();
            Assert.That(notificationCount, Is.EqualTo(2));

            PrefabThumbnailSettings.ShutdownForPlayModeTransition();
        }

        [Test]
        public void PrefabThumbnailSettings_PersistentCacheIsAlwaysEnabled()
        {
            Assert.That(PrefabThumbnailSettings.EnablePersistentCache, Is.True);
        }

        [Test]
        public void PreviewUpdateLoop_ShutdownClearsRegisteredCallbacks()
        {
            PreviewUpdateLoop.InitializeForEditMode();

            bool isRegistered = false;
            EditorApplication.CallbackFunction callback = () => { };
            PreviewUpdateLoop.EnsureRegistered(ref isRegistered, callback);

            Assert.That(PreviewUpdateLoop.GetRegisteredCallbackCountForTests(), Is.EqualTo(1));

            PreviewUpdateLoop.ShutdownForPlayModeTransition();
            Assert.That(PreviewUpdateLoop.GetRegisteredCallbackCountForTests(), Is.EqualTo(0));

            PreviewUpdateLoop.InitializeForEditMode();
            bool secondRegistration = false;
            PreviewUpdateLoop.EnsureRegistered(ref secondRegistration, callback);
            Assert.That(PreviewUpdateLoop.GetRegisteredCallbackCountForTests(), Is.EqualTo(1));
            PreviewUpdateLoop.EnsureUnregistered(ref secondRegistration, callback);
            PreviewUpdateLoop.ShutdownForPlayModeTransition();
        }

        [Test]
        public void PreviewUpdateLoop_ReRegistersOwnerWithStaleFlagAfterShutdown()
        {
            PreviewUpdateLoop.InitializeForEditMode();

            bool isRegistered = false;
            EditorApplication.CallbackFunction callback = () => { };
            PreviewUpdateLoop.EnsureRegistered(ref isRegistered, callback);
            PreviewUpdateLoop.ShutdownForPlayModeTransition();

            // The owner still believes it is registered, as after a play mode transition without a domain reload.
            Assert.That(isRegistered, Is.True);
            PreviewUpdateLoop.EnsureRegistered(ref isRegistered, callback);
            Assert.That(PreviewUpdateLoop.GetRegisteredCallbackCountForTests(), Is.EqualTo(1));

            PreviewUpdateLoop.EnsureUnregistered(ref isRegistered, callback);
            PreviewUpdateLoop.ShutdownForPlayModeTransition();
        }

        [Test]
        public void PreviewSessionShutdown_ClearsSharedSessionCaches()
        {
            SeedPrivateDictionaryEntry(typeof(ModelPrefabPreviewSession), "SessionStateByAssetPath");
            SeedPrivateDictionaryEntry(typeof(ParticlePrefabPreviewSession), "SessionStateByAssetPath");
            SeedPrivateDictionaryEntry(typeof(SpritePrefabPreviewSession), "SessionStateByAssetPath");

            Assert.That(ModelPrefabPreviewSession.GetSessionStateCacheCountForTests(), Is.EqualTo(1));
            Assert.That(ParticlePrefabPreviewSession.GetSessionStateCacheCountForTests(), Is.EqualTo(1));
            Assert.That(SpritePrefabPreviewSession.GetSessionStateCacheCountForTests(), Is.EqualTo(1));

            ModelPrefabPreviewSession.ShutdownForPlayModeTransition();
            ParticlePrefabPreviewSession.ShutdownForPlayModeTransition();
            SpritePrefabPreviewSession.ShutdownForPlayModeTransition();

            Assert.That(ModelPrefabPreviewSession.GetSessionStateCacheCountForTests(), Is.EqualTo(0));
            Assert.That(ParticlePrefabPreviewSession.GetSessionStateCacheCountForTests(), Is.EqualTo(0));
            Assert.That(SpritePrefabPreviewSession.GetSessionStateCacheCountForTests(), Is.EqualTo(0));
        }

        [Test]
        public void PrefabThumbnailService_ShutdownClearsVolatileStateWithoutDeletingDiskCache()
        {
            string cacheDirectory = Path.Combine(Path.GetTempPath(), "PreviewForgeCacheTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cacheDirectory);

            try
            {
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(cacheDirectory);
                PrefabThumbnailService.ShutdownForPlayModeTransition();
                PrefabThumbnailSettings.ShutdownForPlayModeTransition();
                PrefabThumbnailService.InitializeForEditMode();

                PrefabThumbnailRequest cacheRequest = new PrefabThumbnailRequest(
                    "guid-cache",
                    "Assets/Cache.prefab",
                    PrefabThumbnailAssetKind.ParticlePrefab,
                    PrefabThumbnailSurface.ProjectWindowGrid);
                PrefabThumbnailRequest deferredRequest = new PrefabThumbnailRequest(
                    "guid-deferred",
                    "Assets/Deferred.prefab",
                    PrefabThumbnailAssetKind.ParticlePrefab,
                    PrefabThumbnailSurface.ProjectWindowList);
                string dependencyToken = "dep";

                Texture2D texture = CreateFilledTexture(4, 4, Color.white);
                PrefabThumbnailPersistentCache.SaveTexture(cacheRequest, dependencyToken, texture);
                string cacheFilePath = Path.Combine(
                    cacheDirectory,
                    PrefabThumbnailPersistentCache.BuildCacheKey(
                        cacheRequest,
                        dependencyToken,
                        PrefabThumbnailSettings.GetPersistentSettingsToken()) + ".png");

                PrefabThumbnailService.StoreCacheRecordForTests(cacheRequest, dependencyToken, texture);
                PrefabThumbnailService.EnqueueForTests(cacheRequest, prioritize: true);
                PrefabThumbnailService.EnqueuePersistentLoadForTests(deferredRequest, dependencyToken);
                PrefabThumbnailService.MarkFailedRequestForTests(cacheRequest, dependencyToken);
                PrefabThumbnailService.InitializeForEditMode();

                Assert.That(File.Exists(cacheFilePath), Is.True);
                Assert.That(PrefabThumbnailService.GetMemoryCacheEntryCountForTests(), Is.EqualTo(1));
                Assert.That(PrefabThumbnailService.GetPendingPersistentLoadCountForTests(), Is.EqualTo(1));
                Assert.That(PrefabThumbnailService.IsProjectWindowHookRegisteredForTests(), Is.True);
                Assert.That(PrefabThumbnailService.IsEditorUpdateHookRegisteredForTests(), Is.True);

                PrefabThumbnailService.ShutdownForPlayModeTransition();

                PrefabThumbnailService.CacheStats cacheStats = PrefabThumbnailService.GetCacheStats();
                Assert.That(PrefabThumbnailService.GetMemoryCacheEntryCountForTests(), Is.EqualTo(0));
                Assert.That(PrefabThumbnailService.GetPendingPersistentLoadCountForTests(), Is.EqualTo(0));
                Assert.That(PrefabThumbnailService.IsProjectWindowHookRegisteredForTests(), Is.False);
                Assert.That(PrefabThumbnailService.IsEditorUpdateHookRegisteredForTests(), Is.False);
                Assert.That(cacheStats.TotalEntries, Is.EqualTo(0));
                Assert.That(cacheStats.FailedCount, Is.EqualTo(0));
                Assert.That(cacheStats.QueueDepth, Is.EqualTo(0));
                Assert.That(cacheStats.GeneratingCount, Is.EqualTo(0));
                Assert.That(File.Exists(cacheFilePath), Is.True);
            }
            finally
            {
                PrefabThumbnailService.ShutdownForPlayModeTransition();
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(null);
                PrefabThumbnailPersistentCache.ResetCachedDiskStatsForTests();
                PrefabThumbnailSettings.ShutdownForPlayModeTransition();
                RestoreLiveThumbnailService();
                if (Directory.Exists(cacheDirectory))
                    Directory.Delete(cacheDirectory, true);
            }
        }

        [Test]
        public void PrefabThumbnailService_EnterPlayModeReadOnly_RestoresCachedThumbnailWithoutRendering()
        {
            string cacheDirectory = Path.Combine(Path.GetTempPath(), "PreviewForgePlayReadOnly_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(cacheDirectory);

            try
            {
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(cacheDirectory);
                PrefabThumbnailService.ShutdownForPlayModeTransition();
                PrefabThumbnailSettings.ShutdownForPlayModeTransition();
                PrefabThumbnailService.InitializeForEditMode();

                PrefabThumbnailRequest request = new PrefabThumbnailRequest(
                    "guid-play-cache",
                    "Assets/PlayCache.prefab",
                    PrefabThumbnailAssetKind.ParticlePrefab,
                    PrefabThumbnailSurface.ProjectWindowGrid);
                string dependencyToken = "dep";
                Texture2D texture = CreateFilledTexture(4, 4, Color.cyan);

                PrefabThumbnailPersistentCache.SaveTexture(request, dependencyToken, texture);
                PrefabThumbnailService.StoreCacheRecordForTests(request, dependencyToken, texture);
                PrefabThumbnailService.EnqueueForTests(request, prioritize: true);

                Assert.That(PrefabThumbnailService.IsProjectWindowHookRegisteredForTests(), Is.True);
                Assert.That(PrefabThumbnailService.IsEditorUpdateHookRegisteredForTests(), Is.True);

                PrefabThumbnailService.EnterPlayModeReadOnly();

                Assert.That(PrefabThumbnailService.IsReadOnlyDuringPlayModeForTests(), Is.True);
                Assert.That(PrefabThumbnailService.GetMemoryCacheEntryCountForTests(), Is.EqualTo(1));
                PrefabThumbnailService.ClearMemoryCache();
                Assert.That(PrefabThumbnailService.IsProjectWindowHookRegisteredForTests(), Is.True);
                Assert.That(PrefabThumbnailService.IsEditorUpdateHookRegisteredForTests(), Is.False);
                Assert.That(PrefabThumbnailService.GetPendingPersistentLoadCountForTests(), Is.EqualTo(0));
                Assert.That(PrefabThumbnailService.TryRestoreFromPersistentCacheForTests(request, dependencyToken), Is.True);
                Assert.That(PrefabThumbnailService.GetMemoryCacheEntryCountForTests(), Is.EqualTo(1));

                PrefabThumbnailService.InitializeForEditMode();
                Assert.That(PrefabThumbnailService.IsReadOnlyDuringPlayModeForTests(), Is.False);
            }
            finally
            {
                PrefabThumbnailService.ShutdownForPlayModeTransition();
                PrefabThumbnailPersistentCache.SetCacheDirectoryOverrideForTests(null);
                PrefabThumbnailPersistentCache.ResetCachedDiskStatsForTests();
                PrefabThumbnailSettings.ShutdownForPlayModeTransition();
                RestoreLiveThumbnailService();
                if (Directory.Exists(cacheDirectory))
                    Directory.Delete(cacheDirectory, true);
            }
        }

        [Test]
        public void RenderJob_ResumesAcrossStepsAndHandsOverResult()
        {
            Texture2D produced = null;
            int cleanups = 0;
            PrefabThumbnailRenderJob job = new PrefabThumbnailRenderJob(
                CountingRoutine(5, () => produced = CreateFilledTexture(2, 2, Color.red)),
                () => produced,
                () => cleanups++,
                timeoutSeconds: 60.0,
                onTimedOut: null);

            int steps = 0;
            while (!job.Step(0.0))
                steps++;

            Assert.That(steps, Is.GreaterThan(1), "A zero-length slice should stop at every checkpoint.");
            Texture2D result = job.TakeResult();
            Assert.That(result, Is.Not.Null);
            Assert.That(cleanups, Is.EqualTo(1));

            job.Dispose();
            Assert.That(result != null, Is.True, "Disposing must not destroy a texture the caller took.");
            Object.DestroyImmediate(result);
        }

        [Test]
        public void RenderJob_TimeoutCountsWorkAndCleansUp()
        {
            bool timedOut = false;
            int cleanups = 0;
            PrefabThumbnailRenderJob job = new PrefabThumbnailRenderJob(
                EndlessRoutine(),
                () => null,
                () => cleanups++,
                timeoutSeconds: 0.0,
                onTimedOut: () => timedOut = true);

            Assert.That(job.Step(1.0), Is.True);
            Assert.That(timedOut, Is.True);
            Assert.That(cleanups, Is.EqualTo(1));
            Assert.That(job.TakeResult(), Is.Null);
        }

        [Test]
        public void RenderJob_DisposeMidwayRunsRoutineFinallyAndCleanupOnce()
        {
            bool finallyRan = false;
            int cleanups = 0;
            PrefabThumbnailRenderJob job = new PrefabThumbnailRenderJob(
                NestedRoutineWithFinally(() => finallyRan = true),
                () => null,
                () => cleanups++,
                timeoutSeconds: 60.0,
                onTimedOut: null);

            Assert.That(job.Step(0.0), Is.False);
            job.Dispose();
            job.Dispose();

            Assert.That(finallyRan, Is.True);
            Assert.That(cleanups, Is.EqualTo(1));
            Assert.That(job.IsDone, Is.True);
        }

        [Test]
        public void RenderJob_WaitForNextEditorUpdateEndsTheSlice()
        {
            int resumed = 0;
            PrefabThumbnailRenderJob job = new PrefabThumbnailRenderJob(
                WaitingRoutine(() => resumed++),
                () => null,
                () => { },
                timeoutSeconds: 60.0,
                onTimedOut: null);

            Assert.That(job.Step(10.0), Is.False, "The wait token must end the slice even with time left.");
            Assert.That(resumed, Is.EqualTo(0));
            Assert.That(job.Step(10.0), Is.True);
            Assert.That(resumed, Is.EqualTo(1));
            job.Dispose();
        }

        private static IEnumerator WaitingRoutine(Action onResumed)
        {
            yield return PrefabThumbnailRenderJob.WaitForNextEditorUpdate;
            onResumed();
        }

        private static IEnumerator CountingRoutine(int checkpoints, Action onFinished)
        {
            for (int i = 0; i < checkpoints; i++)
                yield return null;

            onFinished();
        }

        private static IEnumerator EndlessRoutine()
        {
            while (true)
                yield return null;
        }

        private static IEnumerator NestedRoutineWithFinally(Action onFinally)
        {
            try
            {
                yield return EndlessRoutine();
            }
            finally
            {
                onFinally();
            }
        }

        [Test]
        public void PreviewFraming_TrimmedBoundsIgnoreRareHugeParticles()
        {
            var samples = new System.Collections.Generic.List<Bounds>();
            for (int i = 0; i < 100; i++)
                samples.Add(new Bounds(new Vector3((i % 10) * 0.1f, (i / 10) * 0.1f, 0f), Vector3.one * 0.2f));

            // Two faint full-screen quads, like a glow and a shockwave mesh.
            samples.Add(new Bounds(Vector3.zero, Vector3.one * 50f));
            samples.Add(new Bounds(Vector3.zero, Vector3.one * 20f));

            Assert.That(ParticlePrefabPreviewSession.TryBuildTrimmedBounds(samples, 0.92f, out Bounds trimmed), Is.True);
            Assert.That(trimmed.size.x, Is.LessThan(2f));
            Assert.That(trimmed.size.y, Is.LessThan(2f));

            Assert.That(ParticlePrefabPreviewSession.TryBuildTrimmedBounds(samples.GetRange(0, 4), 0.92f, out _), Is.False,
                "Too few samples to trim should fall back to the full bounds.");
        }

        #region VFX Graph

        [Test]
        public void BadgeResolver_VfxPrefab_ResolvesVfxBadge()
        {
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.VfxPrefab),
                Is.EqualTo(PrefabThumbnailBadgeType.Vfx));
        }

        [Test]
        public void BadgeResolver_VfxGraphAsset_ResolvesGraphBadgeAndPrefabKeepsComponentBadge()
        {
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.VfxPrefab, "Assets/Fx/Hit.vfx"),
                Is.EqualTo(PrefabThumbnailBadgeType.VfxGraph));
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.VfxPrefab, "Assets/Fx/Hit.prefab"),
                Is.EqualTo(PrefabThumbnailBadgeType.Vfx));
            Assert.That(
                PrefabThumbnailBadgeResolver.Resolve(PrefabThumbnailAssetKind.ParticlePrefab, "Assets/Fx/Hit.prefab"),
                Is.EqualTo(PrefabThumbnailBadgeType.Particle));
        }

        [Test]
        public void VfxDetection_VisualEffectWithoutAsset_IsNotVfxPrefab()
        {
            GameObject root = new GameObject("VfxRoot");
            try
            {
                GameObject child = new GameObject("VfxChild");
                child.transform.SetParent(root.transform, false);
                child.AddComponent<UnityEngine.VFX.VisualEffect>();

                Assert.That(PrefabThumbnailDetection.IsVfxPrefab(root), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_VfxPrefab_ResolvesQueuedVfxRenderer()
        {
            string[] guids = AssetDatabase.FindAssets("t:VisualEffectAsset");
            if (guids.Length == 0)
                Assert.Ignore("No VFX Graph asset in this project.");

            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.VFX.VisualEffectAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            GameObject root = new GameObject("VfxRoot");
            try
            {
                GameObject child = new GameObject("VfxChild");
                child.transform.SetParent(root.transform, false);
                child.AddComponent<UnityEngine.VFX.VisualEffect>().visualEffectAsset = asset;

                IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                    root,
                    guid: "vfx-guid",
                    assetPath: "Assets/Vfx.prefab",
                    out PrefabThumbnailSupportInfo supportInfo);

                Assert.That(renderer, Is.TypeOf<VfxPrefabThumbnailRenderer>());
                Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.VfxPrefab));
                Assert.That(((IIncrementalPrefabThumbnailRenderer)renderer).RequiresEditorUpdates, Is.True,
                    "VFX Graph steps need engine frames, so modal batches must queue these.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RendererRegistry_VfxGraphAsset_ResolvesVfxRendererWithoutPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("t:VisualEffectAsset");
            if (guids.Length == 0)
                Assert.Ignore("No VFX Graph asset in this project.");

            string graphPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                null,
                guid: guids[0],
                assetPath: graphPath,
                out PrefabThumbnailSupportInfo supportInfo);

            Assert.That(renderer, Is.TypeOf<VfxPrefabThumbnailRenderer>());
            Assert.That(supportInfo.AssetKind, Is.EqualTo(PrefabThumbnailAssetKind.VfxPrefab));
        }

        [Test]
        public void RendererRegistry_MissingVfxGraphAsset_IsUnsupported()
        {
            IPrefabThumbnailRenderer renderer = PrefabThumbnailRendererRegistry.FindBestRenderer(
                null,
                guid: "missing-vfx-guid",
                assetPath: "Assets/Definitely/Not/A/Real/Graph.vfx",
                out PrefabThumbnailSupportInfo supportInfo);

            Assert.That(renderer, Is.Null);
            Assert.That(supportInfo.Supported, Is.False);
        }

        [Test]
        public void ThumbnailAssetPath_AcceptsPrefabsAndVfxGraphsOnly()
        {
            Assert.That(PrefabThumbnailDetection.IsThumbnailAssetPath("Assets/Fx/Hit.prefab"), Is.True);
            Assert.That(PrefabThumbnailDetection.IsThumbnailAssetPath("Assets/Fx/Hit.VFX"), Is.True);
            Assert.That(PrefabThumbnailDetection.IsThumbnailAssetPath("Assets/Fx/Hit.vfxoperator"), Is.False);
            Assert.That(PrefabThumbnailDetection.IsThumbnailAssetPath("Assets/Fx/Hit.mat"), Is.False);
            Assert.That(PrefabThumbnailDetection.IsThumbnailAssetPath(null), Is.False);
        }

        [Test]
        public void VfxPixels_ClearFrameHasNoVisiblePixels()
        {
            Color32 clear = new Color32(40, 40, 40, 255);
            Color32[] pixels = FilledPixels(16, 16, clear);

            Assert.That(ThumbnailPixelFraming.TryMeasureVisiblePixels(pixels, 16, 16, clear, null, out _, out _), Is.False);
        }

        [Test]
        public void VfxPixels_LitBlockReportsItsRect()
        {
            Color32 clear = new Color32(40, 40, 40, 255);
            Color32[] pixels = FilledPixels(16, 16, clear);
            for (int y = 4; y < 8; y++)
                for (int x = 2; x < 6; x++)
                    pixels[y * 16 + x] = new Color32(200, 60, 60, 255);

            Assert.That(ThumbnailPixelFraming.TryMeasureVisiblePixels(pixels, 16, 16, clear, null, out float score, out Rect rect), Is.True);
            Assert.That(score, Is.GreaterThan(0f));
            Assert.That(rect.xMin, Is.EqualTo(2f / 16f).Within(0.0001f));
            Assert.That(rect.yMin, Is.EqualTo(4f / 16f).Within(0.0001f));
            Assert.That(rect.xMax, Is.EqualTo(6f / 16f).Within(0.0001f));
            Assert.That(rect.yMax, Is.EqualTo(8f / 16f).Within(0.0001f));
        }

        [Test]
        public void VfxPixels_BaselineHidesStaticBackdrop()
        {
            // A distortion output drawing a flat backdrop must not count as the effect once it is the baseline.
            Color32 clear = new Color32(40, 40, 40, 255);
            Color32[] backdrop = FilledPixels(8, 8, new Color32(128, 128, 128, 255));

            Assert.That(ThumbnailPixelFraming.TryMeasureVisiblePixels(backdrop, 8, 8, clear, null, out _, out _), Is.True);
            Assert.That(ThumbnailPixelFraming.TryMeasureVisiblePixels(backdrop, 8, 8, clear, backdrop, out _, out _), Is.False);
        }

        [Test]
        public void VfxPixels_BlownOutFlashScoresBelowColoredFrame()
        {
            Color32 clear = new Color32(0, 0, 0, 255);
            Color32[] flash = FilledPixels(8, 8, new Color32(255, 255, 255, 255));
            Color32[] colored = FilledPixels(8, 8, new Color32(200, 80, 40, 255));

            ThumbnailPixelFraming.TryMeasureVisiblePixels(flash, 8, 8, clear, null, out float flashScore, out _);
            ThumbnailPixelFraming.TryMeasureVisiblePixels(colored, 8, 8, clear, null, out float coloredScore, out _);
            Assert.That(flashScore, Is.LessThan(coloredScore));
        }

        [Test]
        public void VfxPixels_EndsSettledNeedsSeveralEqualFrames()
        {
            var frames = new System.Collections.Generic.List<Color32[]>();
            for (int i = 0; i < 4; i++)
                frames.Add(FilledPixels(4, 4, new Color32(90, 90, 90, 255)));

            Assert.That(VfxPrefabThumbnailRenderer.EndsSettled(frames), Is.False, "Too few frames to call it settled.");

            frames.Add(FilledPixels(4, 4, new Color32(90, 90, 90, 255)));
            Assert.That(VfxPrefabThumbnailRenderer.EndsSettled(frames), Is.True);

            frames.Add(FilledPixels(4, 4, new Color32(160, 90, 90, 255)));
            Assert.That(VfxPrefabThumbnailRenderer.EndsSettled(frames), Is.False);
        }

        [Test]
        public void VfxPixels_TouchesEdgeOnlyAtFrameBorder()
        {
            Assert.That(ThumbnailPixelFraming.TouchesEdge(Rect.MinMaxRect(0.2f, 0.2f, 0.8f, 0.8f)), Is.False);
            Assert.That(ThumbnailPixelFraming.TouchesEdge(Rect.MinMaxRect(0f, 0.2f, 0.8f, 0.8f)), Is.True);
            Assert.That(ThumbnailPixelFraming.TouchesEdge(Rect.MinMaxRect(0.2f, 0.2f, 0.8f, 1f)), Is.True);
        }

        private static Color32[] FilledPixels(int width, int height, Color32 color)
        {
            Color32[] pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;

            return pixels;
        }

        #endregion

        // Lifecycle tests shut the shared service down; bring it back so the open editor keeps drawing thumbnails.
        private static void RestoreLiveThumbnailService()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
                PrefabThumbnailService.InitializeForEditMode();
        }

        private static Texture2D CreateFilledTexture(int width, int height, Color color)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = color;

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static void SeedPrivateDictionaryEntry(Type ownerType, string fieldName)
        {
            FieldInfo field = ownerType.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{ownerType.Name}.{fieldName} field was not found.");

            IDictionary dictionary = field.GetValue(null) as IDictionary;
            Assert.That(dictionary, Is.Not.Null, $"{ownerType.Name}.{fieldName} was not a dictionary.");
            dictionary.Clear();

            Type valueType = field.FieldType.GetGenericArguments()[1];
            dictionary["test"] = Activator.CreateInstance(valueType);
        }

        private static GameObject CreateImageChild(Transform parent, string name, Vector2 size, Vector2 anchoredPosition)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.sizeDelta = size;
            rectTransform.anchoredPosition = anchoredPosition;
            return gameObject;
        }
    }
}
