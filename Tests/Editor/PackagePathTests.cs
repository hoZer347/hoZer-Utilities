using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	public class PackagePathTests
	{
		const string ThisScript = nameof(PackagePathTests) + " t:MonoScript";
		const string AssetFolder = "Some/Folder";
		const string AssetFile = "Script.cs";

		[Test]
		public void FolderOfIsTheCallersFolder()
		{
			Assert.AreEqual(ScriptFolder(), PackagePath.FolderOf());
		}

		[Test]
		public void FolderOfIsAnAssetFolder()
		{
			Assert.IsTrue(AssetDatabase.IsValidFolder(PackagePath.FolderOf()));
		}

		[Test]
		public void FolderOfCodeInNoPackageIsUnderAssets()
		{
			string file = $"{Application.dataPath}/{AssetFolder}/{AssetFile}";

			Assert.AreEqual($"Assets/{AssetFolder}", PackagePath.FolderOf(typeof(object).Assembly, file));
		}

		#region Private Functionality

		static string ScriptFolder()
		{
			string guid = AssetDatabase.FindAssets(ThisScript)[0];

			return Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guid)).Replace('\\', '/');
		}

		#endregion
	};
};
