using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	sealed public class ShaderIncludeTests
	{
		const string AssetsRoot     = "Assets";
		const string TestFolderName = nameof(ShaderIncludeTests);
		const string TestFolder     = AssetsRoot + "/" + TestFolderName;
		const string FirstFolder    = "First";
		const string SecondFolder   = "Second";
		const string ThirdFolder    = "Third";
		const string ShaderFile     = "Bare Include Test.shader";
		const string ShaderName     = "Hidden/hoZer Bare Include Test";
		const string InnerName      = "hoZer Bare Include Inner.cginc";
		const string OuterName      = "hoZer Bare Include Outer.hlsl";
		const string FunctionName   = "BareIncludeColour";
		const string AmbiguousText  = "ambiguous";
		const string ErrorDirective = "#error";
		const string TempPrefix     = "hoZerShaderIncludes";

		static readonly string InnerText =
			$"#ifndef HOZER_BARE_INCLUDE_INNER\n"
			+ "#define HOZER_BARE_INCLUDE_INNER\n"
			+ "float4 BareIncludeInner() { return float4(1, 0, 0, 1); }\n"
			+ "#endif\n";

		static readonly string OuterText =
			$"#ifndef HOZER_BARE_INCLUDE_OUTER\n"
			+ "#define HOZER_BARE_INCLUDE_OUTER\n"
			+ $"#include \"{InnerName}\"\n"
			+ $"float4 {FunctionName}() {{ return BareIncludeInner(); }}\n"
			+ "#endif\n";

		static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

		string m_scratch;

		[SetUp]
		public void SetUp()
		{
			AssetDatabase.CreateFolder(AssetsRoot, TestFolderName);
			AssetDatabase.CreateFolder(TestFolder, FirstFolder);
			AssetDatabase.CreateFolder(TestFolder, SecondFolder);
			AssetDatabase.CreateFolder(TestFolder, ThirdFolder);
		}

		[TearDown]
		public void TearDown()
		{
			AssetDatabase.DeleteAsset(TestFolder);

			if (m_scratch == null)
				return;

			Directory.Delete(m_scratch, true);
			m_scratch = null;
		}

		#region Parsing

		[Test]
		public void ParseIncludesReadsOnlyQuotedIncludes()
		{
			const string Source =
				"#include \"Plain.cginc\"\n"
				+ "  #  include_with_pragmas \"Folder/Pragmas.hlsl\"\n"
				+ "#include <System.h>\n"
				+ "float4 notAnInclude;\n";

			CollectionAssert.AreEqual(
				new[] { "Plain.cginc", "Folder/Pragmas.hlsl" },
				ShaderIncludeIndex.ParseIncludes(Source));
		}

		[TestCase("Standard Globals.cginc", true)]
		[TestCase("Shared/Standard Globals.cginc", false)]
		[TestCase("Shared\\Standard Globals.cginc", false)]
		[TestCase("Assets/VFX/Standard Globals.cginc", false)]
		public void IsBareMeansNoFolder(
			string include,
			bool bare)
		{
			Assert.AreEqual(bare, ShaderIncludeIndex.IsBare(include));
		}

		[Test]
		public void StubIncludesTheOnlyPath()
		{
			const string Path = "Assets/VFX/Standard Globals.cginc";

			string stub = ShaderIncludeIndex.StubContent(new[] { Path });

			Assert.AreEqual($"#include \"{Path}\"\n", stub);
			Assert.IsTrue(ShaderIncludeIndex.IsStub(stub));
		}

		[Test]
		public void StubForDuplicatesIsAnErrorNamingEveryPath()
		{
			string[] paths = { "Assets/A/Same.cginc", "Assets/B/Same.cginc" };

			string stub = ShaderIncludeIndex.StubContent(paths);

			StringAssert.StartsWith(ErrorDirective, stub);
			StringAssert.Contains(AmbiguousText, stub);

			foreach (string path in paths)
				StringAssert.Contains(path, stub);

			Assert.IsTrue(ShaderIncludeIndex.IsStub(stub));
		}

		[TestCase("float4 Colour;\n")]
		[TestCase("#include \"Assets/A.cginc\"\nfloat4 Colour;\n")]
		[TestCase("#include \"Packages/A.cginc\"\n")]
		[TestCase("#error Something else\n")]
		public void UserFilesAreNotStubs(string content)
		{
			Assert.IsFalse(ShaderIncludeIndex.IsStub(content));
		}

		#endregion

		#region Index

		[Test]
		public void ScanGroupsNamesIgnoringCase()
		{
			string root = Scratch();

			WriteScratch(root, "Assets/B/Same.cginc", InnerText);
			WriteScratch(root, "Assets/A/same.CGINC", InnerText);
			WriteScratch(root, "Assets/A/Other.hlsl", InnerText);
			WriteScratch(root, "Assets/A/Ignored.txt", InnerText);
			WriteScratch(root, "Outside.cginc", InnerText);

			Dictionary<string, List<string>> index = ShaderIncludeIndex.Scan(root);

			Assert.AreEqual(2, index.Count);
			CollectionAssert.AreEqual(
				new[] { "Assets/A/same.CGINC", "Assets/B/Same.cginc" },
				index["SAME.cginc"]);
			CollectionAssert.AreEqual(
				new[] { "Assets/A/Other.hlsl" },
				index["Other.hlsl"]);
		}

		[Test]
		public void BareNamesUsedFollowsNestedIncludes()
		{
			string root = Scratch();

			WriteScratch(root, "Assets/Shaders/Test.shader", $"#include \"{OuterName}\"\n#include \"UnityCG.cginc\"\n");
			WriteScratch(root, $"Assets/Outer/{OuterName}", OuterText);
			WriteScratch(root, $"Assets/Inner/{InnerName}", InnerText);

			HashSet<string> names = ShaderIncludeIndex.BareNamesUsed(
				root,
				"Assets/Shaders/Test.shader",
				ShaderIncludeIndex.Scan(root));

			CollectionAssert.AreEquivalent(
				new[] { OuterName, InnerName, "UnityCG.cginc" },
				names);
		}

		[Test]
		public void BareNamesUsedSurvivesIncludeCycles()
		{
			string root = Scratch();

			WriteScratch(root, "Assets/A/Ping.cginc", "#include \"Pong.cginc\"\n");
			WriteScratch(root, "Assets/B/Pong.cginc", "#include \"Ping.cginc\"\n");

			HashSet<string> names = ShaderIncludeIndex.BareNamesUsed(
				root,
				"Assets/A/Ping.cginc",
				ShaderIncludeIndex.Scan(root));

			CollectionAssert.AreEquivalent(
				new[] { "Ping.cginc", "Pong.cginc" },
				names);
		}

		[Test]
		public void IncludedFilesFollowNestedIncludesBeforeTheirIncluder()
		{
			string root = Scratch();

			WriteScratch(root, "Assets/Shaders/Test.shader", $"#include \"{OuterName}\"\n#include \"UnityCG.cginc\"\n#include \"../Local/Local.hlsl\"\n");
			WriteScratch(root, $"Assets/Outer/{OuterName}", OuterText);
			WriteScratch(root, $"Assets/Inner/{InnerName}", InnerText);
			WriteScratch(root, "Assets/Local/Local.hlsl", string.Empty);

			List<string> files = ShaderIncludeIndex.IncludedFiles(
				root,
				"Assets/Shaders/Test.shader",
				ShaderIncludeIndex.Scan(root));

			CollectionAssert.AreEqual(
				new[] { $"Assets/Inner/{InnerName}", $"Assets/Outer/{OuterName}", "Assets/Local/Local.hlsl" },
				files);
		}

		[Test]
		public void IncludedFilesSurviveIncludeCyclesAndLeaveOutTheFileItself()
		{
			string root = Scratch();

			WriteScratch(root, "Assets/A/Ping.cginc", "#include \"Pong.cginc\"\n");
			WriteScratch(root, "Assets/B/Pong.cginc", "#include \"Ping.cginc\"\n");

			List<string> files = ShaderIncludeIndex.IncludedFiles(
				root,
				"Assets/A/Ping.cginc",
				ShaderIncludeIndex.Scan(root));

			CollectionAssert.AreEqual(new[] { "Assets/B/Pong.cginc" }, files);
		}

		[Test]
		public void IncludedFilesOfAMissingFileAreNone()
		{
			string root = Scratch();

			CollectionAssert.IsEmpty(ShaderIncludeIndex.IncludedFiles(
				root,
				"Assets/Missing.cginc",
				ShaderIncludeIndex.Scan(root)));
		}

		[Test]
		public void BuiltInNamesHoldUnityCG()
		{
			CollectionAssert.Contains(
				ShaderIncludeIndex.BuiltInNames().ToArray(),
				"UnityCG.cginc");
		}

		#endregion

		#region Import

		[Test]
		public void BareIncludeFromAnotherFolderCompiles()
		{
			WriteAsset(SecondFolder, InnerName, InnerText);
			WriteAsset(SecondFolder, OuterName, OuterText);

			AssertCompiles(WriteShader(FirstFolder));
		}

		[Test]
		public void MovedIncludeStillCompiles()
		{
			WriteAsset(SecondFolder, InnerName, InnerText);
			WriteAsset(SecondFolder, OuterName, OuterText);
			string shader = WriteShader(FirstFolder);

			Move(SecondFolder, ThirdFolder, OuterName);

			Assert.AreEqual(
				ShaderIncludeIndex.StubContent(new[] { AssetPath(ThirdFolder, OuterName) }),
				File.ReadAllText(StubPath(OuterName)));
			AssertCompiles(shader);
		}

		[Test]
		public void MovedNestedIncludeStillCompiles()
		{
			WriteAsset(SecondFolder, InnerName, InnerText);
			WriteAsset(ThirdFolder, OuterName, OuterText);
			string shader = WriteShader(FirstFolder);

			Move(SecondFolder, FirstFolder, InnerName);
			AssertCompiles(shader);

			Move(FirstFolder, ThirdFolder, InnerName);
			AssertCompiles(shader);
		}

		[Test]
		public void MovedShaderStillCompiles()
		{
			WriteAsset(SecondFolder, InnerName, InnerText);
			WriteAsset(SecondFolder, OuterName, OuterText);
			WriteShader(FirstFolder);

			Move(FirstFolder, ThirdFolder, ShaderFile);

			AssertCompiles(AssetPath(ThirdFolder, ShaderFile));
		}

		[Test]
		public void FolderIncludeStillFailsAfterTheMove()
		{
			LogAssert.ignoreFailingMessages = true;
			WriteAsset(SecondFolder, InnerName, InnerText);
			string shader = WriteAsset(FirstFolder, ShaderFile, ShaderText($"../{SecondFolder}/{InnerName}", "BareIncludeInner"));

			Assert.IsFalse(ShaderUtil.ShaderHasError(Load(shader)), "The relative include should compile before the move.");

			Move(SecondFolder, ThirdFolder, InnerName);

			Assert.IsTrue(ShaderUtil.ShaderHasError(Load(shader)), "Unity no longer resolves a folder path once the include moves; bare names exist for this.");
		}

		[Test]
		public void DuplicateNameIsAnErrorUntilResolved()
		{
			WriteAsset(SecondFolder, InnerName, InnerText);
			WriteAsset(SecondFolder, OuterName, OuterText);
			string shader = WriteShader(FirstFolder);

			LogAssert.ignoreFailingMessages = true;
			WriteAsset(ThirdFolder, OuterName, OuterText);

			Assert.IsTrue(ShaderUtil.ShaderHasError(Load(shader)), "A bare name held by two files must not compile.");
			StringAssert.Contains(
				AmbiguousText,
				string.Join("\n", ShaderUtil.GetShaderMessages(Load(shader)).Select(message => message.message)));

			AssetDatabase.DeleteAsset(AssetPath(ThirdFolder, OuterName));

			AssertCompiles(shader);
		}

		[Test]
		public void DeletedIncludeLosesItsStub()
		{
			WriteAsset(SecondFolder, InnerName, InnerText);
			Assert.IsTrue(File.Exists(StubPath(InnerName)));

			AssetDatabase.DeleteAsset(AssetPath(SecondFolder, InnerName));

			Assert.IsFalse(File.Exists(StubPath(InnerName)));
		}

		[Test]
		public void SyncLeavesUserRootFilesAlone()
		{
			const string UserFile = "hoZer Bare Include User.cginc";
			const string UserText = "float4 UserColour;\n";

			string path = StubPath(UserFile);
			File.WriteAllText(path, UserText);

			try
			{
				ShaderIncludeStubs.Sync(ProjectRoot);

				Assert.AreEqual(UserText, File.ReadAllText(path));
			}
			finally
			{
				File.Delete(path);
			};
		}

		#endregion

		#region Helpers

		static string ShaderText(
			string include,
			string function)
		{
			return
				$"Shader \"{ShaderName}\"\n"
				+ "{\n"
				+ "\tSubShader\n"
				+ "\t{\n"
				+ "\t\tPass\n"
				+ "\t\t{\n"
				+ "\t\t\tCGPROGRAM\n"
				+ "\t\t\t#pragma vertex Vert\n"
				+ "\t\t\t#pragma fragment Frag\n"
				+ "\t\t\t#include \"UnityCG.cginc\"\n"
				+ $"\t\t\t#include \"{include}\"\n"
				+ "\t\t\tfloat4 Vert(float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }\n"
				+ $"\t\t\tfloat4 Frag() : SV_Target {{ return {function}(); }}\n"
				+ "\t\t\tENDCG\n"
				+ "\t\t}\n"
				+ "\t}\n"
				+ "}\n";
		}

		static string AssetPath(
			string folder,
			string file)
		{
			return $"{TestFolder}/{folder}/{file}";
		}

		static string StubPath(string name)
		{
			return Path.Combine(ProjectRoot, name);
		}

		static string WriteAsset(
			string folder,
			string file,
			string text)
		{
			string path = AssetPath(folder, file);

			File.WriteAllText(Path.Combine(ProjectRoot, path), text);
			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

			return path;
		}

		static string WriteShader(string folder)
		{
			return WriteAsset(folder, ShaderFile, ShaderText(OuterName, FunctionName));
		}

		static void Move(
			string from,
			string to,
			string file)
		{
			Assert.IsEmpty(AssetDatabase.MoveAsset(AssetPath(from, file), AssetPath(to, file)));
			AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
		}

		static Shader Load(string path)
		{
			Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);

			Assert.IsNotNull(shader, path);

			return shader;
		}

		static void AssertCompiles(string path)
		{
			Shader shader = Load(path);

			Assert.IsFalse(
				ShaderUtil.ShaderHasError(shader),
				string.Join("\n", ShaderUtil.GetShaderMessages(shader).Select(message => $"{message.message} {message.file}:{message.line}")));
		}

		string Scratch()
		{
			m_scratch = Path.Combine(Path.GetTempPath(), $"{TempPrefix} {Guid.NewGuid():N}");
			Directory.CreateDirectory(m_scratch);

			return m_scratch;
		}

		static void WriteScratch(
			string root,
			string path,
			string text)
		{
			string full = Path.Combine(root, path);

			Directory.CreateDirectory(Path.GetDirectoryName(full));
			File.WriteAllText(full, text);
		}

		#endregion
	};
};
