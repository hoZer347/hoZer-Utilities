using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Reflection;
using UnityEngine;
using UnityEditor;


namespace hoZer
{
	[CustomPropertyDrawer(typeof(AttributeBase), true)]
	public class AttributeDrawer : PropertyDrawer
	{
		public override void OnGUI(
			Rect position,
			SerializedProperty property,
			GUIContent label)
		{
			float labelWidth = EditorGUIUtility.labelWidth;
			const float foldoutWidth = 16f;
			const float spacing = 4f;
			const float valueWidth = 50f;

			Rect labelRect   = new Rect(position.x, position.y, labelWidth, position.height);
			Rect fieldRect   = new Rect(position.x + labelWidth - 10, position.y, position.width - labelWidth - foldoutWidth - spacing - valueWidth - spacing, position.height);
			Rect valueRect   = new Rect(fieldRect.xMax + spacing, position.y, valueWidth, position.height);
			Rect foldoutRect = new Rect(position.x + position.width - foldoutWidth, position.y, foldoutWidth, position.height);

			SerializedProperty baseProp = property.FindPropertyRelative("base");

			EditorGUI.LabelField(labelRect, label);

			if (baseProp != null)
			{
				EditorGUI.showMixedValue = baseProp.hasMultipleDifferentValues;
				EditorGUI.BeginChangeCheck();
				EditorGUI.PropertyField(fieldRect, baseProp, GUIContent.none, true);

				if (EditorGUI.EndChangeCheck())
				{
					baseProp.serializedObject.ApplyModifiedProperties();

					// The inspector writes the serialized field directly, which never goes
					// near SetBase, so without this the cached value stands and the change
					// has no effect on anything reading Value. Typing a new attack speed into
					// a running fight did nothing at all.
					(GetTargetObjectOfProperty(property) as AttributeBase)?.Invalidate();
				}

				EditorGUI.showMixedValue = false;
			}
			else EditorGUI.LabelField(fieldRect, "base", "Field not found");

			object targetObject = GetTargetObjectOfProperty(property);
			if (targetObject is AttributeBase attribute)
				EditorGUI.LabelField(valueRect, "= " + attribute.GetValueString(), EditorStyles.boldLabel);

			property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, GUIContent.none);

			if (property.isExpanded)
			{
				EditorGUI.indentLevel++;

				Type[] genericArgs  = GetTargetObjectOfProperty(property)?.GetType().GetGenericArguments();
				Type valueType      = genericArgs?.Length > 0 ? genericArgs[0] : null;
				Type modifierFilter = valueType != null ? typeof(Modifier<>).MakeGenericType(valueType) : null;

				var modProp = property.FindPropertyRelative("modifiers");
				var trgProp = property.FindPropertyRelative("triggers");

				DrawSerializedReferenceList(modProp, property);
				DrawSerializedReferenceList(trgProp, property);

				EditorGUILayout.BeginHorizontal();
				DrawAddButton<Modifier>(modProp, property, "Add Modifier", modifierFilter);
				DrawAddButton<AttributeTrigger>(trgProp, property, "Add Trigger");
				EditorGUILayout.EndHorizontal();

				EditorGUI.indentLevel--;
			}
		}

		static void DrawSerializedReferenceList(
			SerializedProperty prop,
			SerializedProperty attrProp)
		{
			if (prop == null) return;

			for (int i = 0; i < prop.arraySize; i++)
			{
				var element = prop.GetArrayElementAtIndex(i);
				string label = element.managedReferenceValue?.GetType().Name ?? "null";

				EditorGUILayout.BeginHorizontal();
				element.isExpanded = EditorGUILayout.Foldout(element.isExpanded, label, true);
				if (GUILayout.Button("-", GUILayout.Width(20)))
				{
					prop.DeleteArrayElementAtIndex(i);
					prop.serializedObject.ApplyModifiedProperties();
					(GetTargetObjectOfProperty(attrProp) as AttributeBase)?.Invalidate();
					EditorGUILayout.EndHorizontal();
					break;
				}
				EditorGUILayout.EndHorizontal();

				if (element.isExpanded)
				{
					EditorGUI.indentLevel++;
					var iter = element.Copy();
					var end  = element.GetEndProperty();
					if (iter.NextVisible(true))
						do
						{
							if (SerializedProperty.EqualContents(iter, end)) break;
							EditorGUI.BeginChangeCheck();
							EditorGUILayout.PropertyField(iter, true);
							if (EditorGUI.EndChangeCheck())
							{
								prop.serializedObject.ApplyModifiedProperties();
								(GetTargetObjectOfProperty(attrProp) as AttributeBase)?.Invalidate();
							}
						}
						while (iter.NextVisible(false));
					EditorGUI.indentLevel--;
				}
			}
		}

		static void DrawAddButton<_BaseType>(
			SerializedProperty prop,
			SerializedProperty attrProp,
			string addLabel,
			Type typeFilter = null)
		{
			if (GUILayout.Button(addLabel, EditorStyles.miniButton, GUILayout.ExpandWidth(false)))
			{
				var menu = new GenericMenu();
				foreach (var type in TypeCache.GetTypesDerivedFrom<_BaseType>())
				{
					if (type.IsAbstract
					    || type.Namespace?.Contains("Tests") == true) continue;
					if (typeFilter != null
					    && !typeFilter.IsAssignableFrom(type)) continue;
					var captured = type;
					menu.AddItem(
						new GUIContent(captured.Name),
						false,
						() =>
						{
							prop.arraySize++;
							prop.GetArrayElementAtIndex(prop.arraySize - 1)
								.managedReferenceValue = FormatterServices.GetUninitializedObject(captured);
							prop.serializedObject.ApplyModifiedProperties();
						});
				}
				menu.ShowAsContext();
			}
		}

		static object GetTargetObjectOfProperty(SerializedProperty prop)
		{
			if (prop == null) return null;

			string path = prop.propertyPath.Replace(".Array.data[", "[");
			object obj = prop.serializedObject.targetObject;

			foreach (string element in path.Split('.'))
			{
				if (element.Contains("["))
				{
					string elementName = element.Substring(0, element.IndexOf("["));
					int index = Convert.ToInt32(element.Substring(element.IndexOf("[")).Replace("[", "").Replace("]", ""));
					obj = GetFieldValue(obj, elementName, index);
				}
				else obj = GetFieldValue(obj, element);
			}

			return obj;
		}

		static object GetFieldValue(
			object source,
			string name)
		{
			if (source == null) return null;
			Type type = source.GetType();

			while (type != null)
			{
				FieldInfo f = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
				if (f != null) return f.GetValue(source);
				type = type.BaseType;
			}
			return null;
		}

		static object GetFieldValue(
			object source,
			string name,
			int index)
		{
			IEnumerable<object> enumerable = GetFieldValue(source, name) as IEnumerable<object>;
			if (enumerable == null) return null;

			using (IEnumerator<object> enm = enumerable.GetEnumerator())
			{
				for (int i = 0; i <= index; i++)
					if (!enm.MoveNext()) return null;
				return enm.Current;
			}
		}
	};
};
