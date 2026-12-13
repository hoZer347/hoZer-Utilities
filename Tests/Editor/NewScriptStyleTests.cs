using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;


namespace hoZer
{
	public class NewScriptStyleTests
	{
		const string Folder        = "Assets/NewScriptStyleTests";
		const string FileName      = "Style Check";
		const string ScriptName    = "StyleCheck";
		const string Namespace     = "Game";
		const string SpacedScript  = "public class StyleCheck\n{\n    void Start()\n    {\n        int a = 1;\n    }\n}\n";
		const string TabbedScript  = "public class StyleCheck\n{\n\tvoid Start()\n\t{\n\t\tint a = 1;\n\t}\n}\n";
		const string MonoBehaviour = "1-Scripting__MonoBehaviour Script-NewMonoBehaviourScript.cs.txt";
		const string CommentMarker = "//";

		static readonly string[] Newlines = { "\r\n", "\n" };

		static IEnumerable<string> UnityTemplates => Directory
			.GetFiles(NewScriptStyle.UnityTemplatesFolder)
			.Select(Path.GetFileName);

		static IEnumerable<string> StyledTemplates => UnityTemplates
			.Where(t => StyledTemplate(t) != null);

		[SetUp]
		public void SetUp()
		{
			AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder), Path.GetFileName(Folder));
		}

		[TearDown]
		public void TearDown()
		{
			AssetDatabase.DeleteAsset(Folder);
		}

		[Test]
		public void TabifyTurnsFourSpaceLevelsIntoTabs()
		{
			Assert.AreEqual(TabbedScript, Indentation.Tabify(SpacedScript));
		}

		[Test]
		public void TabifyDetectsATwoSpaceUnit()
		{
			Assert.AreEqual("a\n\tb\n\t\tc\n", Indentation.Tabify("a\n  b\n    c\n"));
		}

		[Test]
		public void TabifyKeepsTheUnitPastAnAlignedLine()
		{
			Assert.AreEqual("a\n\tb\n\t\tc,\n\t\td\n\te\n", Indentation.Tabify("a\n    b\n        c,\n          d\n    e\n"));
		}

		[Test]
		public void TabifyKeepsCarriageReturns()
		{
			Assert.AreEqual(TabbedScript.Replace("\n", "\r\n"), Indentation.Tabify(SpacedScript.Replace("\n", "\r\n")));
		}

		[Test]
		public void TabifyConvertsWhitespaceOnlyLines()
		{
			Assert.AreEqual("{\n\t\t\n}", Indentation.Tabify("{\n        \n}"));
		}

		[Test]
		public void TabifyLeavesTabsAndFoldsMixedIndentation()
		{
			Assert.AreEqual("\ta\n\t\tb\n", Indentation.Tabify("\ta\n\t    b\n"));
		}

		[Test]
		public void ExpandIndentsTheNamespaceWithTheTemplatesTab()
		{
			string content = ScriptTemplate.Expand(StyledTemplate(MonoBehaviour), $"{Folder}/{FileName}.cs", Namespace);

			StringAssert.Contains($"namespace {Namespace}\n{{\n\tpublic class {ScriptName} : MonoBehaviour\n\t{{\n\t\tvoid Start()\n\t\t{{\n\t\t\n\t\t}}", content);
			AssertTabIndented(content);
		}

		[Test]
		public void ExpandDropsTheNamespaceTagsWithoutANamespace()
		{
			string content = ScriptTemplate.Expand(StyledTemplate(MonoBehaviour), $"{Folder}/{FileName}.cs", null);

			StringAssert.StartsWith($"using UnityEngine;\n\npublic class {ScriptName} : MonoBehaviour\n{{\n\tvoid Start()", content);
			StringAssert.DoesNotContain("#", content);
		}

		[TestCaseSource(nameof(UnityTemplates))]
		public void EveryUnityTemplateHasAStyledTemplate(string template)
		{
			Assert.IsNotNull(StyledTemplate(template), $"No {template} in {NewScriptStyle.TemplatesFolder}: new scripts from it only get their indentation converted");
		}

		[TestCaseSource(nameof(StyledTemplates))]
		public void StyledTemplateIsTabIndentedWithoutComments(string template)
		{
			string content = StyledTemplate(template);

			AssertTabIndented(content);
			Assert.IsFalse(Lines(content).Any(l => l.TrimStart().StartsWith(CommentMarker)), $"{template} has a comment");
		}

		[TestCaseSource(nameof(StyledTemplates))]
		public void StyleSwapsAUnityTemplateForItsStyledTemplate(string template)
		{
			string path     = $"{Folder}/{FileName}{ScriptTemplate.TargetExtension(template)}";
			string unity    = File.ReadAllText(Path.Combine(NewScriptStyle.UnityTemplatesFolder, template));
			string created  = ScriptTemplate.Expand(unity, path, Namespace).Replace("\n", "\r\n").Replace("\r\r\n", "\r\n");
			string expected = ScriptTemplate.Expand(StyledTemplate(template), path, Namespace).Replace("\n", "\r\n");

			Assert.AreEqual(expected, NewScriptStyle.Style(path, created, Namespace));
		}

		[TestCaseSource(nameof(UnityTemplates))]
		public void CreatingFromAUnityTemplateWritesATabIndentedFile(string template)
		{
			string path = $"{Folder}/{FileName}{ScriptTemplate.TargetExtension(template)}";

			CreateFromTemplate(path, Path.Combine(NewScriptStyle.UnityTemplatesFolder, template));

			string content = File.ReadAllText(path);

			AssertTabIndented(content);

			if (StyledTemplate(template) is string styled)
				Assert.AreEqual(Normalise(ScriptTemplate.Expand(styled, path, RootNamespace(path))), Normalise(content));
		}

		[Test]
		public void GeneratedScriptContentIsTabIndented()
		{
			string path = $"{Folder}/{ScriptName}.cs";

			ProjectWindowUtil.CreateScriptAssetWithContent(path, SpacedScript);

			Assert.AreEqual(TabbedScript, Normalise(File.ReadAllText(path)));
		}

		[Test]
		public void FocusedStateScaffoldIsTabIndented()
		{
			string path = $"{Folder}/{ScriptName}.cs";

			DoCreateFocusedState action = ScriptableObject.CreateInstance<DoCreateFocusedState>();
			action.template = SpacedScript;
			action.focus    = nameof(St_StatusEffects);

			try
			{
				action.Action(0, path, null);
			}
			finally
			{
				Object.DestroyImmediate(action);
			};

			Assert.AreEqual(TabbedScript, Normalise(File.ReadAllText(path)));
		}

		[Test]
		public void AnExistingScriptReimportedIsLeftAlone()
		{
			string path = $"{Folder}/{ScriptName}.cs";

			File.WriteAllText(path, SpacedScript);
			AssetDatabase.ImportAsset(path);
			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

			Assert.AreEqual(SpacedScript, File.ReadAllText(path));
		}

		#region Private Functionality

		static string StyledTemplate(string template)
		{
			string content = AssetDatabase.LoadAssetAtPath<TextAsset>($"{NewScriptStyle.TemplatesFolder}/{template}")?.text;

			return content != null ? Normalise(content) : null;
		}

		static void CreateFromTemplate(
			string path,
			string template)
		{
			MethodInfo create = typeof(ProjectWindowUtil).GetMethod(
				"CreateScriptAssetFromTemplate",
				BindingFlags.Static | BindingFlags.NonPublic,
				null,
				new[] { typeof(string), typeof(string) },
				null);

			Assert.IsNotNull(create, "ProjectWindowUtil.CreateScriptAssetFromTemplate(string, string) is gone: find the editor's new template entry point");

			create.Invoke(null, new object[] { path, template });
		}

		static string RootNamespace(string path)
		{
			return path.EndsWith(".cs") ? UnityEditor.Compilation.CompilationPipeline.GetAssemblyRootNamespaceFromScriptPath(path) : null;
		}

		static void AssertTabIndented(string content)
		{
			string[] lines = Lines(content);

			Assert.IsFalse(lines.Any(l => l.StartsWith(" ")), $"A line is indented with spaces:\n{content}");
			Assert.IsTrue(lines.Any(l => l.StartsWith("\t")), $"Nothing is indented:\n{content}");
		}

		static string[] Lines(string content)
		{
			return content.Split(Newlines, System.StringSplitOptions.None);
		}

		static string Normalise(string content)
		{
			return content.Replace("\r\n", "\n");
		}

		#endregion
	};
};
