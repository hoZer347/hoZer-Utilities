using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;


namespace hoZer
{
	sealed public class GlobalShaderSettingsTests
	{
		const string AssetsRoot      = "Assets";
		const string TestFolderName  = nameof(GlobalShaderSettingsTests);
		const string TestFolder      = AssetsRoot + "/" + TestFolderName;
		const string ResourcesFolder = "Resources";
		const string SecondFolder    = "Second";
		const string IncludeFile     = "Test Globals.cginc";
		const string IncludePath     = TestFolder + "/" + IncludeFile;
		const string MacroFile       = "Test Macros.cginc";
		const string MacroPath       = TestFolder + "/" + MacroFile;
		const string SettingsFile    = GlobalShaderSettings.ResourcePath + ".asset";
		const string MenuEntry       = "Assets/Create/hoZer's Utilities/Global Shader Settings";
		const string ValuesProperty  = "m_globals";
		const string ValueField      = "m_value";

		const string FloatName   = "_GssTestFloat";
		const string IntegerName = "_GssTestInteger";
		const string VectorName  = "_GssTestVector";
		const string AddedName   = "_GssTestAdded";
		const string MacroName   = "_GssTestMacro";

		const float FloatDefault   = 6;
		const float FloatEdited    = 8;
		const int   IntegerDefault = 3;
		const float AddedDefault   = 2;

		static readonly Vector4 VectorDefault = new(1, 2, 3, 0);
		static readonly Vector4 VectorEdited  = new(4, 5, 6, 0);

		static readonly string IncludeText =
			$"float {FloatName} = {FloatDefault};\n"
			+ $"int {IntegerName} = {IntegerDefault};\n"
			+ $"float3 {VectorName} = float3({VectorDefault.x}, {VectorDefault.y}, {VectorDefault.z});\n";

		static readonly string MacroInclude = $"#include \"{MacroFile}\"\nfloat4 {MacroName} = rgb(0.25, 0.5, 0.75);\n";

		[SetUp]
		public void SetUp()
		{
			Assume.That(GlobalShaderSettingsSync.All(), Is.Empty, "The project already has a GlobalShaderSettings asset.");

			AssetDatabase.CreateFolder(AssetsRoot, TestFolderName);
			WriteInclude(IncludeText);
		}

		[TearDown]
		public void TearDown()
		{
			AssetDatabase.DeleteAsset(TestFolder);
		}

		#region Values

		[Test]
		public void ApplySetsEveryKind()
		{
			GlobalShaderSettings settings = CreateWithInclude();

			settings.Find(FloatName).Value = new Vector4(FloatEdited, 0);
			settings.Find(VectorName).Value = VectorEdited;
			settings.Apply();

			Assert.AreEqual(FloatEdited, Shader.GetGlobalFloat(FloatName));
			Assert.AreEqual(IntegerDefault, Shader.GetGlobalInteger(IntegerName));
			Assert.AreEqual(VectorEdited, Shader.GetGlobalVector(VectorName));
		}

		[Test]
		public void IntegerValueIsRounded()
		{
			ShaderGlobal global = new(IntegerName, ShaderGlobalType.Integer, 1, Vector4.zero)
			{
				Value = new Vector4(2.6f, 0),
			};

			global.Apply();

			Assert.AreEqual(3, Shader.GetGlobalInteger(IntegerName));
		}

		[Test]
		public void InspectorEditPushesAtOnce()
		{
			GlobalShaderSettings settings = CreateWithInclude();
			SerializedObject serialized = new(settings);
			SerializedProperty globals = serialized.FindProperty(ValuesProperty);

			for (int index = 0; index < globals.arraySize; index++)
			{
				SerializedProperty element = globals.GetArrayElementAtIndex(index);

				if (settings.Globals[index].Name == FloatName)
					element.FindPropertyRelative(ValueField).vector4Value = new Vector4(FloatEdited, 0);
			};

			serialized.ApplyModifiedProperties();
			InvokeOnValidate(settings);

			Assert.AreEqual(FloatEdited, Shader.GetGlobalFloat(FloatName));
		}

