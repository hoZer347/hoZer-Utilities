using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;


namespace hoZer
{
	public static class PackagePath
	{
		const string AssetsRoot         = "Assets";
		const string NotFoundFormat     = "No asset named \"{0}\" under \"{1}\".";
		const char   ForwardSlash       = '/';
		const char   BackSlash          = '\\';

		static readonly char[] Separators = { ForwardSlash, BackSlash };

		public static string FolderOf([CallerFilePath] string file = "")
		{
			return FolderOf(typeof(PackagePath).Assembly, file);
		}

		internal static string FolderOf(
			Assembly owner,
			string file)
		{
			PackageInfo package   = PackageInfo.FindForAssembly(owner);
			string      assetRoot = package?.assetPath ?? AssetsRoot;
			string      fileName  = Path.GetFileName(file);
			string[]    wanted    = file.Split(Separators);

			string best      = null;
			int    bestScore = -1;

			foreach (string guid in AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(fileName), new[] { assetRoot }))
			{
				string candidate = AssetDatabase.GUIDToAssetPath(guid);

				if (!string.Equals(Path.GetFileName(candidate), fileName, StringComparison.OrdinalIgnoreCase))
					continue;

				int score = SharedTrailingSegments(candidate.Split(Separators), wanted);

				if (score > bestScore)
				{
					best      = candidate;
					bestScore = score;
				};
			};

			if (best == null)
				throw new FileNotFoundException(string.Format(NotFoundFormat, fileName, assetRoot), fileName);

			return Path.GetDirectoryName(best).Replace(BackSlash, ForwardSlash);
		}

		static int SharedTrailingSegments(
			string[] a,
			string[] b)
		{
			int shared = 0;

			while (shared < a.Length
			       && shared < b.Length
			       && string.Equals(a[a.Length - 1 - shared], b[b.Length - 1 - shared], StringComparison.OrdinalIgnoreCase))
				shared++;

			return shared;
		}
	};
};
