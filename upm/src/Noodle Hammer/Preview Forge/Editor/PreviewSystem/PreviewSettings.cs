using System;
using UnityEditor;
using UnityEngine;
// Stores preview configuration and renders the settings UI that controls particle and model preview behavior in the editor.

namespace NoodleHammer.PreviewForge.Editor
{
	internal enum PreviewMatcapPreset
	{
		Matcap01 = 0,
		Matcap02 = 1,
		Matcap03 = 2,
	}
	internal static class PreviewSettings
	{
		public const bool D_Active = true;
		public const bool D_Enabled = true;
		public const int D_RefreshFps = 45;
		public const int MinRefreshFps = 15;
		public const int MaxRefreshFps = 60;
		public const float D_OrbitSmoothing = 35f;
		public const float MinOrbitSmoothing = 1f;
		public const float MaxOrbitSmoothing = 50f;
		public const float D_ZoomSmoothing = 35f;
		public const float MinZoomSmoothing = 1f;
		public const float MaxZoomSmoothing = 50f;
		public const float D_PanSmoothing = 20f;
		public const float MinPanSmoothing = 1f;
		public const float MaxPanSmoothing = 20f;
		public const float D_MotionPadding = 0f;
		public const float MinMotionPadding = 0f;
		public const float MaxMotionPadding = 3f;
		public const float D_MotionRadius = 3f;
		public const float MinMotionRadius = 0.1f;
		public const float MaxMotionRadius = 50f;
		public const float D_MotionSpeed = 30f;
		public const float MinMotionSpeed = 0.1f;
		public const float MaxMotionSpeed = 200f;
		public static readonly Color D_BackgroundColor = new Color(0.11f, 0.11f, 0.11f, 1f);
		public const PreviewToolbarColorPreset D_ToolbarColorPreset = PreviewToolbarColorPreset.Cobalt;
		public const float D_ToolbarHeight = 35f;
		public const float MinToolbarHeight = 16f;
		public const float MaxToolbarHeight = 40f;
		public const bool D_ModelPreviewActive = true;
		public const bool D_SpritePrefabPreviewActive = true;
		public const bool D_ModelImporterPreviewActive = true;
			public const bool D_ModelDefaultTurntableEnabled = true;
			public const bool D_ShowStatsEnabled = true;
			public const bool D_SharedBoundsRulerDefaultEnabled = false;
			public const bool D_ModelDefaultLightRotationGizmosEnabled = true;
			public const bool D_ModelDefaultSkyboxEnabled = true;
			public const bool D_SharedGridDefaultEnabled = true;
			public const bool D_SharedGridAxisTextDefaultEnabled = true;
				public const float D_SharedGridHalfSize = 6f;
				public const float D_SharedGridStep = 0.5f;
				public const float D_SharedGridAlpha = 0.15f;
				public const float D_SharedGridFadeStartBoundsScale = 1f;
				public const float D_SharedGridFadeStartBoundsPadding = 7.16f;
				public const PreviewGridStyle D_SharedGridStyle = PreviewGridStyle.Stylized;
				public const float MinSharedGridHalfSize = 0.5f;
				public const float MaxSharedGridHalfSize = 200f;
				public const float MinSharedGridStep = 0.05f;
				public const float MaxSharedGridStep = 5f;
				public const float MinSharedGridAlpha = 0f;
				public const float MaxSharedGridAlpha = 1f;
				public const float MinSharedGridFadeStartBoundsScale = 1f;
				public const float MaxSharedGridFadeStartBoundsScale = 3f;
				public const float MinSharedGridFadeStartBoundsPadding = 0f;
				public const float MaxSharedGridFadeStartBoundsPadding = 50f;
			public const Cubemap D_ModelSkyboxCubemap = null;
			public const PreviewMatcapPreset D_ModelMatcapPreset = PreviewMatcapPreset.Matcap01;
			public const Cubemap D_ModelReflectionCubemap = null;
			public static readonly Color D_ModelAmbientLightColor = new Color(0.6132076f, 0.6045301f, 0.6045301f, 1f);
			public const bool D_ModelSunLightEnabled = true;
		public static readonly Color D_ModelSunLightColor = new Color(1f, 0.9604328f, 0.8915094f, 1f);
		public const float D_ModelSunLightIntensity = 1f;
		public const float D_ModelSunLightShadowStrength = 1f;
		public static readonly Vector2 D_ModelSunLightRotation = new Vector2(145f, 35f);
		public const bool D_ModelKeyLightEnabled = true;
		public const float D_ModelKeyLightIntensity = 0.8f;
		public static readonly Vector2 D_ModelKeyLightRotation = new Vector2(35f, 35f);
		public const bool D_ModelFillLightEnabled = false;
		public const float D_ModelFillLightIntensity = 0.3f;
		public static readonly Vector2 D_ModelFillLightRotation = new Vector2(200f, -30f);
		public const bool D_ModelRimLightEnabled = false;
		public const float D_ModelRimLightIntensity = 0.5f;
		public static readonly Vector2 D_ModelRimLightRotation = new Vector2(160f, 0f);
		public static readonly Color D_ModelRimLightColor = Color.white;
		public const float MinModelLightIntensity = 0f;
		public const float MaxModelLightIntensity = 8f;
		public const float MinModelShadowStrength = 0f;
		public const float MaxModelShadowStrength = 1f;
		public const bool D_EnableDiagnostics = false;