		[Test]
		public void LoadingTheAssetPushesItsValues()
		{
			GlobalShaderSettings settings = CreateWithInclude();
			settings.Find(FloatName).Value = new Vector4(FloatEdited, 0);
			EditorUtility.SetDirty(settings);
			AssetDatabase.SaveAssetIfDirty(settings);

			Shader.SetGlobalFloat(FloatName, 0);
			Resources.UnloadAsset(settings);

			GlobalShaderSettings loaded = Resources.Load<GlobalShaderSettings>(GlobalShaderSettings.ResourcePath);

			Assert.IsNotNull(loaded);
			Assert.AreEqual(FloatEdited, Shader.GetGlobalFloat(FloatName));
		}

		#endregion

		#region Sync

		[Test]
		public void ReconcileKeepsMatchingValuesAndTakesNewDefaults()
		{
			ShaderGlobal kept = new(FloatName, ShaderGlobalType.Float, 1, new Vector4(FloatDefault, 0))
			{
				Value = new Vector4(FloatEdited, 0),
			};
			ShaderGlobal retyped = new(VectorName, ShaderGlobalType.Vector, 4, Vector4.zero)
			{
				Value = VectorEdited,
			};
			ShaderGlobal removed = new(IntegerName, ShaderGlobalType.Integer, 1, Vector4.zero);

			ShaderGlobal[] parsed =
			{
				new(AddedName, ShaderGlobalType.Float, 1, new Vector4(AddedDefault, 0)),
				new(FloatName, ShaderGlobalType.Float, 1, new Vector4(FloatEdited + 1, 0)),
				new(VectorName, ShaderGlobalType.Vector, 3, VectorDefault),
			};

			var result = GlobalShaderSettingsSync.Reconcile(new[] { kept, retyped, removed }, parsed);

			CollectionAssert.AreEqual(new[] { AddedName, FloatName, VectorName }, result.Select(global => global.Name).ToArray());
			Assert.AreEqual(AddedDefault, result[0].Value.x);
			Assert.AreEqual(FloatEdited, result[1].Value.x);
			Assert.AreEqual(FloatEdited + 1, result[1].Default.x);
			Assert.AreEqual(VectorDefault, result[2].Value);
			Assert.AreEqual(3, result[2].Components);
		}

		[Test]
		public void RefreshReadsTheInclude()
		{
			GlobalShaderSettings settings = CreateWithInclude();

			CollectionAssert.AreEqual(
				new[] { FloatName, IntegerName, VectorName },
				settings.Globals.Select(global => global.Name).ToArray());
			Assert.AreEqual(FloatDefault, settings.Find(FloatName).Value.x);
			Assert.AreEqual(VectorDefault, settings.Find(VectorName).Value);
		}

		[Test]
		public void RefreshReportsWhetherAnythingChanged()
		{
			GlobalShaderSettings settings = CreateWithInclude();

			Assert.IsFalse(GlobalShaderSettingsSync.Refresh(settings));

			File.WriteAllText(IncludePath, IncludeText + $"float {AddedName} = {AddedDefault};\n");

			Assert.IsTrue(GlobalShaderSettingsSync.Refresh(settings));
		}

		[Test]
		public void EditingTheIncludeAddsTheVariableAndKeepsEdits()
		{
			GlobalShaderSettings settings = CreateWithInclude();
			settings.Find(FloatName).Value = new Vector4(FloatEdited, 0);
			EditorUtility.SetDirty(settings);
			AssetDatabase.SaveAssetIfDirty(settings);

			WriteInclude(IncludeText + $"float {AddedName} = {AddedDefault};\n");

			Assert.IsNotNull(settings.Find(AddedName));
			Assert.AreEqual(AddedDefault, settings.Find(AddedName).Value.x);
			Assert.AreEqual(AddedDefault, Shader.GetGlobalFloat(AddedName));
			Assert.AreEqual(FloatEdited, settings.Find(FloatName).Value.x);
		}

		[Test]
		public void RemovingFromTheIncludeDropsTheVariable()
		{
			GlobalShaderSettings settings = CreateWithInclude();

			WriteInclude($"float {FloatName} = {FloatDefault};\n");

			Assert.IsNull(settings.Find(IntegerName));
			Assert.IsNull(settings.Find(VectorName));
		}

