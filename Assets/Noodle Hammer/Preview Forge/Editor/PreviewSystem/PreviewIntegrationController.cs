using UnityEditor;

namespace NoodleHammer.PreviewForge.Editor
{
	[InitializeOnLoad]
	internal static class PreviewIntegrationController
	{
		private static bool s_applyRetryQueued;
		private static bool s_initialized;

		static PreviewIntegrationController()
		{
			if (!EditorApplication.isPlayingOrWillChangePlaymode)
				InitializeForEditMode();
		}

		internal static void InitializeForEditMode()
		{
			if (s_initialized)
				return;

			AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
			AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
			PreviewSettings.SettingsChanged -= OnSettingsChanged;
			PreviewSettings.SettingsChanged += OnSettingsChanged;
			s_initialized = true;
			ApplyBuiltInFallbackIfNeeded();
		}

		private static void OnBeforeAssemblyReload()
		{
			AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
			ShutdownForPlayModeTransition();
		}

		internal static void ShutdownForPlayModeTransition()
		{
			AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
			PreviewSettings.SettingsChanged -= OnSettingsChanged;
			PreviewHarmonyPatcher.Unpatch();
			s_applyRetryQueued = false;
			s_initialized = false;
		}

		private static void OnSettingsChanged()
		{
			if (!PreviewSettings.AnyPrefabCustomPreviewActive)
			{
				PreviewHarmonyPatcher.Unpatch();
				return;
			}

			ApplyBuiltInFallbackIfNeeded();
		}

		private static void ApplyBuiltInFallbackIfNeeded()
		{
			if (!PreviewSettings.AnyPrefabCustomPreviewActive)
				return;

			if (PreviewEditorTransitionGuard.IsUnsafeTransition())
			{
				QueueApplyRetry();
				return;
			}

			PreviewHarmonyPatcher.TryApplyBuiltInPreviewFallback();
		}

		private static void QueueApplyRetry()
		{
			if (s_applyRetryQueued)
				return;

			s_applyRetryQueued = true;
			EditorApplication.delayCall += RetryApplyBuiltInFallback;
		}

		private static void RetryApplyBuiltInFallback()
		{
			if (!s_initialized)
				return;

			s_applyRetryQueued = false;
			ApplyBuiltInFallbackIfNeeded();
		}
	}
}
