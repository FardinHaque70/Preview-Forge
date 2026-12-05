using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NoodleHammer.PreviewForge.Editor
{
	// Landing page for Project Settings > Preview Forge: master switches for both systems, troubleshooting and links.
	internal static class PreviewForgeSettingsProvider
	{
		private const string DocumentationUrl = "https://github.com/FardinHaque70/Preview-Forge/tree/main/upm/src";
		private const string ChangelogUrl = "https://github.com/FardinHaque70/Preview-Forge/blob/main/upm/src/CHANGELOG.md";
		private const string AssetStoreUrl = "https://assetstore.unity.com/packages/slug/370342";

		private static Vector2 SettingsScroll;
		private static string s_packageVersion;

		[SettingsProvider]
		public static SettingsProvider CreateProvider()
		{
			return new SettingsProvider(PreviewForgeSettingsGUI.RootSettingsPath, SettingsScope.Project)
			{
				label = "Preview Forge",
				guiHandler = _ => DrawGui(),
				keywords = new HashSet<string>
				{
					"preview forge",
					"thumbnail",
					"preview",
					"prefab",
					"diagnostics",
				},
			};
		}

		#region Main GUI
		private static void DrawGui()
		{
			PreviewSettingsStorage previewStorage = PreviewSettingsStorage.instance;
			PrefabThumbnailSettingsStorage thumbnailStorage = PrefabThumbnailSettingsStorage.instance;
			SerializedObject previewObject = ProjectSettingsUndoUtility.CreateSerializedObject(previewStorage, () => PreviewSettingsProvider.SaveAndNotify(previewStorage));
			SerializedObject thumbnailObject = ProjectSettingsUndoUtility.CreateSerializedObject(thumbnailStorage, () => PrefabThumbnailSettingsProvider.SaveAndNotify(thumbnailStorage));

			SettingsScroll = EditorGUILayout.BeginScrollView(SettingsScroll, false, false);
			using (PreviewForgeSettingsGUI.Page())
			{
				PreviewForgeSettingsGUI.Description(BuildIntro());

				PreviewForgeSettingsGUI.Card("Inspector Previews", () =>
				{
					PreviewForgeSettingsGUI.Toggle(previewObject.FindProperty(PreviewSettingsProvider.EnabledPropertyName), "Enabled", "Turn all Preview Forge Inspector previews on or off for this project.");
					EditorGUILayout.Space(2f);
					PreviewForgeSettingsGUI.OpenPageLink("Open Prefab Preview Settings", PreviewSettingsProvider.SettingsPath);
				}, "Interactive previews for particle, mesh and sprite prefabs and imported 3D models, with lighting, grid and playback controls.");

				PreviewForgeSettingsGUI.Card("Project Window Thumbnails", () =>
				{
					PreviewForgeSettingsGUI.Toggle(thumbnailObject.FindProperty(nameof(PrefabThumbnailSettingsStorage.enabled)), "Enabled", "Turn Preview Forge thumbnails on or off for this project.");
					EditorGUILayout.Space(2f);
					PreviewForgeSettingsGUI.OpenPageLink("Open Prefab Thumbnail Settings", PrefabThumbnailSettingsProvider.SettingsPath);
				}, "Rendered thumbnails for particle, VFX Graph and UI prefabs in the Project window.");

				PreviewForgeSettingsGUI.Card("Troubleshooting", () =>
				{
					PreviewForgeSettingsGUI.Toggle(previewObject.FindProperty(PreviewSettingsProvider.EnableDiagnosticsPropertyName), "Log Diagnostics", "Write preview lifecycle details to the Console. Turn on when reporting an issue.");
					EditorGUILayout.Space(2f);
					using (new EditorGUILayout.HorizontalScope())
					{
						if (PreviewForgeSettingsGUI.Button("Reset Prefab Preview…", "Reset all Prefab Preview settings to their default values."))
							PreviewSettingsProvider.ConfirmAndReset(previewStorage);
						if (PreviewForgeSettingsGUI.Button("Reset Prefab Thumbnails…", "Reset all Prefab Thumbnail settings to their default values."))
							PrefabThumbnailSettingsProvider.ConfirmAndReset(thumbnailStorage);
						GUILayout.FlexibleSpace();
					}
				}, "If another tool also replaces Inspector previews, turn Inspector Previews off above to check which one is responsible.");

				PreviewForgeSettingsGUI.Card("Help", () =>
				{
					using (new EditorGUILayout.HorizontalScope())
					{
						if (PreviewForgeSettingsGUI.Button("Documentation", "Open the Preview Forge documentation in your browser.", "_Help"))
							Application.OpenURL(DocumentationUrl);
						if (PreviewForgeSettingsGUI.Button("Changelog", "Open the Preview Forge changelog in your browser."))
							Application.OpenURL(ChangelogUrl);
						if (PreviewForgeSettingsGUI.Button("Asset Store Page", "Open Preview Forge on the Unity Asset Store."))
							Application.OpenURL(AssetStoreUrl);
						GUILayout.FlexibleSpace();
					}
				});
			}

			EditorGUILayout.EndScrollView();
			ProjectSettingsUndoUtility.ApplyModifiedProperties(previewObject);
			ProjectSettingsUndoUtility.ApplyModifiedProperties(thumbnailObject);
		}
		#endregion

		#region Helpers
		private static string BuildIntro()
		{
			const string intro = "Thumbnails and custom Inspector previews for prefabs and 3D assets. All settings are saved per project.";
			string version = GetPackageVersion();
			return string.IsNullOrEmpty(version) ? intro : $"Version {version}. {intro}";
		}

		// The version is only known when installed as a UPM package; Asset Store installs live under Assets/.
		private static string GetPackageVersion()
		{
			if (s_packageVersion == null)
			{
				UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PreviewForgeSettingsProvider).Assembly);
				s_packageVersion = info != null ? info.version : string.Empty;
			}

			return s_packageVersion;
		}
		#endregion
	}
}
