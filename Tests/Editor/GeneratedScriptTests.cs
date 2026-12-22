using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.TestTools;


namespace hoZer
{
	sealed public class GeneratedScriptTests
	{
		const string Folder         = "Temp/GeneratedScriptTests";
		const string OutputName     = "GeneratedScripts.dll";
		const string StateName      = "St_Generated";
		const string MachineName    = "GeneratedMachine";
		const string GameNamespace  = "Game";
		const string GameMachine    = "GameMachine";
		const string NamespaceToken = "namespace ";
		const string FishNetDefine  = "FISHNET_PRESENT";
		const string Newline        = "\n";
		const double TimeoutSeconds = 120;

		const string GameMachineSource =
			"namespace " + GameNamespace + "\n" +
			"{\n" +
			"\tpublic class " + GameMachine + " : hoZer.StateMachine<" + GameMachine + ">\n" +
			"\t{\n" +
			"\t};\n" +
			"};\n";

		static readonly string[] HoZerUsings    = { "using hoZer;" };
		static readonly string[] DialogueUsings = { "using hoZer;", "using hoZer.Dialogue;" };
		static readonly string[] UnityUsings    = { "using UnityEngine;" };
		static readonly string[] StateUsings    = { "using System;", "using UnityEngine;" };

		static IEnumerable<TestCaseData> Templates()
		{
			yield return new TestCaseData(CreateStateMenu.templatePath, new[] { HoZerUsings, StateUsings }).SetName("State");
			yield return new TestCaseData(CreateStateMenu.machineTemplatePath, new[] { HoZerUsings, UnityUsings }).SetName("StateMachine");
			yield return new TestCaseData(CreateStateMenu.netMachineTemplatePath, new[] { HoZerUsings, UnityUsings }).SetName("NetStateMachine");
			yield return new TestCaseData(CreateStateMenu.dialogueTemplatePath, new[] { DialogueUsings, UnityUsings }).SetName("DialogueManager");
		}

		static IEnumerable<string> MenuTemplates()
		{
			yield return CreateStateMenu.templatePath;
			yield return CreateStateMenu.machineTemplatePath;
			yield return CreateStateMenu.dialogueTemplatePath;
#if FISHNET_PRESENT
			yield return CreateStateMenu.netMachineTemplatePath;
#endif
		}

		[TearDown]
		public void TearDown()
		{
			if (Directory.Exists(Folder))
				Directory.Delete(Folder, true);
		}

		[TestCaseSource(nameof(Templates))]
		public void TemplateUsesHoZerInsteadOfItsNamespace(
			string templatePath,
			string[][] usingGroups)
		{
			string template = Template(templatePath);

			AssertNoNamespace(template);
			Assert.AreEqual(usingGroups, UsingGroups(template));
		}

		[TestCase(null)]
		[TestCase("hoZer")]
		public void FocusedStateInTheHoZerNamespaceKeepsTheTemplateUsings(string focusNamespace)
		{
			string script = FocusedState(nameof(St_StatusEffects), focusNamespace);

			Assert.AreEqual(new[] { HoZerUsings, StateUsings }, UsingGroups(script));
			StringAssert.Contains($"class {StateName} : State<{nameof(St_StatusEffects)}>", script);
			AssertNoNamespace(script);
		}

		[Test]
		public void FocusedStateInAHoZerSubNamespaceJoinsTheHoZerGroup()
		{
			string script = FocusedState(nameof(Dialogue.DialogueManager), typeof(Dialogue.DialogueManager).Namespace);

			Assert.AreEqual(new[] { DialogueUsings, StateUsings }, UsingGroups(script));
		}

		[Test]
		public void FocusedStateInAProjectNamespaceUsesItFirstInItsOwnGroup()
		{
			string script = FocusedState(GameMachine, GameNamespace);

			Assert.AreEqual(new[] { new[] { $"using {GameNamespace};" }, HoZerUsings, StateUsings }, UsingGroups(script));
			AssertNoNamespace(script);
		}