		public static event Action SettingsChanged;

		private static PreviewSettingsStorage Storage => PreviewSettingsStorage.instance;

		public static bool Enabled => Storage.enabled;
		public static bool Active => Enabled;
		public static bool ParticlePrefabPreviewActive => Enabled && Storage.active;
		public static bool AnyPrefabCustomPreviewActive => ParticlePrefabPreviewActive || ModelPreviewActive || SpritePrefabPreviewActive;
		public static bool Autoplay => true;
		public static int RefreshFps => Mathf.Clamp(Storage.refreshFps, MinRefreshFps, MaxRefreshFps);

		public static float OrbitSmoothing => Storage.orbitSmoothing <= 0f
			? D_OrbitSmoothing
			: Mathf.Clamp(Storage.orbitSmoothing, MinOrbitSmoothing, MaxOrbitSmoothing);

		public static float ZoomSmoothing => Storage.zoomSmoothing <= 0f
			? D_ZoomSmoothing
			: Mathf.Clamp(Storage.zoomSmoothing, MinZoomSmoothing, MaxZoomSmoothing);

		public static float PanSmoothing => Storage.panSmoothing <= 0f
			? D_PanSmoothing
			: Mathf.Clamp(Storage.panSmoothing, MinPanSmoothing, MaxPanSmoothing);

		public static float MotionPadding => Mathf.Clamp(Storage.motionPadding, MinMotionPadding, MaxMotionPadding);
		public static float MotionRadius => Mathf.Clamp(Storage.motionRadius, MinMotionRadius, MaxMotionRadius);
		public static float MotionSpeed => Mathf.Clamp(Storage.motionSpeed, MinMotionSpeed, MaxMotionSpeed);

			public static Color BackgroundColor => Storage.backgroundColor;
			public static PreviewToolbarColorPreset ToolbarColorPreset => Enum.IsDefined(typeof(PreviewToolbarColorPreset), Storage.toolbarColorPreset)
				? Storage.toolbarColorPreset
				: D_ToolbarColorPreset;
			public static float ToolbarHeight => Storage.toolbarHeight <= 0f
				? D_ToolbarHeight
				: Mathf.Clamp(Storage.toolbarHeight, MinToolbarHeight, MaxToolbarHeight);
			public static bool ModelPreviewActive => Enabled && Storage.modelPreviewActive;
			public static bool SpritePrefabPreviewActive => Enabled && Storage.spritePrefabPreviewActive;
			public static bool ThreeDAssetPreviewActive => Enabled && Storage.modelImporterPreviewActive;
			public static bool ModelImporterPreviewActive => ThreeDAssetPreviewActive;
			public static bool ModelDefaultTurntableEnabled => Storage.modelDefaultTurntableEnabled;
			public static bool ShowStatsEnabled => Storage.showStatsEnabled;
			public static bool SharedBoundsRulerDefaultEnabled => Storage.sharedBoundsRulerDefaultEnabled;
			public static bool ModelDefaultLightRotationGizmosEnabled => Storage.modelDefaultLightRotationGizmosEnabled;
			public static bool ModelDefaultSkyboxEnabled => Storage.modelDefaultSkyboxEnabled;
			public static bool SharedGridDefaultEnabled => Storage.sharedGridDefaultEnabled;
			public static bool SharedGridAxisTextDefaultEnabled => Storage.sharedGridAxisTextDefaultEnabled;
				public static float SharedGridHalfSize => Mathf.Clamp(Storage.sharedGridHalfSize, MinSharedGridHalfSize, MaxSharedGridHalfSize);
				public static float SharedGridStep => Mathf.Clamp(Storage.sharedGridStep, MinSharedGridStep, MaxSharedGridStep);
				public static float SharedGridAlpha => Mathf.Clamp(Storage.sharedGridAlpha, MinSharedGridAlpha, MaxSharedGridAlpha);
				public static float SharedGridFadeStartBoundsScale => Mathf.Clamp(Storage.sharedGridFadeStartBoundsScale, MinSharedGridFadeStartBoundsScale, MaxSharedGridFadeStartBoundsScale);
				public static float SharedGridFadeStartBoundsPadding => Mathf.Clamp(Storage.sharedGridFadeStartBoundsPadding, MinSharedGridFadeStartBoundsPadding, MaxSharedGridFadeStartBoundsPadding);
				public static PreviewGridStyle SharedGridStyle => Enum.IsDefined(typeof(PreviewGridStyle), Storage.sharedGridStyle)
					? Storage.sharedGridStyle
					: D_SharedGridStyle;
			public static PreviewGridProfile SharedGridProfile => new PreviewGridProfile(
				SharedGridDefaultEnabled,
				SharedGridHalfSize,
				SharedGridStep,
				SharedGridAlpha,
				SharedGridStyle);
			public static Cubemap ModelSkyboxCubemap => Storage.modelSkyboxCubemap;

			public static Material ModelSkyboxMaterial
			{
				get
				{
					Cubemap resolvedCubemap = Storage.modelSkyboxCubemap ?? PreviewSkyboxAssets.GetDefaultSkyboxCubemap();
					return Storage.modelSkyboxMaterial != null
						? Storage.modelSkyboxMaterial
						: PreviewSkyboxAssets.GetDefaultSkyboxMaterialForCubemap(resolvedCubemap);
				}
			}

