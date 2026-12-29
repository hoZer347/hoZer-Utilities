using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Carries an edited .txt into the typed copies scripts already hold.</summary>
	sealed class TypedTextAssetRefresh : AssetPostprocessor
	{
		static void OnPostprocessAllAssets(
			string[] imported,
			string[] deleted,
			string[] moved,
			string[] movedFrom)
		{
			foreach (string path in imported)
				Refresh(path);

			foreach (string path in moved)
				Refresh(path);
		}

		static void Refresh(string path)
		{
			if (AssetDatabase.GetMainAssetTypeAtPath(path) != typeof(TextAsset))
				return;

			TextAsset source = AssetDatabase.LoadAssetAtPath<TextAsset>(path);

			if (source == null)
				return;

			foreach (TypedTextAsset copy in TypedTextAssets.CopiesOf(source))
				if (copy != null)
					EditorUtility.CopySerialized(source, copy);
		}
	};
};
