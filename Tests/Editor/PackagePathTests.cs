using NUnit.Framework;
using UnityEditor;


namespace hoZer
{
	public class PackagePathTests
	{
		[Test]
		public void FolderOfIsTheCallersFolderUnderThePackage()
		{
			Assert.AreEqual("Packages/com.hozer.utilities/Tests/Editor", PackagePath.FolderOf());
		}

		[Test]
		public void FolderOfIsAnAssetFolder()
		{
			Assert.IsTrue(AssetDatabase.IsValidFolder(PackagePath.FolderOf()));
		}
	};
};