			public static Cubemap ModelReflectionCubemap
			{
				get
				{
					return Storage.modelReflectionCubemap;
				}
			}

			public static PreviewMatcapPreset ModelMatcapPreset => Enum.IsDefined(typeof(PreviewMatcapPreset), Storage.modelMatcapPreset)
				? Storage.modelMatcapPreset
				: D_ModelMatcapPreset;

			public static Texture2D ModelMatcapTexture => PreviewMatcapAssets.GetTexture(ModelMatcapPreset);

			public static Color ModelAmbientLightColor => Storage.modelAmbientLightColor;
			public static bool ModelSunLightEnabled => Storage.modelSunLightEnabled;
			public static Color ModelSunLightColor => Storage.modelSunLightColor;
		public static float ModelSunLightIntensity => Mathf.Clamp(Storage.modelSunLightIntensity, MinModelLightIntensity, MaxModelLightIntensity);
		public static float ModelSunLightShadowStrength => Mathf.Clamp(Storage.modelSunLightShadowStrength, MinModelShadowStrength, MaxModelShadowStrength);
		public static Vector2 ModelSunLightRotation => Storage.modelSunLightRotation;
		public static bool ModelKeyLightEnabled => Storage.modelKeyLightEnabled;
		public static float ModelKeyLightIntensity => Mathf.Clamp(Storage.modelKeyLightIntensity, MinModelLightIntensity, MaxModelLightIntensity);
		public static Vector2 ModelKeyLightRotation => Storage.modelKeyLightRotation;
		public static bool ModelFillLightEnabled => Storage.modelFillLightEnabled;
		public static float ModelFillLightIntensity => Mathf.Clamp(Storage.modelFillLightIntensity, MinModelLightIntensity, MaxModelLightIntensity);
		public static Vector2 ModelFillLightRotation => Storage.modelFillLightRotation;
		public static bool ModelRimLightEnabled => Storage.modelRimLightEnabled;
		public static float ModelRimLightIntensity => Mathf.Clamp(Storage.modelRimLightIntensity, MinModelLightIntensity, MaxModelLightIntensity);
		public static Vector2 ModelRimLightRotation => Storage.modelRimLightRotation;
		public static Color ModelRimLightColor => Storage.modelRimLightColor;
		public static bool EnableDiagnostics => Storage.enableDiagnostics;

		internal static float ClampModelLightIntensityForTests(float value)
		{
			return Mathf.Clamp(value, MinModelLightIntensity, MaxModelLightIntensity);
		}

		internal static void NotifyChanged()
		{
			SettingsChanged?.Invoke();
		}

		internal static void ShutdownForPlayModeTransition()
		{
			SettingsChanged = null;
			PreviewSkyboxAssets.ShutdownForPlayModeTransition();
		}

		}

	internal static class PreviewSettingsProvider
	{
		internal const string SettingsPath = PreviewForgeSettingsGUI.RootSettingsPath + "/Prefab Preview";
		private const string SessionKeyPrefix = "NoodleHammer.PreviewForge.PreviewSettings.";

		#region Tab Navigation
		private enum SettingsTab
		{
			General = 0,
			Lighting = 1,
			Viewport = 2,
		}

		private static readonly string[] MainTabTitles =
		{
			"General",
			"Lighting",
			"Viewport",
		};
		#endregion

		private static Vector2 SettingsScroll;
		private static readonly string[] ParticlePreviewSystemIcons = { "d_ParticleSystem Icon", "ParticleSystem Icon" };
		private static readonly string[] PrefabPreviewSystemIcons = { "d_Prefab Icon", "Prefab Icon" };
		private static readonly string[] SpritePrefabPreviewSystemIcons = { "d_SpriteRenderer Icon", "SpriteRenderer Icon" };
		private static readonly string[] ModelImporterPreviewSystemIcons = { "d_Mesh Icon", "Mesh Icon" };

