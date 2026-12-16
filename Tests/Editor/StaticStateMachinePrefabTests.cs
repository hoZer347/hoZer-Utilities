using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class StaticStateMachinePrefabTests
	{
		const string AssetsRoot      = "Assets";
		const string TestFolderName  = nameof(StaticStateMachinePrefabTests);
		const string TestFolder      = AssetsRoot + "/" + TestFolderName;
		const string ResourcesFolder = "Resources";
		const string SecondFolder    = "Second";
		const string PrefabFile      = StaticStateMachine.ResourcePath + ".prefab";
		const string MenuEntry       = "Assets/Create/hoZer's Utilities/Static State Machine";

		[SetUp]
		public void SetUp()
		{
			Assume.That(StaticStateMachinePrefab.All(), Is.Empty, "The project already has a Resources/StaticStateMachine prefab.");

			AssetDatabase.CreateFolder(AssetsRoot, TestFolderName);
			StaticStateMachinePrefab.ForgetWarning();
		}

		[TearDown]
		public void TearDown()
		{
			AssetDatabase.DeleteAsset(TestFolder);
			StaticStateMachinePrefab.ForgetWarning();
		}

		[Test]
		public void CreateLandsInAnAssetsResourcesFolder()
		{
			GameObject prefab = StaticStateMachinePrefab.Create(TestFolder);

			Assert.AreEqual($"{TestFolder}/{ResourcesFolder}/{PrefabFile}", AssetDatabase.GetAssetPath(prefab));
		}

		[Test]
		public void CreatedPrefabLoadsThroughResources()
		{
			GameObject prefab = StaticStateMachinePrefab.Create(TestFolder);

			GameObject loaded = Resources.Load<GameObject>(StaticStateMachine.ResourcePath);

			Assert.AreSame(prefab, loaded);
			Assert.AreEqual(StaticStateMachine.ResourcePath, loaded.name);
			Assert.IsNotNull(loaded.GetComponent<StaticStateMachine>());
		}

		[Test]
		public void TheWindowShowsThePrefabWhileEditing()
		{
			GameObject prefab = StaticStateMachinePrefab.Create(TestFolder);

			Assert.AreSame(prefab.GetComponent<StaticStateMachine>(), StaticStateMachineWindow.Target(false));
		}

		[Test]
		public void CreateInAResourcesFolderUsesIt()
		{
			string resources = CreateFolder(TestFolder, ResourcesFolder);

			GameObject prefab = StaticStateMachinePrefab.Create(resources);

			Assert.AreEqual($"{resources}/{PrefabFile}", AssetDatabase.GetAssetPath(prefab));
		}

		[Test]
		public void CreateRefusesASecondHost()
		{
			StaticStateMachinePrefab.Create(TestFolder);

			Assert.Throws<System.InvalidOperationException>(() => StaticStateMachinePrefab.Create(CreateFolder(TestFolder, SecondFolder)));
		}

		[Test]
		public void MenuIsEnabledWithNoHost()
		{
			Assert.IsTrue(Validate());
		}

		[Test]
		public void MenuIsGreyedOutOnceAHostExists()
		{
			StaticStateMachinePrefab.Create(TestFolder);

			Assert.IsFalse(Validate());
		}

		[Test]
		public void MenuIsGreyedOutForAHostAnywhereUnderAResourcesFolder()
		{
			StaticStateMachinePrefab.Create(CreateFolder(TestFolder, SecondFolder));

			Assert.IsFalse(Validate());
		}

		[Test]
		public void OneHostIsNotADuplicate()
		{
			StaticStateMachinePrefab.Create(TestFolder);

			Assert.IsNull(StaticStateMachinePrefab.DuplicateWarning(StaticStateMachinePrefab.All()));
		}

		[Test]
		public void DuplicatesAreFoundWithEveryPath()
		{
			string[] paths = CreateDuplicates();

			CollectionAssert.AreEquivalent(paths, StaticStateMachinePrefab.All());
		}

		[Test]
		public void DuplicateWarningNamesEveryPath()
		{
			string[] paths = CreateDuplicates();

			string warning = StaticStateMachinePrefab.DuplicateWarning(StaticStateMachinePrefab.All());

			Assert.IsNotNull(warning);

			foreach (string path in paths)
				StringAssert.Contains(path, warning);
		}

		[Test]
		public void DuplicatesLogAWarning()
		{
			string[] paths = CreateDuplicates();

			StaticStateMachinePrefab.ForgetWarning();

			LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(paths[1])));

			StaticStateMachinePrefab.WarnIfDuplicated();
		}

		[Test]
		public void DuplicatesWarnOncePerSet()
		{
			CreateDuplicates();

			StaticStateMachinePrefab.ForgetWarning();

			int warnings = 0;
			Application.LogCallback count = (_, _, type) =>
			{
				if (type == LogType.Warning)
					warnings++;
			};

			Application.logMessageReceived += count;

			try
			{
				StaticStateMachinePrefab.WarnIfDuplicated();
				StaticStateMachinePrefab.WarnIfDuplicated();
			}
			finally
			{
				Application.logMessageReceived -= count;
			};

			Assert.AreEqual(1, warnings);
		}

		[Test]
		public void ImportingADuplicateLogsAWarning()
		{
			StaticStateMachinePrefab.Create(TestFolder);

			string copy = $"{CreateFolder(CreateFolder(TestFolder, SecondFolder), ResourcesFolder)}/{PrefabFile}";

			LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape(copy)));

			AssetDatabase.CopyAsset($"{TestFolder}/{ResourcesFolder}/{PrefabFile}", copy);
		}

		[Test]
		public void HostPathNeedsAResourcesParent()
		{
			Assert.IsTrue(StaticStateMachinePrefab.IsHostPath($"{AssetsRoot}/{ResourcesFolder}/{PrefabFile}"));
			Assert.IsFalse(StaticStateMachinePrefab.IsHostPath($"{AssetsRoot}/{SecondFolder}/{PrefabFile}"));
			Assert.IsFalse(StaticStateMachinePrefab.IsHostPath($"{AssetsRoot}/{ResourcesFolder}/{SecondFolder}/{PrefabFile}"));
		}

		#region Private Functionality

		string[] CreateDuplicates()
		{
			GameObject first = StaticStateMachinePrefab.Create(TestFolder);
			string firstPath = AssetDatabase.GetAssetPath(first);
			string secondPath = $"{CreateFolder(CreateFolder(TestFolder, SecondFolder), ResourcesFolder)}/{PrefabFile}";

			AssetDatabase.CopyAsset(firstPath, secondPath);

			return new[] { firstPath, secondPath };
		}

		static string CreateFolder(
			string parent,
			string name)
		{
			return AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent, name));
		}

		internal static MonoScript MonoScriptOf<_Behaviour>() where _Behaviour : MonoBehaviour
		{
			GameObject owner = new(nameof(MonoScriptOf));

			try
			{
				return MonoScript.FromMonoBehaviour(owner.AddComponent<_Behaviour>());
			}
			finally
			{
				Object.DestroyImmediate(owner);
			};
		}

		static bool Validate()
		{
			MethodInfo validator = typeof(CreateStateMenu)
				.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
				.Single(m => m.GetCustomAttributes<MenuItem>().Any(a => a.validate && a.menuItem == MenuEntry));

			return (bool)validator.Invoke(null, null);
		}

		#endregion
	};

	sealed public class StaticStateMachinePackageTests
	{
		const string AssetsRoot     = "Assets";
		const string TestFolderName = nameof(StaticStateMachinePackageTests);
		const string TestFolder     = AssetsRoot + "/" + TestFolderName;

		Object _selection;

		[SetUp]
		public void SetUp()
		{
			_selection = Selection.activeObject;

			AssetDatabase.CreateFolder(AssetsRoot, TestFolderName);
		}

		[TearDown]
		public void TearDown()
		{
			Selection.activeObject = _selection;

			AssetDatabase.DeleteAsset(TestFolder);
		}

		[Test]
		public void TargetFolderIsTheSelectedFolder()
		{
			Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(TestFolder);

			Assert.AreEqual(TestFolder, StaticStateMachinePrefab.TargetFolder());
		}

		[Test]
		public void TargetFolderIsNeverThePackageFolder()
		{
			Selection.activeObject = StaticStateMachinePrefabTests.MonoScriptOf<StaticStateMachine>();

			Assert.AreEqual(AssetsRoot, StaticStateMachinePrefab.TargetFolder());
		}

		[Test]
		public void TargetFolderWithNoSelectionIsAssets()
		{
			Selection.activeObject = null;

			Assert.AreEqual(AssetsRoot, StaticStateMachinePrefab.TargetFolder());
		}

		[Test]
		public void PackageShipsNoHostPrefab()
		{
			string scriptPath = AssetDatabase.GetAssetPath(StaticStateMachinePrefabTests.MonoScriptOf<StaticStateMachine>());

			Assume.That(scriptPath, Does.Not.StartWith(AssetsRoot), "The package is embedded under Assets.");

			CollectionAssert.IsEmpty(StaticStateMachinePrefab.All().Where(p => !p.StartsWith(AssetsRoot)));
		}
	};
};