		[Test]
		public void FirstSourceWinsADuplicateName()
		{
			const string secondInclude = SecondFolder + ".cginc";
			const float secondDefault = 99;
			string secondPath = $"{TestFolder}/{secondInclude}";

			File.WriteAllText(secondPath, $"float {FloatName} = {secondDefault};\nfloat {AddedName} = {AddedDefault};\n");
			AssetDatabase.ImportAsset(secondPath);

			GlobalShaderSettings settings = CreateWithInclude();
			settings.SetSources(new[] { Include(IncludePath), Include(secondPath) });
			GlobalShaderSettingsSync.Refresh(settings);

			Assert.AreEqual(FloatDefault, settings.Find(FloatName).Default.x);
			Assert.IsNotNull(settings.Find(AddedName));
		}

		[Test]
		public void MacrosFromAnIncludedFileGiveTheDefault()
		{
			WriteMacros(MacroText(1));
			WriteInclude(MacroInclude);

			GlobalShaderSettings settings = CreateWithInclude();

			Assert.AreEqual(MacroDefault(1), settings.Find(MacroName).Default);
			Assert.AreEqual(MacroDefault(1), Shader.GetGlobalVector(MacroName));
		}

		[Test]
		public void EditingAnIncludedFileRefreshes()
		{
			WriteMacros(MacroText(1));
			WriteInclude(MacroInclude);

			GlobalShaderSettings settings = CreateWithInclude();

			WriteMacros(MacroText(0.5f));

			Assert.AreEqual(MacroDefault(0.5f), settings.Find(MacroName).Default);
		}

		#endregion

		#region Macro Files

		static string MacroText(float alpha)
		{
			return $"#define rgb(r, g, b) float4(r, g, b, {alpha.ToString(System.Globalization.CultureInfo.InvariantCulture)})\n";
		}

		static Vector4 MacroDefault(float alpha)
		{
			return new Vector4(0.25f, 0.5f, 0.75f, alpha);
		}

		static void WriteMacros(string text)
		{
			File.WriteAllText(MacroPath, text);
			AssetDatabase.ImportAsset(MacroPath, ImportAssetOptions.ForceSynchronousImport);
		}

		#endregion

		#region Creation

		[Test]
		public void CreateLandsInAResourcesFolderAndLoads()
		{
			GlobalShaderSettings settings = CreateWithInclude();

			Assert.AreEqual($"{TestFolder}/{ResourcesFolder}/{SettingsFile}", AssetDatabase.GetAssetPath(settings));
			Assert.AreSame(settings, Resources.Load<GlobalShaderSettings>(GlobalShaderSettings.ResourcePath));
			Assert.AreSame(Include(IncludePath), settings.Sources.Single());
		}

		[Test]
		public void CreateInAResourcesFolderUsesIt()
		{
			string resources = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(TestFolder, ResourcesFolder));

			GlobalShaderSettings settings = GlobalShaderSettingsAsset.Create(resources, null);

			Assert.AreEqual($"{resources}/{SettingsFile}", AssetDatabase.GetAssetPath(settings));
			CollectionAssert.IsEmpty(settings.Globals);
		}

		[Test]
		public void CreateRefusesASecond()
		{
			CreateWithInclude();

			string second = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(TestFolder, SecondFolder));

			Assert.Throws<InvalidOperationException>(() => GlobalShaderSettingsAsset.Create(second, null));
		}

		[Test]
		public void MenuIsEnabledWithNoSettings()
		{
			Assert.IsTrue(Validate());
		}

		[Test]
		public void MenuIsGreyedOutOnceSettingsExist()
		{
			CreateWithInclude();

			Assert.IsFalse(Validate());
		}

		#endregion

		#region Private Functionality

		static GlobalShaderSettings CreateWithInclude()
		{
			return GlobalShaderSettingsAsset.Create(TestFolder, Include(IncludePath));
		}

		static Object Include(string path)
		{
			return AssetDatabase.LoadMainAssetAtPath(path);
		}

		static void WriteInclude(string text)
		{
			File.WriteAllText(IncludePath, text);
			AssetDatabase.ImportAsset(IncludePath, ImportAssetOptions.ForceSynchronousImport);
		}

		static void InvokeOnValidate(GlobalShaderSettings settings)
		{
			typeof(GlobalShaderSettings)
				.GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
				?.Invoke(settings, null);
		}

		static bool Validate()
		{
			MethodInfo validator = typeof(GlobalShaderSettingsAsset).Assembly
				.GetTypes()
				.SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
				.Single(method => method.GetCustomAttributes<MenuItem>().Any(item => item.menuItem == MenuEntry && item.validate));

			return (bool)validator.Invoke(null, null);
		}

		#endregion
	};
};
