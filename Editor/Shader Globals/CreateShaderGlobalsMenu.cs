using UnityEditor;


namespace hoZer
{
	/// <summary>Adds the "Create > hoZer's Utilities > Global Shader Settings" entry.</summary>
	static public class CreateShaderGlobalsMenu
	{
		const string MenuPath = "Assets/Create/hoZer's Utilities/Global Shader Settings";
		const int    Priority = 85;

		[MenuItem(MenuPath, false, Priority)]
		static void CreateGlobalShaderSettings()
		{
			GlobalShaderSettingsAsset.Create();
		}

		[MenuItem(MenuPath, true)]
		static bool CreateGlobalShaderSettingsValidate()
		{
			return GlobalShaderSettingsAsset.Existing().Length == 0;
		}
	};
};