		#region Serialized Property Names
		internal const string EnabledPropertyName = "enabled";
		private const string ActivePropertyName = "active";
		private const string RefreshFpsPropertyName = "refreshFps";
		private const string OrbitSmoothingPropertyName = "orbitSmoothing";
		private const string ZoomSmoothingPropertyName = "zoomSmoothing";
		private const string PanSmoothingPropertyName = "panSmoothing";
		private const string BackgroundColorPropertyName = "backgroundColor";
		private const string ToolbarColorPresetPropertyName = "toolbarColorPreset";
		private const string ToolbarHeightPropertyName = "toolbarHeight";
		private const string ModelPreviewActivePropertyName = "modelPreviewActive";
		private const string SpritePrefabPreviewActivePropertyName = "spritePrefabPreviewActive";
		private const string ModelImporterPreviewActivePropertyName = "modelImporterPreviewActive";
		private const string ModelDefaultTurntableEnabledPropertyName = "modelDefaultTurntableEnabled";
		private const string ShowStatsEnabledPropertyName = "showStatsEnabled";
		private const string SharedBoundsRulerDefaultEnabledPropertyName = "sharedBoundsRulerDefaultEnabled";
		private const string ModelDefaultLightRotationGizmosEnabledPropertyName = "modelDefaultLightRotationGizmosEnabled";
		private const string ModelDefaultSkyboxEnabledPropertyName = "modelDefaultSkyboxEnabled";
		private const string SharedGridDefaultEnabledPropertyName = "sharedGridDefaultEnabled";
		private const string SharedGridAxisTextDefaultEnabledPropertyName = "sharedGridAxisTextDefaultEnabled";
		private const string SharedGridStylePropertyName = "sharedGridStyle";
		private const string SharedGridHalfSizePropertyName = "sharedGridHalfSize";
		private const string SharedGridStepPropertyName = "sharedGridStep";
		private const string SharedGridAlphaPropertyName = "sharedGridAlpha";
		private const string SharedGridFadeStartBoundsScalePropertyName = "sharedGridFadeStartBoundsScale";
		private const string SharedGridFadeStartBoundsPaddingPropertyName = "sharedGridFadeStartBoundsPadding";
		private const string ModelSkyboxMaterialPropertyName = "modelSkyboxMaterial";
		private const string ModelMatcapPresetPropertyName = "modelMatcapPreset";
		private const string ModelAmbientLightColorPropertyName = "modelAmbientLightColor";
		private const string ModelSunLightEnabledPropertyName = "modelSunLightEnabled";
		private const string ModelSunLightColorPropertyName = "modelSunLightColor";
		private const string ModelSunLightIntensityPropertyName = "modelSunLightIntensity";
		private const string ModelSunLightShadowStrengthPropertyName = "modelSunLightShadowStrength";
		private const string ModelSunLightRotationPropertyName = "modelSunLightRotation";
		private const string ModelKeyLightEnabledPropertyName = "modelKeyLightEnabled";
		private const string ModelKeyLightIntensityPropertyName = "modelKeyLightIntensity";
		private const string ModelKeyLightRotationPropertyName = "modelKeyLightRotation";
		private const string ModelFillLightEnabledPropertyName = "modelFillLightEnabled";
		private const string ModelFillLightIntensityPropertyName = "modelFillLightIntensity";
		private const string ModelFillLightRotationPropertyName = "modelFillLightRotation";
		private const string ModelRimLightEnabledPropertyName = "modelRimLightEnabled";
		private const string ModelRimLightIntensityPropertyName = "modelRimLightIntensity";
		private const string ModelRimLightRotationPropertyName = "modelRimLightRotation";
		private const string ModelRimLightColorPropertyName = "modelRimLightColor";
		internal const string EnableDiagnosticsPropertyName = "enableDiagnostics";
		#endregion

		[SettingsProvider]
		public static SettingsProvider CreateProvider()
		{
			return new SettingsProvider(SettingsPath, SettingsScope.Project)
			{
				label = "Prefab Preview",
				guiHandler = _ => DrawGui(),
				keywords = new System.Collections.Generic.HashSet<string>
				{
					"particle",
					"model",
					"sprite",
					"preview",
					"prefab",
					"lighting",
					"skybox",
					"matcap",
					"grid",
					"turntable",
					"toolbar",
				},
			};
		}

		internal static void OpenSettings()
		{
			SettingsService.OpenProjectSettings(SettingsPath);
		}

		#region Main GUI
		private static void DrawGui()
		{
			PreviewSettingsStorage storage = PreviewSettingsStorage.instance;
			SerializedObject serializedObject = ProjectSettingsUndoUtility.CreateSerializedObject(storage, () => SaveAndNotify(storage));

			SettingsScroll = EditorGUILayout.BeginScrollView(SettingsScroll, false, false);
			using (PreviewForgeSettingsGUI.Page())
			{
				SerializedProperty enabledProperty = serializedObject.FindProperty(EnabledPropertyName);
				PreviewForgeSettingsGUI.MasterToggle(enabledProperty, "Enable Inspector Previews", "Turn all Preview Forge Inspector previews on or off for this project.");

				using (new EditorGUI.DisabledScope(!enabledProperty.boolValue))
				{
					SettingsTab selectedTab = (SettingsTab) PreviewForgeSettingsGUI.Tabs(SessionKeyPrefix + "Tab", MainTabTitles);
					switch (selectedTab)
					{
						case SettingsTab.Lighting:
							DrawLightingTab(serializedObject);
							break;
						case SettingsTab.Viewport:
							DrawViewportTab(serializedObject);
							break;
						default:
							DrawGeneralTab(serializedObject);
							break;
					}
				}

				if (PreviewForgeSettingsGUI.ResetFooter("Reset all Prefab Preview settings to their default values."))
					ConfirmAndReset(storage);
			}

			EditorGUILayout.EndScrollView();
			ProjectSettingsUndoUtility.ApplyModifiedProperties(serializedObject);
		}
		#endregion

