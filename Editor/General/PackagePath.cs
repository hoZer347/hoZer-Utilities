using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor.PackageManager;
using UnityEngine;


namespace hoZer
{
	public static class PackagePath
	{
		const string AssetsRoot = "Assets";

		public static string FolderOf([CallerFilePath] string file = "")
		{
			return FolderOf(typeof(PackagePath).Assembly, file);
		}

		internal static string FolderOf(
			Assembly owner,
			string file)
		{
			PackageInfo package = PackageInfo.FindForAssembly(owner);
			string root      = package != null ? package.resolvedPath : Application.dataPath;
			string assetRoot = package != null ? package.assetPath : AssetsRoot;

			string fullRoot = Path.GetFullPath(root).Replace('\\', '/');
			string dir      = Path.GetDirectoryName(Path.GetFullPath(file)).Replace('\\', '/');

			return assetRoot + dir.Substring(fullRoot.Length);
		}
	};
};
