using System;
using System.IO;
using UnityEditor;


namespace hoZer
{
	/// <summary>Where new assets go: the selected Project folder under Assets, and the Resources folder inside it.</summary>
	static public class ProjectFolders
	{
		public const string AssetsRoot      = "Assets";
		public const string ResourcesFolder = "Resources";

		/// <summary>The selected Project folder, or the selected asset's folder, when it is under Assets; Assets otherwise, since a package folder is read-only once installed.</summary>
		static public string SelectedFolder()
		{
			string path = AssetDatabase.GetAssetPath(Selection.activeObject);

			if (!string.IsNullOrEmpty(path)
			    && !AssetDatabase.IsValidFolder(path))
				path = Path.GetDirectoryName(path).Replace('\\', '/');

			return IsInAssets(path) ? path : AssetsRoot;
		}

		static public bool IsInAssets(string path)
		{
			return path == AssetsRoot
			       || (path?.StartsWith($"{AssetsRoot}/", StringComparison.Ordinal) ?? false);
		}

		/// <summary>True when <paramref name="path"/> sits directly in a folder named Resources.</summary>
		static public bool IsInResources(string path)
		{
			return Path.GetFileName(Path.GetDirectoryName(path)) == ResourcesFolder;
		}

		/// <summary><paramref name="folder"/> itself when it is a Resources folder, else its Resources subfolder, created when missing.</summary>
		static public string EnsureResources(string folder)
		{
			if (Path.GetFileName(folder) == ResourcesFolder)
				return folder;

			string resources = $"{folder}/{ResourcesFolder}";

			if (!AssetDatabase.IsValidFolder(resources))
				AssetDatabase.CreateFolder(folder, ResourcesFolder);

			return resources;
		}
	};
};
