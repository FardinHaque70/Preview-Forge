using System;
using UnityEditor;
using UnityEngine;

namespace NoodleHammer.PreviewForge.Editor
{
	// Shared IMGUI building blocks so every Preview Forge Project Settings page has the same layout, spacing and controls.
	internal static class PreviewForgeSettingsGUI
	{
		internal const string RootSettingsPath = "Project/Preview Forge";
		internal const float ButtonHeight = 26f;
		private const float LabelWidth = 210f;
		private const float MinButtonWidth = 120f;
		private const float CardSpacing = 6f;
		private static readonly Color PrimaryButtonTint = new Color(0.45f, 0.70f, 1f, 1f);

		private static GUIStyle s_pageStyle;
		private static GUIStyle s_cardStyle;
		private static GUIStyle s_cardHeaderStyle;
		private static GUIStyle s_descriptionStyle;
		private static GUIStyle s_statValueStyle;

		#region Styles
		private static GUIStyle PageStyle => s_pageStyle ??= new GUIStyle
		{
			padding = new RectOffset(10, 10, 4, 10),
		};

		private static GUIStyle CardStyle => s_cardStyle ??= new GUIStyle(EditorStyles.helpBox)
		{
			padding = new RectOffset(10, 10, 6, 8),
		};

		private static GUIStyle CardHeaderStyle => s_cardHeaderStyle ??= new GUIStyle(EditorStyles.boldLabel)
		{
			fontSize = 12,
		};

		internal static GUIStyle DescriptionStyle => s_descriptionStyle ??= new GUIStyle(EditorStyles.wordWrappedMiniLabel)
		{
			richText = false,
		};

		private static GUIStyle StatValueStyle => s_statValueStyle ??= new GUIStyle(EditorStyles.label)
		{
			fontStyle = FontStyle.Bold,
		};
		#endregion

		#region Page Layout
		// Applies page margins and a consistent label column for the duration of a settings page draw.
		internal readonly struct PageScope : IDisposable
		{
			private readonly float _previousLabelWidth;

			internal PageScope(float labelWidth)
			{
				_previousLabelWidth = EditorGUIUtility.labelWidth;
				EditorGUIUtility.labelWidth = labelWidth;
				EditorGUILayout.BeginVertical(PageStyle);
			}

			public void Dispose()
			{
				EditorGUILayout.EndVertical();
				EditorGUIUtility.labelWidth = _previousLabelWidth;
			}
		}

		internal static PageScope Page() => new PageScope(LabelWidth);

		internal static void Description(string text)
		{
			EditorGUILayout.LabelField(text, DescriptionStyle);
		}

		// Tab selection is kept in SessionState so it survives script recompiles.
		internal static int Tabs(string sessionKey, string[] titles)
		{
			int current = Mathf.Clamp(SessionState.GetInt(sessionKey, 0), 0, titles.Length - 1);
			EditorGUILayout.Space(CardSpacing);
			int selected = GUILayout.Toolbar(current, titles, GUILayout.Height(24f));
			if (selected != current)
			{
				SessionState.SetInt(sessionKey, selected);
				GUI.FocusControl(null);
			}

			return selected;
		}

		// Prominent on/off row used for each system's master switch.
		internal static void MasterToggle(SerializedProperty property, string label, string tooltip)
		{
			using (new EditorGUILayout.HorizontalScope(CardStyle))
			{
				Rect rect = EditorGUILayout.GetControlRect(false, 20f);
				bool value = EditorGUI.ToggleLeft(rect, new GUIContent(label, tooltip), property.boolValue, CardHeaderStyle);
				if (value != property.boolValue)
					property.boolValue = value;
			}
		}

		internal static void Card(string title, Action drawBody, string description = null)
		{
			EditorGUILayout.Space(CardSpacing);
			using (new EditorGUILayout.VerticalScope(CardStyle))
			{
				EditorGUILayout.LabelField(title, CardHeaderStyle);
				if (!string.IsNullOrEmpty(description))
					Description(description);

				EditorGUILayout.Space(2f);
				drawBody?.Invoke();
			}
		}

