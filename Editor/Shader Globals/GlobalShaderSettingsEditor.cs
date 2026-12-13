using UnityEditor;
using UnityEngine;


namespace hoZer
{
	[CustomEditor(typeof(GlobalShaderSettings))]
	sealed class GlobalShaderSettingsEditor : Editor
	{
		const string SourcesField    = "m_sources";
		const string GlobalsField    = "m_globals";
		const string NameField       = "m_name";
		const string TypeField       = "m_type";
		const string ComponentsField = "m_components";
		const string ValueField      = "m_value";
		const string DefaultField    = "m_default";

		const string NoSourcesMessage = "Add a shader include (.cginc or .hlsl) above. Every global uniform it declares appears here, with its initialiser as the default.";
		const string ResetLabel       = "R";
		const string ResetTooltip     = "Reset to the include's default";
		const float  ResetWidth       = 22f;

		const int VectorTwo   = 2;
		const int VectorThree = 3;

		public override void OnInspectorGUI()
		{
			serializedObject.Update();

			SerializedProperty sources = serializedObject.FindProperty(SourcesField);

			EditorGUI.BeginChangeCheck();
			EditorGUILayout.PropertyField(sources, true);

			if (EditorGUI.EndChangeCheck())
			{
				serializedObject.ApplyModifiedProperties();
				GlobalShaderSettingsSync.Refresh((GlobalShaderSettings)target);
				serializedObject.Update();
			};

			if (sources.arraySize == 0)
				EditorGUILayout.HelpBox(NoSourcesMessage, MessageType.Info);

			SerializedProperty globals = serializedObject.FindProperty(GlobalsField);

			for (int i = 0; i < globals.arraySize; i++)
				DrawGlobal(globals.GetArrayElementAtIndex(i));

			serializedObject.ApplyModifiedProperties();
		}

		static void DrawGlobal(SerializedProperty global)
		{
			string             name         = global.FindPropertyRelative(NameField).stringValue;
			ShaderGlobalType   type         = (ShaderGlobalType)global.FindPropertyRelative(TypeField).enumValueIndex;
			int                components   = global.FindPropertyRelative(ComponentsField).intValue;
			SerializedProperty valueProp    = global.FindPropertyRelative(ValueField);
			Vector4            defaultValue = global.FindPropertyRelative(DefaultField).vector4Value;
			Vector4            value        = valueProp.vector4Value;
			GUIContent         label        = new(ObjectNames.NicifyVariableName(name), name);

			EditorGUILayout.BeginHorizontal();

			EditorGUI.BeginChangeCheck();

			Vector4 edited = Field(label, type, components, value);

			if (EditorGUI.EndChangeCheck())
				valueProp.vector4Value = edited;

			if (value != defaultValue)
			{
				if (GUILayout.Button(new GUIContent(ResetLabel, ResetTooltip), GUILayout.Width(ResetWidth)))
					valueProp.vector4Value = defaultValue;
			}
			else
				GUILayout.Space(ResetWidth + EditorStyles.miniButton.margin.left);

			EditorGUILayout.EndHorizontal();
		}

		static Vector4 Field(
			GUIContent label,
			ShaderGlobalType type,
			int components,
			Vector4 value)
		{
			switch (type)
			{
				case ShaderGlobalType.Float:
					value.x = EditorGUILayout.FloatField(label, value.x);
					break;

				case ShaderGlobalType.Integer:
					value.x = EditorGUILayout.IntField(label, Mathf.RoundToInt(value.x));
					break;

				default:
					value = components switch
					{
						VectorTwo   => (Vector4)EditorGUILayout.Vector2Field(label, value),
						VectorThree => (Vector4)EditorGUILayout.Vector3Field(label, value),
						_           => EditorGUILayout.Vector4Field(label, value),
					};
					break;
			};

			return value;
		}
	};
};
