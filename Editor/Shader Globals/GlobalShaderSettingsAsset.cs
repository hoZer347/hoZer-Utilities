using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	/// <summary>The <c>Resources/GlobalShaderSettings</c> asset: where it is created.</summary>
	static public class GlobalShaderSettingsAsset
	{
		const string Extension = ".asset";

		static readonly string[] IncludeExtensions = { ".cginc", ".hlsl" };

		/// <summary>Saves a new settings asset into a Resources folder in the selected Project folder, or in Assets when the selection is outside it, with the selected include as its source, then pings it.</summary>
		static public GlobalShaderSettings Create()
		{
			string path   = AssetDatabase.GetAssetPath(Selection.activeObject);
			Object source = IsInclude(path) ? Selection.activeObject : null;

			GlobalShaderSettings settings = Create(ProjectFolders.SelectedFolder(), source);

			EditorPing.Asset(settings);

			return settings;
		}

		/// <summary>Every asset that loads as <c>Resources/GlobalShaderSettings</c>.</summary>
		static public string[] Existing()
		{
			return AssetDatabase.FindAssets($"{GlobalShaderSettings.ResourcePath} t:{nameof(GlobalShaderSettings)}")
				.Select(AssetDatabase.GUIDToAssetPath)
				.Where(path => Path.GetFileNameWithoutExtension(path) == GlobalShaderSettings.ResourcePath
				               && ProjectFolders.IsInResources(path))
				.Distinct()
				.OrderBy(path => path, StringComparer.Ordinal)
				.ToArray();
		}

		internal static GlobalShaderSettings Create(
			string folder,
			Object source)
		{
			string[] existing = Existing();

			if (existing.Length > 0)
				throw new InvalidOperationException($"{ProjectFolders.ResourcesFolder}/{GlobalShaderSettings.ResourcePath} already exists at {existing[0]}.");

			if (!ProjectFolders.IsInAssets(folder))
				throw new ArgumentException($"{folder} is not under {ProjectFolders.AssetsRoot}.", nameof(folder));

			GlobalShaderSettings settings = ScriptableObject.CreateInstance<GlobalShaderSettings>();

			if (source != null)
				settings.SetSources(new[] { source });

			AssetDatabase.CreateAsset(
				settings,
				$"{ProjectFolders.EnsureResources(folder)}/{GlobalShaderSettings.ResourcePath}{Extension}");

			GlobalShaderSettingsSync.Refresh(settings);

			return settings;
		}

		static bool IsInclude(string path)
		{
			return !string.IsNullOrEmpty(path)
			       && IncludeExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
		}
	};
};
