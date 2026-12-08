using System.IO;
using System.Runtime.CompilerServices;
using UnityEditor.PackageManager;


namespace hoZer
{
	public static class PackagePath
	{
		public static string FolderOf([CallerFilePath] string file = "")
		{
			PackageInfo package = PackageInfo.FindForAssembly(typeof(PackagePath).Assembly);
			string root = Path.GetFullPath(package.resolvedPath).Replace('\\', '/');
			string dir  = Path.GetDirectoryName(Path.GetFullPath(file)).Replace('\\', '/');

			return package.assetPath + dir.Substring(root.Length);
		}
	};
};
