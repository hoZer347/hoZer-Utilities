using System.IO;
using NUnit.Framework;
using UnityEditor;


namespace hoZer
{
	public class PackagePathTests
	{
		const string ThisScript = nameof(PackagePathTests) + " t:MonoScript";
		const string ThisFolderName = "Editor";
		const string StaleRoot = "X:/Compiled Elsewhere/hoZer Utilities";
		const string AssetsRoot = "Assets";
		const string TestFolderName = nameof(PackagePathTests);
		const string TestFolder = AssetsRoot + "/" + TestFolderName;
		const string AssetFolder = "Some/Folder";
		const string OtherFolder = "Other/Folder";
		const string AssetFile = "hoZer Package Path Test.txt";
		const string MissingFile = "hoZer Package Path Missing.txt";

		[SetUp]
		public void SetUp()
		{
			foreach (string folder in new[] { AssetFolder, OtherFolder })
			{
				Directory.CreateDirectory($"{TestFolder}/{folder}");
				File.WriteAllText($"{TestFolder}/{folder}/{AssetFile}", string.Empty);
			};

			AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
		}

		[TearDown]
		public void TearDown()
		{
			AssetDatabase.DeleteAsset(TestFolder);
		}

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
		public void FolderOfSurvivesTheAssemblyBeingCompiledElsewhere()
		{
			string file = $"{StaleRoot}/{ThisFolderName}/{nameof(PackagePathTests)}.cs";

			Assert.AreEqual(ScriptFolder(), PackagePath.FolderOf(typeof(PackagePathTests).Assembly, file));
		}

		[Test]
		public void FolderOfCodeInNoPackageIsUnderAssets()
		{
			string file = $"{StaleRoot}/{AssetFolder}/{AssetFile}";

			Assert.AreEqual($"{TestFolder}/{AssetFolder}", PackagePath.FolderOf(typeof(object).Assembly, file));
		}

		[Test]
		public void FolderOfPicksTheFileWithTheClosestPath()
		{
			string file = $"{StaleRoot}/{OtherFolder}/{AssetFile}";

			Assert.AreEqual($"{TestFolder}/{OtherFolder}", PackagePath.FolderOf(typeof(object).Assembly, file));
		}

		[Test]
		public void FolderOfAFileThatIsNowhereThrows()
		{
			Assert.Throws<FileNotFoundException>(() => PackagePath.FolderOf(typeof(object).Assembly, $"{StaleRoot}/{MissingFile}"));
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
