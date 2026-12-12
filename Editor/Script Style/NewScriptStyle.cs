using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;


namespace hoZer
{
	/// <summary>
	/// Restyles every script Unity creates (Create menu templates, AssetDatabase.CreateAsset, ProjectWindowUtil.CreateScriptAssetWithContent):
	/// a file built from one of Unity's own templates is swapped for the matching template in Templates, anything else has its indentation turned into tabs.
	/// </summary>
	public static class NewScriptStyle
	{
		const string CSharpExtension     = ".cs";
		const string TemplatesFolderName = "Templates";
		const string UnityTemplatesPath  = "Resources/ScriptTemplates";
		const string WindowsNewline      = "\r\n";
		const string UnixNewline         = "\n";

		static readonly string templatesFolder = $"{PackagePath.FolderOf()}/{TemplatesFolderName}";

		static readonly HashSet<string> ScriptExtensions = new(StringComparer.OrdinalIgnoreCase)
		{
			CSharpExtension,
			".shader",
			".compute",
			".raytrace",
			".hlsl",
			".cginc",
			".glslinc",
			".asmdef",
			".asmref",
			".uss",
			".uxml",
		};

		static readonly byte[] Utf8Bom = Encoding.UTF8.GetPreamble();

		static readonly Lazy<(string extension, string unity, string styled)[]> templates = new(LoadTemplates);

		internal static readonly HashSet<string> Pending = new(StringComparer.Ordinal);

		public static string UnityTemplatesFolder => Path.Combine(EditorApplication.applicationContentsPath, UnityTemplatesPath);

		public static string TemplatesFolder => templatesFolder;

		public static bool IsScript(string assetPath)
		{
			return ScriptExtensions.Contains(Path.GetExtension(assetPath));
		}

		/// <summary>The restyled text of a script just created at assetPath with content, keeping its newlines.</summary>
		public static string Style(
			string assetPath,
			string content,
			string rootNamespace)
		{
			string extension  = Path.GetExtension(assetPath);
			string newline    = content.Contains(WindowsNewline) ? WindowsNewline : UnixNewline;
			string normalised = Normalise(content);

			foreach ((string _, string unity, string styled) in templates.Value.Where(t => string.Equals(t.extension, extension, StringComparison.OrdinalIgnoreCase)))
			{
				if (Normalise(ScriptTemplate.Expand(unity, assetPath, rootNamespace)) != normalised)
					continue;

				return Normalise(Indentation.Tabify(ScriptTemplate.Expand(styled, assetPath, rootNamespace))).Replace(UnixNewline, newline);
			}

			return Indentation.Tabify(content);
		}

		/// <summary>Restyles the file at assetPath in place. True when it changed and needs reimporting.</summary>
		public static bool Apply(string assetPath)
		{
			string fullPath = FileUtil.GetPhysicalPath(assetPath);

			if (!File.Exists(fullPath))
				return false;

			byte[] bytes   = File.ReadAllBytes(fullPath);
			bool   bom     = bytes.Take(Utf8Bom.Length).SequenceEqual(Utf8Bom);
			string content = new UTF8Encoding(false).GetString(bytes, bom ? Utf8Bom.Length : 0, bytes.Length - (bom ? Utf8Bom.Length : 0));
			string styled  = Style(assetPath, content, RootNamespace(assetPath));

			if (styled == content)
				return false;

			File.WriteAllText(fullPath, styled, new UTF8Encoding(bom));

			return true;
		}

		static string RootNamespace(string assetPath)
		{
			return Path.GetExtension(assetPath) == CSharpExtension
				? CompilationPipeline.GetAssemblyRootNamespaceFromScriptPath(assetPath)
				: null;
		}

		static string Normalise(string content)
		{
			return content.Replace(WindowsNewline, UnixNewline);
		}

		// Pairs each of the editor's templates with the styled one of the same file name, so a template Unity adds or renames is skipped rather than guessed.
		static (string extension, string unity, string styled)[] LoadTemplates()
		{
			if (!Directory.Exists(UnityTemplatesFolder))
				return Array.Empty<(string, string, string)>();

			return Directory
				.GetFiles(UnityTemplatesFolder)
				.Select(file => (file, styled: AssetDatabase.LoadAssetAtPath<TextAsset>($"{templatesFolder}/{Path.GetFileName(file)}")))
				.Where(t => t.styled != null)
				.Select(t => (ScriptTemplate.TargetExtension(t.file), File.ReadAllText(t.file), t.styled.text))
				.ToArray();
		}
	};

	/// <summary>
	/// Notes each script as Unity is about to create it, before the file is written.
	/// The later call for its .meta is skipped: Unity also makes that for files it merely finds on disk, which it did not create.
	/// </summary>
	sealed class NewScriptStyleCreation : AssetModificationProcessor
	{
		static void OnWillCreateAsset(string assetPath)
		{
			if (NewScriptStyle.IsScript(assetPath))
				NewScriptStyle.Pending.Add(assetPath);
		}
	};

	/// <summary>Restyles noted scripts once their first import lands, then reimports them so the compiler sees the restyled text.</summary>
	sealed class NewScriptStyleImport : AssetPostprocessor
	{
		static void OnPostprocessAllAssets(
			string[] imported,
			string[] deleted,
			string[] movedTo,
			string[] movedFrom)
		{
			foreach (string path in imported)
			{
				if (NewScriptStyle.Pending.Remove(path)
				    && NewScriptStyle.Apply(path))
					AssetDatabase.ImportAsset(path);
			}
		}
	};
};