		#region Tab Content
		private static void DrawGeneralTab(SerializedObject serializedObject)
		{
			PreviewForgeSettingsGUI.Card("Use Preview Forge For", () =>
			{
				PreviewForgeSettingsGUI.IconToggle(
					serializedObject.FindProperty(ActivePropertyName),
					"Particle Prefabs",
					"Replace the Inspector preview of particle system prefabs.",
					ParticlePreviewSystemIcons);
				PreviewForgeSettingsGUI.IconToggle(
					serializedObject.FindProperty(ModelPreviewActivePropertyName),
					"Mesh Prefabs",
					"Replace the Inspector preview of prefabs that use Mesh or Skinned Mesh renderers.",
					PrefabPreviewSystemIcons);
				PreviewForgeSettingsGUI.IconToggle(
					serializedObject.FindProperty(SpritePrefabPreviewActivePropertyName),
					"Sprite Prefabs",
					"Replace the Inspector preview of sprite-based world-space prefabs.",
					SpritePrefabPreviewSystemIcons);
				PreviewForgeSettingsGUI.IconToggle(
					serializedObject.FindProperty(ModelImporterPreviewActivePropertyName),
					"3D Model Files (FBX, Blend, …)",
					"Replace the Inspector preview of imported 3D model files while the importer's Model tab is open.",
					ModelImporterPreviewSystemIcons);
			}, "Choose which asset types get the Preview Forge Inspector preview. Unchecked types use Unity's default preview.");

			PreviewForgeSettingsGUI.Card("Playback", () =>
			{
				PreviewForgeSettingsGUI.IntSlider(serializedObject.FindProperty(RefreshFpsPropertyName), "Preview FPS", "How often a visible preview redraws. Lower values use less editor time.", PreviewSettings.MinRefreshFps, PreviewSettings.MaxRefreshFps);
			});

			PreviewForgeSettingsGUI.Card("Camera Controls", () =>
			{
				PreviewForgeSettingsGUI.SliderWithFallback(serializedObject.FindProperty(OrbitSmoothingPropertyName), "Orbit Smoothing", "How softly the camera follows orbit drags. Higher values feel smoother.", PreviewSettings.MinOrbitSmoothing, PreviewSettings.MaxOrbitSmoothing, PreviewSettings.D_OrbitSmoothing);
				PreviewForgeSettingsGUI.SliderWithFallback(serializedObject.FindProperty(ZoomSmoothingPropertyName), "Zoom Smoothing", "How softly the camera follows zoom input. Higher values feel smoother.", PreviewSettings.MinZoomSmoothing, PreviewSettings.MaxZoomSmoothing, PreviewSettings.D_ZoomSmoothing);
				PreviewForgeSettingsGUI.SliderWithFallback(serializedObject.FindProperty(PanSmoothingPropertyName), "Pan Smoothing", "How softly the camera follows pan drags. Higher values feel smoother.", PreviewSettings.MinPanSmoothing, PreviewSettings.MaxPanSmoothing, PreviewSettings.D_PanSmoothing);
			});

			PreviewForgeSettingsGUI.Card("Toolbar", () =>
			{
				PreviewForgeSettingsGUI.EnumPopup(serializedObject.FindProperty(ToolbarColorPresetPropertyName), "Accent Color", "Highlight color for active toolbar buttons.", PreviewSettings.D_ToolbarColorPreset);
				PreviewForgeSettingsGUI.SliderWithFallback(serializedObject.FindProperty(ToolbarHeightPropertyName), "Height", "Height of the preview toolbar. Buttons and the timeline scale with it.", PreviewSettings.MinToolbarHeight, PreviewSettings.MaxToolbarHeight, PreviewSettings.D_ToolbarHeight);
			});
		}

		private static void DrawLightingTab(SerializedObject serializedObject)
		{
			PreviewForgeSettingsGUI.Card("Environment", () =>
			{
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(ModelDefaultSkyboxEnabledPropertyName), "Show Skybox by Default", "Whether the Skybox toolbar toggle starts on when a preview opens.");
				DrawSkyboxMaterialField(serializedObject.FindProperty(ModelSkyboxMaterialPropertyName));
				PreviewForgeSettingsGUI.ColorField(serializedObject.FindProperty(ModelAmbientLightColorPropertyName), "Ambient Light", "Ambient light color (HDR) shared by model and particle previews when lighting is on.", hdr: true);
				EditorGUILayout.Space(4f);
				DrawMatcapPresetSelector(serializedObject.FindProperty(ModelMatcapPresetPropertyName), "Matcap Style", "Texture used by the Matcap view mode in model previews.");
			});

			PreviewForgeSettingsGUI.Card("Lights", () =>
			{
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(ModelDefaultLightRotationGizmosEnabledPropertyName), "Show Light Gizmos by Default", "Whether light rotation gizmos start visible when a model preview opens.");
			}, "Directional lights used by model previews. Rotation is yaw and pitch in degrees.");