		// Card whose header holds the enable toggle; the body collapses and greys out when the feature is off.
		internal static void ToggleFoldoutCard(string sessionKey, SerializedProperty enabledProperty, string title, string tooltip, Action drawBody)
		{
			EditorGUILayout.Space(CardSpacing);
			using (new EditorGUILayout.VerticalScope(CardStyle))
			{
				bool expanded = SessionState.GetBool(sessionKey, true);
				Rect rect = EditorGUILayout.GetControlRect(false, 20f);
				Rect foldoutRect = new Rect(rect.x, rect.y, 14f, rect.height);
				Rect toggleRect = new Rect(rect.x + 14f, rect.y, rect.width - 14f, rect.height);

				bool newExpanded = EditorGUI.Foldout(foldoutRect, expanded, GUIContent.none, true);
				if (newExpanded != expanded)
					SessionState.SetBool(sessionKey, newExpanded);

				bool enabled = EditorGUI.ToggleLeft(toggleRect, new GUIContent(title, tooltip), enabledProperty.boolValue, CardHeaderStyle);
				if (enabled != enabledProperty.boolValue)
					enabledProperty.boolValue = enabled;

				if (!newExpanded)
					return;

				EditorGUILayout.Space(2f);
				using (new EditorGUI.DisabledScope(!enabled))
				using (new EditorGUI.IndentLevelScope())
					drawBody?.Invoke();
			}
		}

		// Collapsible group for rarely changed settings inside a card.
		internal static void AdvancedFoldout(string sessionKey, Action drawBody)
		{
			bool expanded = SessionState.GetBool(sessionKey, false);
			bool newExpanded = EditorGUILayout.Foldout(expanded, "Advanced", true);
			if (newExpanded != expanded)
				SessionState.SetBool(sessionKey, newExpanded);

			if (!newExpanded)
				return;

			using (new EditorGUI.IndentLevelScope())
				drawBody?.Invoke();
		}
		#endregion

		#region Buttons
		internal static bool Button(string text, string tooltip = null, string iconName = null, bool primary = false, float minWidth = MinButtonWidth)
		{
			GUIContent content = new GUIContent(text, tooltip);
			if (!string.IsNullOrEmpty(iconName))
			{
				Texture icon = EditorGUIUtility.IconContent(iconName).image;
				if (icon != null)
					content.image = icon;
			}

			float width = Mathf.Max(minWidth, GUI.skin.button.CalcSize(content).x + 20f);
			Color previousTint = GUI.backgroundColor;
			if (primary)
				GUI.backgroundColor = PrimaryButtonTint;

			bool clicked = GUILayout.Button(content, GUILayout.Height(primary ? ButtonHeight + 4f : ButtonHeight), GUILayout.Width(width));
			GUI.backgroundColor = previousTint;
			return clicked;
		}

		// Right-aligned "Reset to Defaults…" row placed at the end of a page.
		internal static bool ResetFooter(string tooltip)
		{
			EditorGUILayout.Space(10f);
			using (new EditorGUILayout.HorizontalScope())
			{
				GUILayout.FlexibleSpace();
				return Button("Reset to Defaults…", tooltip);
			}
		}

		internal static void OpenPageLink(string label, string settingsPath)
		{
			if (Button(label, $"Open {settingsPath.Replace("Project/", string.Empty)}", minWidth: 150f))
				SettingsService.OpenProjectSettings(settingsPath);
		}
		#endregion

		#region Stats
		internal static void StatRow(string labelA, string valueA, string labelB, string valueB)
		{
			using (new EditorGUILayout.HorizontalScope())
			{
				EditorGUILayout.LabelField(labelA, GUILayout.Width(90f));
				EditorGUILayout.LabelField(valueA, StatValueStyle, GUILayout.MinWidth(120f));
				EditorGUILayout.LabelField(labelB, GUILayout.Width(60f));
				EditorGUILayout.LabelField(valueB, StatValueStyle, GUILayout.MinWidth(40f));
				GUILayout.FlexibleSpace();
			}
		}
		#endregion

