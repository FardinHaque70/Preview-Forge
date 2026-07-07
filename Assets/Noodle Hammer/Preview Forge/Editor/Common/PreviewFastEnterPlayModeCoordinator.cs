using UnityEditor;

namespace NoodleHammer.PreviewForge.Editor
{
	[InitializeOnLoad]
	internal static class PreviewFastEnterPlayModeCoordinator
	{
		private static bool s_initializedForEditMode;

		static PreviewFastEnterPlayModeCoordinator()
		{
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
			AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;

			if (!EditorApplication.isPlayingOrWillChangePlaymode)
				InitializeForEditMode();
			else if (EditorApplication.isPlaying)
				InitializeForPlayModeReadOnly();
		}

		private static void OnPlayModeStateChanged(PlayModeStateChange state)
		{
			switch (state)
			{
				case PlayModeStateChange.ExitingEditMode:
					PrepareForPlayModeTransition();
					break;
				case PlayModeStateChange.EnteredPlayMode:
					InitializeForPlayModeReadOnly();
					break;
				case PlayModeStateChange.EnteredEditMode:
					InitializeForEditMode();
					break;
			}
		}

		private static void OnBeforeAssemblyReload()
		{
			ShutdownForAssemblyReload();
		}

		private static void InitializeForEditMode()
		{
			if (s_initializedForEditMode)
				return;

			PreviewUpdateLoop.InitializeForEditMode();
			PreviewPropertyEditorCache.InitializeForEditMode();
			CustomPreviewAutoSelector.InitializeForEditMode();
			PreviewIntegrationController.InitializeForEditMode();
			PrefabThumbnailService.InitializeForEditMode();
			s_initializedForEditMode = true;
		}

		private static void InitializeForPlayModeReadOnly()
		{
			PrefabThumbnailService.InitializeForPlayModeReadOnly();
		}

		private static void PrepareForPlayModeTransition()
		{
			if (!s_initializedForEditMode)
				return;

			CustomPreviewAutoSelector.ShutdownForPlayModeTransition();
			PreviewIntegrationController.ShutdownForPlayModeTransition();
			PreviewPropertyEditorCache.ShutdownForPlayModeTransition();
			PrefabThumbnailService.EnterPlayModeReadOnly();
			ProjectSettingsUndoUtility.ShutdownForPlayModeTransition();
			ProjectSettingsAssetUtility.ShutdownForPlayModeTransition();

			ModelPrefabPreviewSession.ShutdownForPlayModeTransition();
			ParticlePrefabPreviewSession.ShutdownForPlayModeTransition();
			SpritePrefabPreviewSession.ShutdownForPlayModeTransition();
			PreviewBoundsVisualizer.ShutdownForPlayModeTransition();
			ModelColliderOverlayRenderer.ShutdownForPlayModeTransition();
			PreviewGridSystem.ShutdownForPlayModeTransition();
			PreviewHarmonyPatcher.Unpatch();
			PreviewSettings.ShutdownForPlayModeTransition();
			PrefabThumbnailSettings.ShutdownForPlayModeTransition();
			PreviewUpdateLoop.ShutdownForPlayModeTransition();
			s_initializedForEditMode = false;
		}

		private static void ShutdownForAssemblyReload()
		{
			if (!s_initializedForEditMode)
				return;

			CustomPreviewAutoSelector.ShutdownForPlayModeTransition();
			PreviewIntegrationController.ShutdownForPlayModeTransition();
			PreviewPropertyEditorCache.ShutdownForPlayModeTransition();
			PrefabThumbnailService.ShutdownForPlayModeTransition();
			ProjectSettingsUndoUtility.ShutdownForPlayModeTransition();
			ProjectSettingsAssetUtility.ShutdownForPlayModeTransition();

			ModelPrefabPreviewSession.ShutdownForPlayModeTransition();
			ParticlePrefabPreviewSession.ShutdownForPlayModeTransition();
			SpritePrefabPreviewSession.ShutdownForPlayModeTransition();
			PreviewBoundsVisualizer.ShutdownForPlayModeTransition();
			ModelColliderOverlayRenderer.ShutdownForPlayModeTransition();
			PreviewGridSystem.ShutdownForPlayModeTransition();
			PreviewHarmonyPatcher.Unpatch();
			PreviewSettings.ShutdownForPlayModeTransition();
			PrefabThumbnailSettings.ShutdownForPlayModeTransition();
			PreviewUpdateLoop.ShutdownForPlayModeTransition();
			s_initializedForEditMode = false;
		}
	}
}