			PreviewForgeSettingsGUI.ToggleFoldoutCard(SessionKeyPrefix + "Sun", serializedObject.FindProperty(ModelSunLightEnabledPropertyName), "Sun Light", "Main directional light. The only light that casts shadows.", () =>
			{
				PreviewForgeSettingsGUI.ColorField(serializedObject.FindProperty(ModelSunLightColorPropertyName), "Color", "Sun light color.");
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(ModelSunLightIntensityPropertyName), "Intensity", "Sun light intensity.", PreviewSettings.MinModelLightIntensity, PreviewSettings.MaxModelLightIntensity);
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(ModelSunLightShadowStrengthPropertyName), "Shadow Strength", "How dark sun shadows appear.", PreviewSettings.MinModelShadowStrength, PreviewSettings.MaxModelShadowStrength);
				PreviewForgeSettingsGUI.YawPitch(serializedObject.FindProperty(ModelSunLightRotationPropertyName), "Sun light direction in degrees.");
			});

			PreviewForgeSettingsGUI.ToggleFoldoutCard(SessionKeyPrefix + "Key", serializedObject.FindProperty(ModelKeyLightEnabledPropertyName), "Key Light", "Secondary light that adds shape from another angle.", () =>
			{
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(ModelKeyLightIntensityPropertyName), "Intensity", "Key light intensity.", PreviewSettings.MinModelLightIntensity, PreviewSettings.MaxModelLightIntensity);
				PreviewForgeSettingsGUI.YawPitch(serializedObject.FindProperty(ModelKeyLightRotationPropertyName), "Key light direction in degrees.");
			});

			PreviewForgeSettingsGUI.ToggleFoldoutCard(SessionKeyPrefix + "Fill", serializedObject.FindProperty(ModelFillLightEnabledPropertyName), "Fill Light", "Soft light that lifts dark areas.", () =>
			{
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(ModelFillLightIntensityPropertyName), "Intensity", "Fill light intensity.", PreviewSettings.MinModelLightIntensity, PreviewSettings.MaxModelLightIntensity);
				PreviewForgeSettingsGUI.YawPitch(serializedObject.FindProperty(ModelFillLightRotationPropertyName), "Fill light direction in degrees.");
			});

			PreviewForgeSettingsGUI.ToggleFoldoutCard(SessionKeyPrefix + "Rim", serializedObject.FindProperty(ModelRimLightEnabledPropertyName), "Rim Light", "Back light that outlines the silhouette.", () =>
			{
				PreviewForgeSettingsGUI.ColorField(serializedObject.FindProperty(ModelRimLightColorPropertyName), "Color", "Rim light color.");
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(ModelRimLightIntensityPropertyName), "Intensity", "Rim light intensity.", PreviewSettings.MinModelLightIntensity, PreviewSettings.MaxModelLightIntensity);
				PreviewForgeSettingsGUI.YawPitch(serializedObject.FindProperty(ModelRimLightRotationPropertyName), "Rim light direction in degrees.");
			});
		}

		private static void DrawViewportTab(SerializedObject serializedObject)
		{
			PreviewForgeSettingsGUI.Card("Background", () =>
			{
				PreviewForgeSettingsGUI.ColorField(serializedObject.FindProperty(BackgroundColorPropertyName), "Background Color", "Color behind the preview when the skybox is off.");
			});

			PreviewForgeSettingsGUI.Card("Default Overlays", () =>
			{
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(ModelDefaultTurntableEnabledPropertyName), "Turntable", "Start model previews slowly rotating.");
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(ShowStatsEnabledPropertyName), "Stats", "Show the stats overlay in model, sprite and particle previews.");
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(SharedBoundsRulerDefaultEnabledPropertyName), "Bounds Ruler", "Show the bounds ruler in model and sprite previews.");
			}, "What is switched on when a preview first opens. You can still toggle each one from the preview toolbar.");

			PreviewForgeSettingsGUI.Card("Grid", () =>
			{
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(SharedGridDefaultEnabledPropertyName), "Show Grid by Default", "Whether the grid starts visible in model and particle previews.");
				PreviewForgeSettingsGUI.Toggle(serializedObject.FindProperty(SharedGridAxisTextDefaultEnabledPropertyName), "Show Axis Labels by Default", "Whether the +X / -X / +Z / -Z labels start visible on the 3D grid.");
				PreviewForgeSettingsGUI.EnumPopup(serializedObject.FindProperty(SharedGridStylePropertyName), "Style", "Visual style of the preview grid.", PreviewSettings.D_SharedGridStyle);
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(SharedGridHalfSizePropertyName), "Size", "Distance from the grid center to its edge, in world units.", PreviewSettings.MinSharedGridHalfSize, PreviewSettings.MaxSharedGridHalfSize);
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(SharedGridStepPropertyName), "Line Spacing", "Distance between grid lines, in world units.", PreviewSettings.MinSharedGridStep, PreviewSettings.MaxSharedGridStep);
				PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(SharedGridAlphaPropertyName), "Opacity", "Opacity of the grid lines.", PreviewSettings.MinSharedGridAlpha, PreviewSettings.MaxSharedGridAlpha);
				PreviewForgeSettingsGUI.AdvancedFoldout(SessionKeyPrefix + "GridAdvanced", () =>
				{
					PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(SharedGridFadeStartBoundsScalePropertyName), "Fade Start Scale", "Multiplier on the object's bounds radius where the grid starts fading. Values above 1 start the fade outside the object.", PreviewSettings.MinSharedGridFadeStartBoundsScale, PreviewSettings.MaxSharedGridFadeStartBoundsScale);
					PreviewForgeSettingsGUI.Slider(serializedObject.FindProperty(SharedGridFadeStartBoundsPaddingPropertyName), "Fade Start Padding", "Extra world-space distance added before the grid starts fading.", PreviewSettings.MinSharedGridFadeStartBoundsPadding, PreviewSettings.MaxSharedGridFadeStartBoundsPadding);
				});
			});
		}
		#endregion

		#region UI Helpers
		private static void DrawSkyboxMaterialField(SerializedProperty property)
		{
			// Show the bundled default material when none is assigned so the field never looks empty.
			Material displayedMaterial = property.objectReferenceValue as Material;
			if (displayedMaterial == null)
				displayedMaterial = PreviewSkyboxAssets.TryLoadDefaultSkyboxMaterial();

			UnityEngine.Object selectedMaterial = EditorGUILayout.ObjectField(
				new GUIContent("Skybox Material", "Skybox material used when the Skybox toolbar toggle is on."),
				displayedMaterial,
				typeof(Material),
				false);
			if (selectedMaterial != displayedMaterial)
				property.objectReferenceValue = selectedMaterial;
		}

		private static void DrawMatcapPresetSelector(SerializedProperty property, string label, string tooltip)
		{
			PreviewMatcapPreset currentPreset = Enum.IsDefined(typeof(PreviewMatcapPreset), property.intValue)
				? (PreviewMatcapPreset) property.intValue
				: PreviewSettings.D_ModelMatcapPreset;

			using (new EditorGUILayout.HorizontalScope())
			{
				EditorGUILayout.PrefixLabel(new GUIContent(label, tooltip));
				for (int i = 0; i < PreviewMatcapAssets.PresetCount; i++)
				{
					PreviewMatcapPreset preset = (PreviewMatcapPreset) i;
					Texture2D texture = PreviewMatcapAssets.GetTexture(preset);
					GUIContent content = texture != null
						? new GUIContent(texture, $"Matcap {i + 1}")
						: new GUIContent($"M{i + 1}", $"Matcap {i + 1}");

					bool isSelected = currentPreset == preset;
					if (GUILayout.Toggle(isSelected, content, "Button", GUILayout.Height(56f), GUILayout.Width(56f)) && !isSelected)
						property.intValue = i;
				}

				GUILayout.FlexibleSpace();
			}
		}

		internal static void ConfirmAndReset(PreviewSettingsStorage storage)
		{
			if (!EditorUtility.DisplayDialog(
				    "Reset Prefab Preview Settings",
				    "Reset all Prefab Preview settings to their default values? You can undo this.",
				    "Reset",
				    "Cancel"))
				return;

			ProjectSettingsUndoUtility.ResetToDefaultsWithUndo(
				storage,
				"Reset Prefab Preview Settings",
				storage.ResetToDefaults,
				() => SaveAndNotify(storage));
			GUI.FocusControl(null);
			GUIUtility.ExitGUI();
		}

		internal static void SaveAndNotify(PreviewSettingsStorage storage)
		{
			storage.SaveStorage();
			PreviewSettings.NotifyChanged();
		}
		#endregion
	}

	internal static class PreviewSkyboxAssets
	{
		private const string SkyboxFolderPath = "Editor/Common/PreviewAssets/Skybox";
		private const string DefaultSkyboxGuid = "83fb20c8d36eb4afe9b376da509dc0d6";
		private const string DefaultReflectionGuid = "e628e60fedd134eae92c45e351f5f566";
		private const string DefaultSkyboxMaterialPath = SkyboxFolderPath + "/PreviewSkybox.mat";
		private static readonly int SkyboxTextureId = Shader.PropertyToID("_Tex");
		private static Material s_generatedSkyboxMaterial;
		private static ulong s_generatedSkyboxSourceCubemapId;
		private static bool s_generatedMaterialCleanupRegistered;

		internal static Cubemap GetDefaultSkyboxCubemap()
		{
			string assetPath = AssetDatabase.GUIDToAssetPath(DefaultSkyboxGuid);
			if (string.IsNullOrEmpty(assetPath))
				return null;

			return AssetDatabase.LoadAssetAtPath<Cubemap>(assetPath);
		}

		internal static Cubemap GetDefaultReflectionCubemap()
		{
			string assetPath = AssetDatabase.GUIDToAssetPath(DefaultReflectionGuid);
			if (string.IsNullOrEmpty(assetPath))
				return null;

			return AssetDatabase.LoadAssetAtPath<Cubemap>(assetPath);
		}

		internal static Material GetDefaultSkyboxMaterial()
		{
			return GetDefaultSkyboxMaterialForCubemap(GetDefaultSkyboxCubemap());
		}

		internal static Material TryLoadDefaultSkyboxMaterial()
		{
			return PreviewInstallLayout.LoadFirstAssetAtRelativePath<Material>(DefaultSkyboxMaterialPath);
		}

		internal static Material GetDefaultSkyboxMaterialForCubemap(Cubemap cubemap)
		{
			Cubemap resolvedCubemap = cubemap != null ? cubemap : GetDefaultSkyboxCubemap();
			Material defaultMaterial = TryLoadDefaultSkyboxMaterial();
			if (resolvedCubemap == null)
				return defaultMaterial;

			if (defaultMaterial != null && defaultMaterial.GetTexture("_Tex") == resolvedCubemap)
				return defaultMaterial;

			ulong sourceCubemapId = PreviewForgeEditorCompatibility.GetObjectId(resolvedCubemap);
			if (s_generatedSkyboxMaterial != null && s_generatedSkyboxSourceCubemapId == sourceCubemapId)
				return s_generatedSkyboxMaterial;

			if (s_generatedSkyboxMaterial != null)
				UnityEngine.Object.DestroyImmediate(s_generatedSkyboxMaterial);

			EnsureGeneratedMaterialCleanupCallbacks();
			s_generatedSkyboxMaterial = CreateGeneratedSkyboxMaterial(defaultMaterial);
			if (s_generatedSkyboxMaterial == null)
				return null;

			s_generatedSkyboxMaterial.name = "PreviewSkybox (Generated)";
			s_generatedSkyboxMaterial.hideFlags = HideFlags.HideAndDontSave;
			s_generatedSkyboxMaterial.SetTexture(SkyboxTextureId, resolvedCubemap);
			s_generatedSkyboxSourceCubemapId = sourceCubemapId;
			return s_generatedSkyboxMaterial;
		}

		private static Material CreateGeneratedSkyboxMaterial(Material defaultMaterial)
		{
			if (defaultMaterial != null)
				return new Material(defaultMaterial);

			Shader shader = Shader.Find("Skybox/Cubemap");
			if (shader == null)
				return null;

			return new Material(shader);
		}

		internal static void EnsureGeneratedMaterialCleanupCallbacks()
		{
			if (s_generatedMaterialCleanupRegistered)
				return;

			s_generatedMaterialCleanupRegistered = true;
			AssemblyReloadEvents.beforeAssemblyReload += DisposeGeneratedMaterials;
			EditorApplication.quitting += DisposeGeneratedMaterials;
		}

		private static void DisposeGeneratedMaterials()
		{
			if (s_generatedMaterialCleanupRegistered)
			{
				AssemblyReloadEvents.beforeAssemblyReload -= DisposeGeneratedMaterials;
				EditorApplication.quitting -= DisposeGeneratedMaterials;
				s_generatedMaterialCleanupRegistered = false;
			}

			if (s_generatedSkyboxMaterial != null)
			{
				UnityEngine.Object.DestroyImmediate(s_generatedSkyboxMaterial);
				s_generatedSkyboxMaterial = null;
			}

			s_generatedSkyboxSourceCubemapId = 0;
			PreviewMatcapAssets.DisposeGeneratedMaterialCache();
		}

		internal static void ShutdownForPlayModeTransition()
		{
			DisposeGeneratedMaterials();
		}
	}

	internal static class PreviewMatcapAssets
	{
		private const string VisualModesFolderPath = "Editor/Common/PreviewAssets/VisualModes";
		private const string DefaultMatcapMaterialPath = VisualModesFolderPath + "/PrefabPreviewMatcap.mat";
		private const string MatcapTexturePropertyName = "_MatcapTex";
		private static readonly string[] MatcapTexturePaths =
		{
			VisualModesFolderPath + "/Matcap_01.png",
			VisualModesFolderPath + "/Matcap_02.png",
			VisualModesFolderPath + "/Matcap_03.png",
		};
		private static Material s_generatedMatcapMaterial;
		private static ulong s_generatedMatcapTextureId;
		internal static int PresetCount => MatcapTexturePaths.Length;

		internal static Texture2D GetDefaultMatcapTexture()
		{
			return GetTexture(PreviewSettings.D_ModelMatcapPreset);
		}

		internal static Texture2D GetTexture(PreviewMatcapPreset preset)
		{
			int index = Mathf.Clamp((int) preset, 0, MatcapTexturePaths.Length - 1);
			Texture2D texture = PreviewInstallLayout.LoadFirstAssetAtRelativePath<Texture2D>(MatcapTexturePaths[index]);
			if (texture != null)
				return texture;

			for (int i = 0; i < MatcapTexturePaths.Length; i++)
			{
				texture = PreviewInstallLayout.LoadFirstAssetAtRelativePath<Texture2D>(MatcapTexturePaths[i]);
				if (texture != null)
					return texture;
			}

			return null;
		}

		internal static Material GetConfiguredMatcapMaterial()
		{
			Material defaultMaterial = PreviewInstallLayout.LoadFirstAssetAtRelativePath<Material>(DefaultMatcapMaterialPath);
			Texture2D resolvedTexture = PreviewSettings.ModelMatcapTexture;
			if (resolvedTexture == null)
			{
				if (defaultMaterial != null && defaultMaterial.GetTexture(MatcapTexturePropertyName) != null)
					return defaultMaterial;

				return null;
			}

			if (defaultMaterial != null && defaultMaterial.GetTexture(MatcapTexturePropertyName) == resolvedTexture)
				return defaultMaterial;

			ulong sourceTextureId = PreviewForgeEditorCompatibility.GetObjectId(resolvedTexture);
			if (s_generatedMatcapMaterial != null && s_generatedMatcapTextureId == sourceTextureId)
				return s_generatedMatcapMaterial;

			if (s_generatedMatcapMaterial != null)
				UnityEngine.Object.DestroyImmediate(s_generatedMatcapMaterial);

			PreviewSkyboxAssets.EnsureGeneratedMaterialCleanupCallbacks();
			if (defaultMaterial != null)
			{
				s_generatedMatcapMaterial = new Material(defaultMaterial);
			}
			else
			{
				Shader shader = Shader.Find("Hidden/PrefabPreview/Matcap");
				if (shader == null)
					return null;

				s_generatedMatcapMaterial = new Material(shader);
			}

			s_generatedMatcapMaterial.name = "PrefabPreviewMatcap (Generated)";
			s_generatedMatcapMaterial.hideFlags = HideFlags.HideAndDontSave;
			s_generatedMatcapMaterial.SetTexture(MatcapTexturePropertyName, resolvedTexture);
			s_generatedMatcapTextureId = sourceTextureId;
			return s_generatedMatcapMaterial;
		}

		internal static void DisposeGeneratedMaterialCache()
		{
			if (s_generatedMatcapMaterial != null)
			{
				UnityEngine.Object.DestroyImmediate(s_generatedMatcapMaterial);
				s_generatedMatcapMaterial = null;
			}

			s_generatedMatcapTextureId = 0;
		}
	}
}