		#region Property Controls
		internal static void Toggle(SerializedProperty property, string label, string tooltip)
		{
			bool value = EditorGUILayout.Toggle(new GUIContent(label, tooltip), property.boolValue);
			if (value != property.boolValue)
				property.boolValue = value;
		}

		internal static void IconToggle(SerializedProperty property, string label, string tooltip, params string[] iconNames)
		{
			GUIContent iconContent = PreviewToolbarControls.GetIconContent(string.Empty, tooltip, iconNames);
			GUIContent content = iconContent != null && iconContent.image != null
				? new GUIContent(" " + label, iconContent.image, tooltip)
				: new GUIContent(label, tooltip);

			Vector2 previousIconSize = EditorGUIUtility.GetIconSize();
			EditorGUIUtility.SetIconSize(new Vector2(16f, 16f));
			bool value = EditorGUILayout.ToggleLeft(content, property.boolValue, GUILayout.Height(20f));
			EditorGUIUtility.SetIconSize(previousIconSize);
			if (value != property.boolValue)
				property.boolValue = value;
		}

		internal static void Slider(SerializedProperty property, string label, string tooltip, float min, float max)
		{
			float value = EditorGUILayout.Slider(new GUIContent(label, tooltip), property.floatValue, min, max);
			if (!Mathf.Approximately(value, property.floatValue))
				property.floatValue = value;
		}

		// Older settings files may hold 0 for fields added later; show the default instead of the clamped minimum.
		internal static void SliderWithFallback(SerializedProperty property, string label, string tooltip, float min, float max, float defaultValue)
		{
			float current = property.floatValue <= 0f ? defaultValue : property.floatValue;
			float value = EditorGUILayout.Slider(new GUIContent(label, tooltip), current, min, max);
			if (!Mathf.Approximately(value, property.floatValue))
				property.floatValue = value;
		}

		internal static void IntSlider(SerializedProperty property, string label, string tooltip, int min, int max)
		{
			int value = EditorGUILayout.IntSlider(new GUIContent(label, tooltip), property.intValue, min, max);
			if (value != property.intValue)
				property.intValue = value;
		}

		internal static void ColorField(SerializedProperty property, string label, string tooltip, bool hdr = false)
		{
			Color value = EditorGUILayout.ColorField(new GUIContent(label, tooltip), property.colorValue, true, !hdr, hdr);
			if (value != property.colorValue)
				property.colorValue = value;
		}

		// Falls back to the default when the stored value is not a defined member, e.g. after an enum entry was removed.
		internal static void EnumPopup<TEnum>(SerializedProperty property, string label, string tooltip, TEnum fallback) where TEnum : Enum
		{
			if (!Enum.IsDefined(typeof(TEnum), property.intValue))
				property.intValue = Convert.ToInt32(fallback);

			Enum current = (Enum) Enum.ToObject(typeof(TEnum), property.intValue);
			int value = Convert.ToInt32(EditorGUILayout.EnumPopup(new GUIContent(label, tooltip), current));
			if (value != property.intValue)
				property.intValue = value;
		}

		// Light directions are stored as (yaw, pitch); two labelled sliders read better than a bare X/Y field.
		internal static void YawPitch(SerializedProperty property, string tooltip)
		{
			Vector2 current = property.vector2Value;
			float yaw = EditorGUILayout.Slider(new GUIContent("Yaw", tooltip), Mathf.Repeat(current.x + 180f, 360f) - 180f, -180f, 180f);
			float pitch = EditorGUILayout.Slider(new GUIContent("Pitch", tooltip), Mathf.Clamp(current.y, -90f, 90f), -90f, 90f);
			Vector2 value = new Vector2(yaw, pitch);
			if (!Mathf.Approximately(value.x, Mathf.Repeat(current.x + 180f, 360f) - 180f) || !Mathf.Approximately(value.y, Mathf.Clamp(current.y, -90f, 90f)))
				property.vector2Value = value;
		}
		#endregion
	}
}
