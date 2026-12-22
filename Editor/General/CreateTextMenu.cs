using UnityEditor;
using UnityEngine;


namespace hoZer
{
	/// <summary>Adds the "Create > Text" entry: an empty .txt in the selected Project folder, named in place like Unity's own entries.</summary>
	static public class CreateTextMenu
	{
		public const string MenuPath    = "Assets/Create/Text";
		public const string DefaultName = "New Text.txt";

		const int    Priority = 21;
		const string IconName = "TextAsset Icon";

		[MenuItem(MenuPath, false, Priority)]
		static void CreateText()
		{
			Texture2D icon = EditorGUIUtility.IconContent(IconName).image as Texture2D;

			ProjectWindowUtil.CreateAssetWithContent(DefaultName, string.Empty, icon);
		}
	};
};