		[Test]
		public void FocusedStateKeepsTheTemplateLineEndings()
		{
			string template = Template(CreateStateMenu.templatePath).Replace(Newline, "\r\n");
			string script   = DoCreateFocusedState.Script(template, StateName, GameMachine, GameNamespace);

			Assert.AreEqual(script.Split('\n').Length - 1, script.Split(new[] { "\r\n" }, StringSplitOptions.None).Length - 1, script);
		}

		[UnityTest]
		public IEnumerator EveryGeneratedScriptCompiles()
		{
			Directory.CreateDirectory(Folder);

			List<string> sources = new();

			foreach (string templatePath in MenuTemplates())
			{
				string name = $"{Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(templatePath))}{MachineName}";
				string path = $"{Folder}/{name}.cs";

				File.WriteAllText(path, ScriptTemplate.Expand(Template(templatePath), path, null));
				sources.Add(path);
			}

			sources.Add(WriteSource($"{GameMachine}.cs", GameMachineSource));
			sources.Add(WriteSource($"{StateName}Hozer.cs", FocusedState(nameof(St_StatusEffects), typeof(St_StatusEffects).Namespace, $"{StateName}Hozer")));
			sources.Add(WriteSource($"{StateName}Dialogue.cs", FocusedState(nameof(Dialogue.DialogueManager), typeof(Dialogue.DialogueManager).Namespace, $"{StateName}Dialogue")));
			sources.Add(WriteSource($"{StateName}Game.cs", FocusedState(GameMachine, GameNamespace, $"{StateName}Game")));

			CompilerMessage[] messages = null;

			AssemblyBuilder builder = new($"{Folder}/{OutputName}", sources.ToArray())
			{
				flags             = AssemblyBuilderFlags.EditorAssembly,
				referencesOptions = ReferencesOptions.UseEngineModules,
				additionalDefines = Defines(),
			};

			builder.buildFinished += (string _, CompilerMessage[] result) =>
			{
				messages = result;
			};

			while (EditorApplication.isCompiling)
				yield return null;

			Assert.IsTrue(builder.Build(), "The assembly builder would not start");

			DateTime deadline = DateTime.Now.AddSeconds(TimeoutSeconds);

			while (messages == null
			       && DateTime.Now < deadline)
				yield return null;

			Assert.IsNotNull(messages, "The generated scripts did not finish compiling");

			string[] errors = messages
				.Where(m => m.type == CompilerMessageType.Error)
				.Select(m => m.message)
				.ToArray();

			Assert.IsEmpty(errors, string.Join(Newline, errors));
		}

		#region Private Functionality

		static string Template(string templatePath)
		{
			TextAsset template = AssetDatabase.LoadAssetAtPath<TextAsset>(templatePath);

			Assert.IsNotNull(template, $"{templatePath} does not load");

			return template.text.Replace("\r\n", Newline);
		}

		static string FocusedState(
			string focus,
			string focusNamespace,
			string className = StateName)
		{
			return DoCreateFocusedState.Script(Template(CreateStateMenu.templatePath), className, focus, focusNamespace);
		}

		static string WriteSource(
			string name,
			string content)
		{
			string path = $"{Folder}/{name}";

			File.WriteAllText(path, content);

			return path;
		}

		static string[] Defines()
		{
#if FISHNET_PRESENT
			return new[] { FishNetDefine };
#else
			return Array.Empty<string>();
#endif
		}

		static void AssertNoNamespace(string script)
		{
			Assert.IsFalse(Lines(script).Any(l => l.TrimStart().StartsWith(NamespaceToken)), script);
		}

		static string[] Lines(string content)
		{
			return content.Replace("\r\n", Newline).Split('\n');
		}

		// The using lines before the first declaration, split at blank lines.
		static string[][] UsingGroups(string content)
		{
			List<string[]> groups  = new();
			List<string>   current = new();

			foreach (string line in Lines(content))
			{
				if (line.StartsWith("using "))
				{
					current.Add(line);

					continue;
				}

				if (current.Count > 0)
					groups.Add(current.ToArray());

				current = new();

				if (line.Length > 0)
					break;
			}

			return groups.ToArray();
		}

		#endregion
	};
};
