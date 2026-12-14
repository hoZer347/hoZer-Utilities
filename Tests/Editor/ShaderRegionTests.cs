using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	sealed public class ShaderRegionTests
	{
		const string AssetsRoot     = "Assets";
		const string TestFolderName = nameof(ShaderRegionTests);
		const string TestFolder     = AssetsRoot + "/" + TestFolderName;
		const string ShaderPath     = TestFolder + "/Region Test.shader";
		const string RegionLine     = "#pragma region Helpers";
		const string EndRegionLine  = "\t# pragma  endregion";
		const string UnknownPragma  = "hozer_unknown_pragma";
		const string Placeholder    = "UNKNOWN";
		const string Comment        = "//";
		const char   LineEnd        = '\n';
		const int    RegionLineNumber    = 6;
		const int    UnknownLine         = 8;
		const int    EndRegionLineNumber = 9;
		const double MaxSeconds     = 10;

		static readonly string[] SourceLines =
		{
			"Shader \"Hidden/hoZer Region Test\"",
			"{ SubShader { Pass {",
			"CGPROGRAM",
			"#pragma vertex vert",
			"#pragma fragment frag",
			RegionLine,
			"float4 vert(float4 v : POSITION) : SV_POSITION { return v; }",
			Placeholder,
			EndRegionLine,
			"float4 frag() : SV_Target { return 1; }",
			"ENDCG",
			"} } }",
		};

		[SetUp]
		public void SetUp()
		{
			AssetDatabase.CreateFolder(AssetsRoot, TestFolderName);
		}

		[TearDown]
		public void TearDown()
		{
			AssetDatabase.DeleteAsset(TestFolder);
		}

		[Test]
		public void NeutraliseCommentsOutOnlyRegionPragmas()
		{
			string[] original = Source(string.Empty).Split(LineEnd);
			string[] lines    = ShaderRegions.Neutralise(Source(string.Empty)).Split(LineEnd);

			Assert.AreEqual(original.Length, lines.Length);

			for (int i = 0; i < lines.Length; i++)
			{
				bool region = original[i] == RegionLine || original[i] == EndRegionLine;

				Assert.AreEqual(region ? Commented(original[i]) : original[i], lines[i]);
			};
		}

		[Test]
		public void RegionLinesAreCountedFromOne()
		{
			CollectionAssert.AreEquivalent(
				new[] { RegionLineNumber, EndRegionLineNumber },
				ShaderRegions.RegionLines(Source(string.Empty)));
		}

		[UnityTest]
		public IEnumerator ShaderWithRegionsImportsWithoutWarnings()
		{
			Shader shader = Import(Source(string.Empty));

			double deadline = EditorApplication.timeSinceStartup + MaxSeconds;

			while (Messages(shader).Length > 0
			       && EditorApplication.timeSinceStartup < deadline)
				yield return null;

			Assert.IsEmpty(Messages(shader));
		}

		[UnityTest]
		public IEnumerator OtherWarningsAreKept()
		{
			Shader shader = Import(Source($"#pragma {UnknownPragma}"));

			double deadline = EditorApplication.timeSinceStartup + MaxSeconds;

			while (Messages(shader).Length > 1
			       && EditorApplication.timeSinceStartup < deadline)
				yield return null;

			string[] messages = Messages(shader);

			Assert.AreEqual(1, messages.Length, string.Join(LineEnd, messages));
			StringAssert.Contains(UnknownPragma, messages[0]);
			StringAssert.EndsWith($":{UnknownLine}", messages[0]);
		}

		[Test]
		public void ShaderLoadedWithItsImportWarningsIsCleanedByApplyAll()
		{
			Shader shader = Import(Source(string.Empty));

			ShaderUtil.UpdateShaderAsset(shader, Source(string.Empty));
			Assert.IsNotEmpty(Messages(shader));

			ShaderRegions.ApplyAll();

			Assert.IsEmpty(Messages(shader));
		}

		#region Private Functionality

		static string Source(string unknown)
		{
			return string.Join(LineEnd, SourceLines.Select(line => line == Placeholder ? unknown : line));
		}

		static string Commented(string line)
		{
			string code = line.TrimStart();

			return line.Substring(0, line.Length - code.Length) + Comment + code;
		}

		static Shader Import(string source)
		{
			File.WriteAllText(ShaderPath, source);
			AssetDatabase.ImportAsset(ShaderPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

			Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);

			Assert.IsNotNull(shader);
			Assert.IsFalse(ShaderUtil.ShaderHasError(shader));

			return shader;
		}

		static string[] Messages(Shader shader)
		{
			return ShaderUtil.GetShaderMessages(shader)
				.Select(message => $"{message.message}:{message.line}")
				.ToArray();
		}

		#endregion
	};
};
