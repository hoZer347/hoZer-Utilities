using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;
using ObjectField = UnityEditor.Search.ObjectField;


namespace hoZer
{
	/// <summary>An object field whose picker lists only the .txt files under the folder of the declared <see cref="TypedTextAsset"/>.</summary>
	[CustomPropertyDrawer(typeof(TypedTextAssetFieldAttribute))]
	sealed public class TypedTextAssetDrawer : PropertyDrawer
	{
		internal const string TextQuery = "p: t:TextAsset ext:txt";

		public override void OnGUI(
			Rect position,
			SerializedProperty property,
			GUIContent label)
		{
			Type kind = ((TypedTextAssetFieldAttribute)attribute).Kind;

			label = EditorGUI.BeginProperty(position, label, property);
			ObjectField.DoObjectField(
				position,
				property,
				typeof(TextAsset),
				label,
				SearchService.CreateContext(Query(kind)));
			EditorGUI.EndProperty();
		}

		static internal string Query(Type kind)
		{
			TextAssetFolderAttribute folder = kind.GetCustomAttribute<TextAssetFolderAttribute>();

			return folder == null
				? TextQuery
				: $"{TextQuery} dir:\"{folder.Folder}\"";
		}
	};
};
